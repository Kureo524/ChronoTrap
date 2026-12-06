using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    public enum ActionResult : byte
    {
        None,     // personnage absent ou capturé
        Done,
        Blocked,  // intention impossible : le personnage reste sur place
    }

    public enum TurnEventType : byte { Moved, Pushed, CrateSunk, Jumped, Blocked, Froze, DoorOpened, DoorClosed, Captured, Won }

    public struct TurnEvent
    {
        public TurnEventType Type;
        public int Index;
        public Cell From;
        public Cell To;
    }

    // Un tour, en quatre phases fixes :
    //   1. personnages dans l'ordre des boucles,
    //   2. plaques puis portes,
    //   3. sentinelles,
    //   4. vision et objectif.
    public static class TurnResolver
    {
        public static void Step(GameState s, CharAction[] actions, ActionResult[] results, List<TurnEvent> events = null)
        {
            if (s.Won) return;

            for (int i = 0; i < s.Characters.Length; i++)
                results[i] = s.Characters[i].Active ? Apply(s, i, actions[i], events) : ActionResult.None;

            UpdateDoors(s, events);
            MoveSentinels(s);
            CheckSight(s, events);

            int onExit = 0;
            foreach (CharacterState c in s.Characters)
                if (c.Active && s.Level.TileAt(c.Pos) == TileType.Exit) onExit++;
            if (onExit >= s.Level.ExitGoal)
            {
                s.Won = true;
                Emit(events, TurnEventType.Won, -1, default, default);
            }

            s.Turn++;
        }

        private static ActionResult Apply(GameState s, int index, CharAction action, List<TurnEvent> events)
        {
            CharacterState c = s.Characters[index];
            ActionResult result;
            switch (action.Kind)
            {
                case ActionKind.Wait: return ActionResult.Done;
                case ActionKind.Move: result = Move(s, index, action.Dir, events); break;
                default: result = UseAbility(s, index, action.Dir, events); break;
            }
            if (result == ActionResult.Blocked)
                Emit(events, TurnEventType.Blocked, index, c.Pos, c.Pos.Step(action.Dir));
            return result;
        }

        private static bool CanPush(CharacterType type, bool heavy)
        {
            if (type == CharacterType.Colossus) return true;
            return type == CharacterType.Walker && !heavy;
        }

        private static ActionResult Move(GameState s, int index, Dir dir, List<TurnEvent> events)
        {
            CharacterState c = s.Characters[index];
            Cell from = c.Pos;
            Cell target = from.Step(dir);

            int crate = s.CrateAt(target);
            if (crate >= 0)
            {
                if (!CanPush(c.Type, s.Crates[crate].Heavy)) return ActionResult.Blocked;
                Cell beyond = target.Step(dir);
                if (s.IsOpenPit(beyond))
                {
                    s.Crates[crate].Pos = beyond;
                    s.Crates[crate].Sunk = true;
                    s.PitFilled[s.Level.PitIndex(beyond)] = true;
                    Emit(events, TurnEventType.CrateSunk, crate, target, beyond);
                }
                else if (s.IsFree(beyond))
                {
                    s.Crates[crate].Pos = beyond;
                    Emit(events, TurnEventType.Pushed, crate, target, beyond);
                }
                else
                {
                    return ActionResult.Blocked;
                }
            }
            else if (!s.IsFree(target))
            {
                return ActionResult.Blocked;
            }

            c.Pos = target;
            Emit(events, TurnEventType.Moved, index, from, target);
            return ActionResult.Done;
        }

        private static ActionResult UseAbility(GameState s, int index, Dir dir, List<TurnEvent> events)
        {
            CharacterState c = s.Characters[index];
            switch (c.Type)
            {
                case CharacterType.Scout:
                {
                    // Bond de deux cases : la case intermédiaire peut être un trou mais pas un obstacle.
                    Cell mid = c.Pos.Step(dir);
                    Cell land = mid.Step(dir);
                    bool midOk = s.IsFree(mid) || (s.IsOpenPit(mid) && s.CharacterAt(mid) < 0);
                    if (!midOk || !s.IsFree(land)) return ActionResult.Blocked;
                    Cell from = c.Pos;
                    c.Pos = land;
                    Emit(events, TurnEventType.Jumped, index, from, land);
                    return ActionResult.Done;
                }
                case CharacterType.Clockmaker:
                {
                    int door = s.DoorAt(c.Pos.Step(dir));
                    if (door < 0) return ActionResult.Blocked;
                    s.DoorFrozen[door] = GameState.FreezeTurns;
                    Emit(events, TurnEventType.Froze, door, c.Pos, c.Pos.Step(dir));
                    return ActionResult.Done;
                }
                default:
                    return ActionResult.Blocked;
            }
        }

        private static void UpdateDoors(GameState s, List<TurnEvent> events)
        {
            LevelDef level = s.Level;
            for (int d = 0; d < level.Doors.Count; d++)
            {
                if (s.DoorFrozen[d] > 0)
                {
                    s.DoorFrozen[d]--;
                    continue;
                }

                bool shouldOpen = true;
                for (int p = 0; p < level.Plates.Count; p++)
                    if (level.Plates[p].Group == level.Doors[d].Group && !s.IsPlatePressed(p)) shouldOpen = false;

                Cell cell = level.Doors[d].Cell;
                bool occupied = s.CharacterAt(cell) >= 0 || s.CrateAt(cell) >= 0 || s.SentinelAt(cell) >= 0;
                bool open = shouldOpen || (s.DoorOpen[d] && occupied);
                if (open != s.DoorOpen[d])
                {
                    s.DoorOpen[d] = open;
                    Emit(events, open ? TurnEventType.DoorOpened : TurnEventType.DoorClosed, d, cell, cell);
                }
            }
        }

        private static void MoveSentinels(GameState s)
        {
            for (int i = 0; i < s.Sentinels.Length; i++)
            {
                SentinelState se = s.Sentinels[i];
                Cell next = se.Pos.Step(se.Facing);
                if (s.IsFree(next))
                {
                    se.Pos = next;
                    continue;
                }

                if (!se.Erratic)
                {
                    se.Facing = Cell.Opposite(se.Facing);
                    continue;
                }

                // Sentinelle erratique : nouvelle direction tirée parmi les cases libres.
                var options = new List<Dir>(4);
                for (int d = 0; d < 4; d++)
                    if (s.IsFree(se.Pos.Step((Dir)d))) options.Add((Dir)d);
                if (options.Count > 0) se.Facing = options[s.Rng.Range(0, options.Count)];
            }
        }

        private static void CheckSight(GameState s, List<TurnEvent> events)
        {
            foreach (SentinelState se in s.Sentinels)
            {
                Cell c = se.Pos.Step(se.Facing);
                while (s.Level.InBounds(c) && !s.BlocksSight(c))
                {
                    int ch = s.CharacterAt(c);
                    if (ch >= 0)
                    {
                        s.Characters[ch].Captured = true;
                        Emit(events, TurnEventType.Captured, ch, se.Pos, c);
                        break;
                    }
                    c = c.Step(se.Facing);
                }
            }
        }

        // Cases vues par une sentinelle, pour l'affichage.
        public static void SightCells(GameState s, int sentinel, List<Cell> into)
        {
            into.Clear();
            SentinelState se = s.Sentinels[sentinel];
            Cell c = se.Pos.Step(se.Facing);
            while (s.Level.InBounds(c) && !s.BlocksSight(c))
            {
                into.Add(c);
                if (s.CharacterAt(c) >= 0) break;
                c = c.Step(se.Facing);
            }
        }

        private static void Emit(List<TurnEvent> events, TurnEventType type, int index, Cell from, Cell to)
        {
            events?.Add(new TurnEvent { Type = type, Index = index, From = from, To = to });
        }
    }
}
