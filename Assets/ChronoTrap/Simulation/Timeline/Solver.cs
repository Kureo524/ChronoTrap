using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    // Recherche en largeur de la boucle suivante, les boucles précédentes étant fixées.
    // Sert à vérifier les niveaux (solution la plus courte, niveau trop permissif...).
    public static class Solver
    {
        private static readonly CharAction[] AllActions =
        {
            CharAction.Wait,
            CharAction.Move(Dir.North), CharAction.Move(Dir.East), CharAction.Move(Dir.South), CharAction.Move(Dir.West),
            CharAction.Ability(Dir.North), CharAction.Ability(Dir.East), CharAction.Ability(Dir.South), CharAction.Ability(Dir.West),
        };

        private sealed class Node
        {
            public GameState State;
            public Node Parent;
            public CharAction Action;
        }

        // Plus courte suite d'actions qui gagne pour le personnage fixedLoops.Count, ou null.
        public static List<CharAction> SolveNextLoop(LevelDef level, IList<List<CharAction>> fixedLoops)
        {
            int current = fixedLoops.Count;
            int count = current + 1;
            var actions = new CharAction[level.Roster.Count];
            var results = new ActionResult[level.Roster.Count];
            var seen = new HashSet<ulong>();
            var queue = new Queue<Node>();

            var start = new Node { State = GameState.Initial(level, count) };
            queue.Enqueue(start);
            seen.Add(start.State.ComputeHash());

            while (queue.Count > 0)
            {
                Node node = queue.Dequeue();
                if (node.State.Turn >= level.MaxTurns || !node.State.Characters[current].Active) continue;

                foreach (CharAction a in AllActions)
                {
                    int turn = node.State.Turn;
                    for (int i = 0; i < actions.Length; i++)
                    {
                        if (i < current) actions[i] = turn < fixedLoops[i].Count ? fixedLoops[i][turn] : CharAction.Wait;
                        else actions[i] = i == current ? a : CharAction.Wait;
                    }
                    GameState next = node.State.Clone();
                    TurnResolver.Step(next, actions, results);
                    if (results[current] != ActionResult.Done) continue;
                    if (!seen.Add(next.ComputeHash())) continue;

                    var child = new Node { State = next, Parent = node, Action = a };
                    if (next.Won) return Path(child);
                    queue.Enqueue(child);
                }
            }
            return null;
        }

        private static List<CharAction> Path(Node node)
        {
            var path = new List<CharAction>();
            for (Node n = node; n.Parent != null; n = n.Parent) path.Add(n.Action);
            path.Reverse();
            return path;
        }
    }
}
