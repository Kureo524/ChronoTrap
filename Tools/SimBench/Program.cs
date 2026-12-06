using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using ChronoTrap.Sim;

// Compare quatre stratégies d'historique pour annuler/rétablir, sur les solutions des niveaux
// et sur un scénario de stress (grande carte, 4 personnages, 30 tours).
//
//   rejeu      : on garde les intentions, annuler = re-simuler depuis le tour 0 (stratégie retenue)
//   snapshots  : on garde l'état complet après chaque action, annuler = restaurer
//   deltas     : on garde les octets modifiés entre deux états sérialisés, annuler = patcher puis désérialiser
//   commandes  : chaque action stocke de quoi s'inverser ; estimé (voir document)
public static class Program
{
    private const int Iterations = 2000;

    public static void Main()
    {
        string dir = Path.Combine(FindRoot(), "Assets/ChronoTrap/Resources/Levels");
        var files = new List<string>(Directory.GetFiles(dir, "*.txt"));
        files.Sort(StringComparer.Ordinal);

        Console.WriteLine("| Scénario | Actions | État (o) | Rejeu : mémoire | Rejeu : annuler | Snapshots : mémoire | Snapshots : annuler | Deltas : mémoire | Deltas : annuler |");
        Console.WriteLine("|---|---|---|---|---|---|---|---|---|");

        foreach (string file in files)
        {
            LevelDef level = LevelParser.Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
            Measure(level.Id, level, level.Solution);
        }

        LevelDef big = StressLevel();
        Measure("stress 20x20, 4 pers., 30 tours", big, RandomLoops(big));
    }

    private static void Measure(string name, LevelDef level, List<List<CharAction>> loops)
    {
        // Historique des états tel que le joueur le parcourt : un état par action jouée.
        var puzzle = new Puzzle(level);
        var states = new List<byte[]> { puzzle.State.Serialize() };
        int actions = 0;
        for (int loop = 0; loop < loops.Count; loop++)
        {
            foreach (CharAction a in loops[loop])
            {
                if (!puzzle.Act(a)) break;
                states.Add(puzzle.State.Serialize());
                actions++;
            }
            if (loop + 1 < loops.Count && puzzle.CurrentLoop == loop)
            {
                puzzle.EndLoop();
                states.Add(puzzle.State.Serialize());
            }
        }

        int stateSize = states[states.Count - 1].Length;

        // Rejeu : 1 octet par action enregistrée ; annuler = Undo (re-simulation) + Redo pour revenir.
        int replayMemory = actions;
        double replayUndo = Time(() => { puzzle.Undo(); puzzle.Redo(); }) / 2;

        // Snapshots : un état complet par entrée d'historique ; annuler = désérialiser le précédent.
        int snapshotMemory = 0;
        foreach (byte[] s in states) snapshotMemory += s.Length;
        byte[] previous = states[states.Count - 2];
        double snapshotUndo = Time(() => GameState.Read(new StateReader(previous), level));

        // Deltas : (position sur 2 octets, valeur) pour chaque octet modifié.
        int deltaMemory = states[0].Length;
        var lastDelta = new List<int>();
        for (int i = 1; i < states.Count; i++)
        {
            lastDelta.Clear();
            int n = Math.Min(states[i].Length, states[i - 1].Length);
            for (int b = 0; b < n; b++)
                if (states[i][b] != states[i - 1][b]) lastDelta.Add(b);
            deltaMemory += lastDelta.Count * 3;
        }
        byte[] current = states[states.Count - 1];
        double deltaUndo = Time(() =>
        {
            var buffer = (byte[])current.Clone();
            foreach (int b in lastDelta) buffer[b] = previous[b];
            GameState.Read(new StateReader(buffer), level);
        });

        Console.WriteLine("| " + name + " | " + actions + " | " + stateSize
            + " | " + Bytes(replayMemory) + " | " + Us(replayUndo)
            + " | " + Bytes(snapshotMemory) + " | " + Us(snapshotUndo)
            + " | " + Bytes(deltaMemory) + " | " + Us(deltaUndo) + " |");
    }

    private static double Time(Action action)
    {
        for (int i = 0; i < 50; i++) action();
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < Iterations; i++) action();
        sw.Stop();
        return sw.Elapsed.TotalMilliseconds * 1000.0 / Iterations;
    }

    private static string Us(double us) => us.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " µs";
    private static string Bytes(int b) => b < 10000 ? b + " o" : (b / 1024.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " Ko";

    private static LevelDef StressLevel()
    {
        var rows = new List<string>();
        for (int y = 0; y < 20; y++)
        {
            char[] row = new string('.', 20).ToCharArray();
            if (y % 4 == 2) for (int x = 2; x < 18; x += 3) row[x] = '*';
            if (y == 10) { row[5] = 'v'; row[14] = '^'; }
            rows.Add(new string(row));
        }
        char[] first = rows[0].ToCharArray();
        first[0] = '1'; first[19] = '2';
        rows[0] = new string(first);
        char[] last = rows[19].ToCharArray();
        last[0] = '3'; last[19] = '4';
        rows[19] = new string(last);
        string text = "turns: 30\nroster: walker walker walker walker\nexit: 1\nmap:\n" + string.Join("\n", rows) + "\n";
        return LevelParser.Parse("stress", text);
    }

    // Boucles aléatoires mais valides, tirées avec un PCG32 seedé (reproductible).
    private static List<List<CharAction>> RandomLoops(LevelDef level)
    {
        var rng = new DeterministicRandom(2026);
        var puzzle = new Puzzle(level);
        var loops = new List<List<CharAction>>();
        for (int loop = 0; loop < level.Roster.Count; loop++)
        {
            var actions = new List<CharAction>();
            while (puzzle.CurrentLoop == loop && !puzzle.OutOfTurns && !puzzle.Won)
            {
                CharAction a = CharAction.Move((Dir)rng.Range(0, 4));
                if (!puzzle.CanAct(a)) a = CharAction.Wait;
                if (!puzzle.Act(a)) break;
                actions.Add(a);
            }
            loops.Add(actions);
            if (puzzle.CurrentLoop == loop && !puzzle.EndLoop()) break;
        }
        return loops;
    }

    private static string FindRoot()
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets/ChronoTrap"))) dir = Path.GetDirectoryName(dir.TrimEnd('/'));
        return dir ?? Directory.GetCurrentDirectory();
    }
}
