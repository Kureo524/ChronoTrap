using System;
using System.Collections.Generic;
using System.IO;
using ChronoTrap.Sim;

// Pour chaque niveau : la solution de référence gagne-t-elle, le premier personnage
// peut-il gagner seul, et quelle est la plus courte dernière boucle possible.
public static class Program
{
    public static int Main(string[] args)
    {
        string dir = Path.Combine(FindRoot(), "Assets/ChronoTrap/Resources/Levels");
        var files = new List<string>(Directory.GetFiles(dir, "*.txt"));
        files.Sort(StringComparer.Ordinal);
        int errors = 0;

        foreach (string file in files)
        {
            string id = Path.GetFileNameWithoutExtension(file);
            if (args.Length > 0 && !id.Contains(args[0])) continue;
            LevelDef level;
            try { level = LevelParser.Parse(id, File.ReadAllText(file)); }
            catch (Exception e) { Console.WriteLine(id + " : " + e.Message); errors++; continue; }

            Console.WriteLine("== " + id + " (" + level.Title + ") " + level.Width + "x" + level.Height + ", " + level.MaxTurns + " tours, " + string.Join(" ", level.Roster));

            var puzzle = new Puzzle(level);
            string failure = null;
            for (int loop = 0; loop < level.Solution.Count && failure == null; loop++)
            {
                foreach (CharAction a in level.Solution[loop])
                    if (!puzzle.Act(a)) { failure = "action " + a + " refusée, boucle " + (loop + 1) + " tour " + (puzzle.State.Turn + 1); break; }
                if (failure == null && loop + 1 < level.Solution.Count && puzzle.CurrentLoop == loop) puzzle.EndLoop();
            }
            if (failure == null && !puzzle.Won) failure = "ne gagne pas";
            Console.WriteLine("   solution : " + (failure ?? "OK (tour " + puzzle.State.Turn + ")"));
            ulong timeline = Fnv1a64.OffsetBasis;
            foreach (GameState s in puzzle.Timeline) timeline = Fnv1a64.Combine(timeline, s.ComputeHash());
            Console.WriteLine("   empreinte: " + timeline);
            if (failure != null) errors++;

            var alone = Solver.SolveNextLoop(level, new List<List<CharAction>>());
            Console.WriteLine("   seul     : " + (alone == null ? "impossible" : "GAGNABLE  " + Format(alone)));
            if (alone != null && level.Roster.Count > 1) errors++;

            // Avec les boucles de la solution, une boucle de moins ne doit pas suffire.
            for (int k = 1; k < level.Solution.Count - 1; k++)
            {
                var shorter = Solver.SolveNextLoop(level, level.Solution.GetRange(0, k));
                if (shorter != null)
                {
                    Console.WriteLine("   " + (k + 1) + " boucles suffisent : " + Format(shorter));
                    errors++;
                }
            }

            if (level.Solution.Count > 1)
            {
                var fixedLoops = level.Solution.GetRange(0, level.Solution.Count - 1);
                var last = Solver.SolveNextLoop(level, fixedLoops);
                Console.WriteLine("   dernière : " + (last == null ? "aucune" : Format(last)));
            }
        }
        return errors == 0 ? 0 : 1;
    }

    private static string Format(List<CharAction> actions)
    {
        var parts = new List<string>();
        foreach (CharAction a in actions) parts.Add(a.ToToken());
        return string.Join(" ", parts);
    }

    private static string FindRoot()
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets/ChronoTrap"))) dir = Path.GetDirectoryName(dir.TrimEnd('/'));
        return dir ?? Directory.GetCurrentDirectory();
    }
}
