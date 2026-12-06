using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    // Session de jeu sur un niveau : enregistrements par personnage, annuler/rétablir,
    // et re-simulation de la timeline depuis le tour 0.
    //
    // Historique : on ne stocke que les intentions. Chaque modification re-simule depuis
    // l'état initial (au plus 4 personnages x 12 tours), et on garde l'état de chaque tour
    // de la boucle en cours pour l'affichage de la timeline.
    public sealed class Puzzle
    {
        private enum EditKind { Act, EndLoop, ClearLoop }

        private struct Edit
        {
            public EditKind Kind;
            public CharAction Action;
            public bool AutoEndedLoop;
            public List<CharAction> Cleared;
        }

        public LevelDef Level { get; }
        public int CurrentLoop { get; private set; }
        public GameState State { get; private set; }

        // Timeline[t] = état au début du tour t de la boucle en cours.
        public readonly List<GameState> Timeline = new List<GameState>();

        private readonly List<CharAction>[] _records;
        private readonly List<ActionResult[]> _results = new List<ActionResult[]>();
        private readonly List<Edit> _undo = new List<Edit>();
        private readonly List<Edit> _redo = new List<Edit>();
        private readonly CharAction[] _actions;
        private readonly ActionResult[] _scratchResults;

        public Puzzle(LevelDef level)
        {
            Level = level;
            _records = new List<CharAction>[level.Roster.Count];
            for (int i = 0; i < _records.Length; i++) _records[i] = new List<CharAction>();
            _actions = new CharAction[level.Roster.Count];
            _scratchResults = new ActionResult[level.Roster.Count];
            Rebuild();
        }

        public int CharacterCount => _records.Length;
        public bool Won => State.Won;
        public bool OutOfTurns => State.Turn >= Level.MaxTurns;
        public bool CanEndLoop => !Won && CurrentLoop + 1 < CharacterCount;
        public bool Failed => !Won && OutOfTurns && !CanEndLoop;
        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public IReadOnlyList<CharAction> Recording(int character) => _records[character];

        // Résultat de l'action du personnage au tour donné (boucle en cours, tours déjà joués).
        public ActionResult ResultAt(int character, int turn)
        {
            return turn < _results.Count ? _results[turn][character] : ActionResult.None;
        }

        public bool CanAct(CharAction action)
        {
            if (Won || OutOfTurns || !State.Characters[CurrentLoop].Active) return false;
            GameState probe = State.Clone();
            FillActions(probe.Turn, action);
            TurnResolver.Step(probe, _actions, _scratchResults);
            return _scratchResults[CurrentLoop] == ActionResult.Done;
        }

        public bool Act(CharAction action, List<TurnEvent> events = null)
        {
            if (!CanAct(action)) return false;
            _records[CurrentLoop].Add(action);
            StepCurrent(events);

            var edit = new Edit { Kind = EditKind.Act, Action = action };
            if (OutOfTurns && CanEndLoop)
            {
                CurrentLoop++;
                edit.AutoEndedLoop = true;
                Rebuild();
            }
            _undo.Add(edit);
            _redo.Clear();
            return true;
        }

        public bool EndLoop()
        {
            if (!CanEndLoop) return false;
            CurrentLoop++;
            Rebuild();
            _undo.Add(new Edit { Kind = EditKind.EndLoop });
            _redo.Clear();
            return true;
        }

        public void RestartLoop()
        {
            if (_records[CurrentLoop].Count == 0) return;
            var cleared = new List<CharAction>(_records[CurrentLoop]);
            _records[CurrentLoop].Clear();
            Rebuild();
            _undo.Add(new Edit { Kind = EditKind.ClearLoop, Cleared = cleared });
            _redo.Clear();
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false;
            Edit e = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            switch (e.Kind)
            {
                case EditKind.Act:
                    if (e.AutoEndedLoop) CurrentLoop--;
                    _records[CurrentLoop].RemoveAt(_records[CurrentLoop].Count - 1);
                    break;
                case EditKind.EndLoop:
                    _records[CurrentLoop].Clear();
                    CurrentLoop--;
                    break;
                case EditKind.ClearLoop:
                    _records[CurrentLoop].AddRange(e.Cleared);
                    break;
            }
            _redo.Add(e);
            Rebuild();
            return true;
        }

        public bool Redo()
        {
            if (_redo.Count == 0) return false;
            Edit e = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            switch (e.Kind)
            {
                case EditKind.Act:
                    _records[CurrentLoop].Add(e.Action);
                    if (e.AutoEndedLoop) CurrentLoop++;
                    break;
                case EditKind.EndLoop:
                    CurrentLoop++;
                    break;
                case EditKind.ClearLoop:
                    _records[CurrentLoop].Clear();
                    break;
            }
            _undo.Add(e);
            Rebuild();
            return true;
        }

        // Ce qui se passera si le personnage contrôlé attend jusqu'à la fin :
        // sert à dessiner les trajets futurs des boucles précédentes.
        public List<GameState> PredictFuture()
        {
            var future = new List<GameState>();
            GameState s = State.Clone();
            future.Add(s.Clone());
            while (s.Turn < Level.MaxTurns && !s.Won)
            {
                FillActions(s.Turn, CharAction.Wait);
                TurnResolver.Step(s, _actions, _scratchResults);
                future.Add(s.Clone());
            }
            return future;
        }

        private void Rebuild()
        {
            State = GameState.Initial(Level, CurrentLoop + 1);
            Timeline.Clear();
            _results.Clear();
            Timeline.Add(State.Clone());
            int turns = _records[CurrentLoop].Count;
            for (int t = 0; t < turns; t++) StepCurrent(null);
        }

        private void StepCurrent(List<TurnEvent> events)
        {
            int t = State.Turn;
            FillActions(t, _records[CurrentLoop][t]);
            var results = new ActionResult[CharacterCount];
            TurnResolver.Step(State, _actions, results, events);
            _results.Add(results);
            Timeline.Add(State.Clone());
        }

        private void FillActions(int turn, CharAction current)
        {
            for (int i = 0; i < _actions.Length; i++)
            {
                if (i < CurrentLoop) _actions[i] = turn < _records[i].Count ? _records[i][turn] : CharAction.Wait;
                else _actions[i] = i == CurrentLoop ? current : CharAction.Wait;
            }
        }
    }
}
