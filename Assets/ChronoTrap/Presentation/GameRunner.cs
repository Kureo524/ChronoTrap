using ChronoTrap.Sim;
using UnityEngine;

namespace ChronoTrap.Presentation
{
    /// <summary>
    /// Chef d'orchestre côté Unity : boucle à pas fixe, écrans (menu / jeu / pause / fin), HUD.
    ///
    /// Boucle à accumulateur : le temps réel écoulé (Time.unscaledDeltaTime, côté présentation
    /// uniquement) remplit un réservoir ; on exécute autant de ticks de 1/60 s qu'il contient.
    /// La simulation ne voit jamais deltaTime : à 30, 60 ou 240 FPS elle reçoit exactement la même
    /// suite d'appels Step(état, entrées).
    /// </summary>
    public sealed class GameRunner : MonoBehaviour
    {
        private const float TickDuration = 1f / GameConfig.TickRate;
        private const float MaxFrameTime = 0.25f; // anti « spirale de la mort » après un freeze

        private enum Screen { Menu, Playing, Paused, End }

        private Camera _cam;
        private WorldView _view;
        private readonly InputSampler _input = new InputSampler();
        private readonly SimEvents _events = new SimEvents();
        private readonly StateWriter _hashScratch = new StateWriter();

        private GameState _state;
        private InputLog _log;
        private Screen _screen = Screen.Menu;
        private float _accumulator;
        private float _endDelay;
        private string _seedField = "";
        private ulong _lastHash;

        private GUIStyle _title, _label, _big, _button, _small;

        private void Awake()
        {
            Application.targetFrameRate = 144;
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = go.AddComponent<Camera>();
            }
            _cam.orthographic = true;
            _cam.orthographicSize = 8.5f;
            _cam.backgroundColor = Color.black;
            _cam.clearFlags = CameraClearFlags.SolidColor;

            _view = new GameObject("World").AddComponent<WorldView>();
            _view.Init(_cam);

            // Fond de menu : une run jouée par l'AutoPilot n'est pas nécessaire, on affiche juste une carte.
            _state = Simulation.NewRun(1);
        }

        private void StartRun(ulong seed)
        {
            _state = Simulation.NewRun(seed);
            _log = new InputLog(seed);
            _accumulator = 0f;
            _endDelay = 1.2f;
            _input.ClearLatches();
            _screen = Screen.Playing;
        }

        private static ulong RandomSeed()
        {
            // Le choix de la seed se fait HORS simulation (l'horloge est une source externe légitime ici) ;
            // elle est ensuite enregistrée dans le journal, ce qui rend la run reproductible.
            return (ulong)System.DateTime.Now.Ticks & 0xFFFFFFFFUL;
        }

        private void Update()
        {
            switch (_screen)
            {
                case Screen.Playing:
                    if (Input.GetKeyDown(KeyCode.Escape)) { _screen = Screen.Paused; break; }
                    _input.Poll();
                    _accumulator += Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime);
                    while (_accumulator >= TickDuration && _state.Phase == RunPhase.Playing)
                    {
                        InputFrame frame = _input.BuildFrame(_cam, _view.PlayerRenderPos);
                        _log.Add(frame);
                        _view.BeforeStep(_state);
                        _events.Clear();
                        Simulation.Step(_state, frame, _events);
                        _view.OnEvents(_events, _state);
                        _accumulator -= TickDuration;
                    }
                    if (_state.Phase != RunPhase.Playing)
                    {
                        _accumulator = 0f;
                        _endDelay -= Time.unscaledDeltaTime;
                        if (_endDelay <= 0f)
                        {
                            _lastHash = _state.ComputeHash(_hashScratch);
                            _screen = Screen.End;
                        }
                    }
                    break;

                case Screen.Paused:
                    if (Input.GetKeyDown(KeyCode.Escape)) _screen = Screen.Playing;
                    break;
            }

            float alpha = _screen == Screen.Playing ? _accumulator / TickDuration : 1f;
            _view.Render(_state, alpha, _screen == Screen.Playing);
        }

        // ------------------------------------------------------------------ IMGUI (prototype)

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _title.normal.textColor = PresentationUtil.Hex("#4fd8c8");
            _big = new GUIStyle(GUI.skin.label) { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Color.white;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            _small.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
            _button = new GUIStyle(GUI.skin.button) { fontSize = 22, fixedHeight = 48 };
        }

        private void OnGUI()
        {
            EnsureStyles();
            switch (_screen)
            {
                case Screen.Menu: DrawMenu(); break;
                case Screen.Playing: DrawHud(); break;
                case Screen.Paused: DrawHud(); DrawPause(); break;
                case Screen.End: DrawEnd(); break;
            }
        }

        private void Dim(float a)
        {
            GUI.color = new Color(0f, 0f, 0f, a);
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private Rect CenterColumn(float width, float height)
        {
            return new Rect((UnityEngine.Screen.width - width) / 2f, (UnityEngine.Screen.height - height) / 2f, width, height);
        }

        private void DrawMenu()
        {
            Dim(0.75f);
            GUILayout.BeginArea(CenterColumn(420, 460));
            GUILayout.Label("CHRONOTRAP", _title, GUILayout.Height(90));
            GUILayout.Label("Roguelite à rembobinage", _small);
            GUILayout.Space(30);
            if (GUILayout.Button("Nouvelle run", _button)) StartRun(RandomSeed());
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed :", _label, GUILayout.Width(70));
            _seedField = GUILayout.TextField(_seedField, GUILayout.Height(30));
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Jouer cette seed", _button) && ulong.TryParse(_seedField, out ulong seed)) StartRun(seed);
            GUILayout.Space(10);
            if (GUILayout.Button("Quitter", _button)) Application.Quit();
            GUILayout.Space(20);
            GUILayout.Label("ZQSD / WASD : bouger   •   Clic gauche : tirer\nEspace / Clic droit : rembobiner (2 s)   •   Échap : pause", _small);
            GUILayout.EndArea();
        }

        private void DrawHud()
        {
            Player p = _state.Player;
            if (_view.HurtFlash > 0f)
            {
                GUI.color = new Color(1f, 0.1f, 0.2f, _view.HurtFlash);
                GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            // PV
            for (int i = 0; i < p.MaxHp; i++)
            {
                GUI.color = i < p.Hp ? PresentationUtil.Hex("#ef5b5b") : new Color(1f, 1f, 1f, 0.15f);
                GUI.DrawTexture(new Rect(20 + i * 30, 20, 24, 24), Texture2D.whiteTexture);
            }

            // Rewind
            float ready = 1f - p.RewindCooldown / (float)GameConfig.RewindCooldownTicks;
            GUI.color = new Color(1f, 1f, 1f, 0.15f);
            GUI.DrawTexture(new Rect(20, 54, 174, 10), Texture2D.whiteTexture);
            GUI.color = ready >= 1f ? PresentationUtil.Hex("#4fd8c8") : PresentationUtil.Hex("#2b7a72");
            GUI.DrawTexture(new Rect(20, 54, 174 * ready, 10), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(200, 47, 300, 24), ready >= 1f ? "REWIND PRÊT" : "rewind...", _label);

            int seconds = _state.Tick / GameConfig.TickRate;
            GUI.Label(new Rect(20, 72, 600, 24),
                "Étage " + (_state.Floor + 1) + "/" + GameConfig.FloorCount + "   Kills " + _state.Kills +
                "   " + (seconds / 60) + ":" + (seconds % 60).ToString("00"), _label);
            GUI.Label(new Rect(20, UnityEngine.Screen.height - 30, 400, 24), "seed " + _state.Seed + "  tick " + _state.Tick, _small);
        }

        private void DrawPause()
        {
            Dim(0.6f);
            GUILayout.BeginArea(CenterColumn(360, 260));
            GUILayout.Label("PAUSE", _big, GUILayout.Height(60));
            if (GUILayout.Button("Reprendre", _button)) _screen = Screen.Playing;
            if (GUILayout.Button("Abandonner", _button)) _screen = Screen.Menu;
            GUILayout.EndArea();
        }

        private void DrawEnd()
        {
            Dim(0.7f);
            bool win = _state.Phase == RunPhase.Victory;
            GUILayout.BeginArea(CenterColumn(460, 420));
            GUILayout.Label(win ? "VICTOIRE" : "MORT", _title, GUILayout.Height(90));
            int seconds = _state.Tick / GameConfig.TickRate;
            GUILayout.Label("Étage atteint : " + (_state.Floor + 1) + "/" + GameConfig.FloorCount, _label);
            GUILayout.Label("Ennemis tués : " + _state.Kills, _label);
            GUILayout.Label("Durée : " + (seconds / 60) + ":" + (seconds % 60).ToString("00") + "  (" + _state.Tick + " ticks)", _label);
            GUILayout.Label("Seed : " + _state.Seed, _label);
            GUILayout.Label("Hash final : " + _lastHash.ToString("X16"), _small);
            GUILayout.Space(16);
            if (GUILayout.Button("Rejouer (nouvelle seed)", _button)) StartRun(RandomSeed());
            if (GUILayout.Button("Rejouer la même seed", _button)) StartRun(_state.Seed);
            if (GUILayout.Button("Menu", _button)) _screen = Screen.Menu;
            GUILayout.EndArea();
        }
    }
}
