using System.Collections.Generic;
using System.IO;
using ChronoTrap.Sim;

namespace ChronoTrap.Tests
{
    // Accès aux fichiers de niveaux depuis Unity (dossier courant = racine du projet)
    // comme depuis dotnet test (on remonte depuis le dossier de l'assembly).
    public static class TestLevels
    {
        private const string RelativeDir = "Assets/ChronoTrap/Resources/Levels";

        public static string Directory()
        {
            string dir = System.IO.Directory.GetCurrentDirectory();
            if (System.IO.Directory.Exists(Path.Combine(dir, RelativeDir))) return Path.Combine(dir, RelativeDir);
            dir = System.AppContext.BaseDirectory;
            while (dir != null)
            {
                string candidate = Path.Combine(dir, RelativeDir);
                if (System.IO.Directory.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir.TrimEnd(Path.DirectorySeparatorChar));
            }
            throw new DirectoryNotFoundException(RelativeDir);
        }

        public static IEnumerable<string> Ids()
        {
            var files = new List<string>(System.IO.Directory.GetFiles(Directory(), "*.txt"));
            files.Sort(System.StringComparer.Ordinal);
            foreach (string f in files) yield return Path.GetFileNameWithoutExtension(f);
        }

        public static LevelDef Load(string id)
        {
            return LevelParser.Parse(id, File.ReadAllText(Path.Combine(Directory(), id + ".txt")));
        }

        public static LevelDef FromMap(int turns, string roster, params string[] map)
        {
            string text = "turns: " + turns + "\nroster: " + roster + "\nmap:\n" + string.Join("\n", map) + "\n";
            return LevelParser.Parse("test", text);
        }

        // Joue la solution de référence ; renvoie le puzzle dans son état final.
        public static Puzzle PlaySolution(LevelDef level)
        {
            var puzzle = new Puzzle(level);
            for (int loop = 0; loop < level.Solution.Count; loop++)
            {
                foreach (CharAction a in level.Solution[loop])
                    if (!puzzle.Act(a))
                        throw new System.InvalidOperationException(level.Id + " : action " + a + " refusée (boucle " + (loop + 1) + ", tour " + puzzle.State.Turn + ")");
                if (loop + 1 < level.Solution.Count && puzzle.CurrentLoop == loop) puzzle.EndLoop();
            }
            return puzzle;
        }
    }
}
