using System.Collections;
using System.IO;
using ChronoTrap.Sim;
using UnityEngine;

namespace ChronoTrap.Presentation
{
    // Outil de vérification : `ChronoTrap -capture <dossier> -level <n>` joue la solution
    // du niveau n et enregistre une capture d'écran après chaque coup, puis quitte.
    public sealed class CaptureMode : MonoBehaviour
    {
        private string _dir;
        private int _level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-capture");
            if (i < 0 || i + 1 >= args.Length) return;
            var mode = new GameObject("CaptureMode").AddComponent<CaptureMode>();
            mode._dir = args[i + 1];
            int l = System.Array.IndexOf(args, "-level");
            mode._level = l >= 0 && l + 1 < args.Length ? int.Parse(args[l + 1]) : 0;
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            var game = FindAnyObjectByType<GameController>();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("00_menu");

            game.StartLevel(_level);
            yield return new WaitForSeconds(0.5f);
            int n = 1;
            yield return Shot((n++).ToString("00") + "_start");

            LevelDef level = game.CurrentLevel;
            for (int loop = 0; loop < level.Solution.Count; loop++)
            {
                foreach (CharAction a in level.Solution[loop])
                {
                    game.TryAct(a);
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot((n++).ToString("00") + "_l" + (loop + 1) + "_" + a.ToToken());
                }
                if (loop + 1 < level.Solution.Count && game.CurrentLevel != null)
                {
                    game.EndLoop();
                    yield return new WaitForSeconds(0.35f);
                    yield return Shot((n++).ToString("00") + "_endloop");
                }
            }
            yield return new WaitForSeconds(1f);
            yield return Shot((n++).ToString("00") + "_final");
            Application.Quit();
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return null;
        }
    }
}
