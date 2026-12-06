using System.Collections.Generic;
using ChronoTrap.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChronoTrap.Presentation
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameController : MonoBehaviour
    {
        private const string UnlockedKey = "chronotrap.unlocked";

        private readonly List<LevelDef> _levels = new List<LevelDef>();
        private readonly HashSet<int> _completed = new HashSet<int>();
        private Camera _cam;
        private BoardView _board;
        private HudView _hud;

        private Puzzle _puzzle;
        private int _levelIndex;
        private List<GameState> _future;
        private readonly List<List<Cell>> _sight = new List<List<Cell>>();
        private readonly Dictionary<Cell, CharAction> _moveTargets = new Dictionary<Cell, CharAction>();
        private readonly Dictionary<Cell, CharAction> _abilityTargets = new Dictionary<Cell, CharAction>();
        private readonly List<bool> _blocked = new List<bool>();
        private readonly List<TurnEvent> _events = new List<TurnEvent>();
        private string _status = "";
        private float _resultDelay = -1f;
        private bool _hasHover;
        private Cell _hover;

        private void Start()
        {
            _cam = Camera.main;
            _cam.backgroundColor = Palette.Background;

            var doc = GetComponent<UIDocument>();
            doc.rootVisualElement.pickingMode = PickingMode.Ignore;
            _hud = new HudView(doc.rootVisualElement);
            _hud.LevelChosen += StartLevel;
            _hud.Quit += Application.Quit;
            _hud.Wait += () => TryAct(CharAction.Wait);
            _hud.EndLoop += EndLoop;
            _hud.Undo += () => Edit(_puzzle.Undo);
            _hud.Redo += () => Edit(_puzzle.Redo);
            _hud.RestartLoop += () => Edit(() => { _puzzle.RestartLoop(); return true; });
            _hud.RestartLevel += () => StartLevel(_levelIndex);
            _hud.OpenMenu += ShowMenu;
            _hud.ResultMenu += ShowMenu;
            _hud.ResultPrimary += OnResultPrimary;
            _hud.ResultSecondary += OnResultSecondary;

            _board = new GameObject("BoardView").AddComponent<BoardView>();

            LoadLevels();
            ShowMenu();
        }

        public LevelDef CurrentLevel => _puzzle?.Level;

        private void LoadLevels()
        {
            var assets = new List<TextAsset>(Resources.LoadAll<TextAsset>("Levels"));
            assets.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (TextAsset asset in assets)
                _levels.Add(LevelParser.Parse(asset.name, asset.text));
            for (int i = 0; i < _levels.Count; i++)
                if (PlayerPrefs.GetInt("chronotrap.done." + _levels[i].Id, 0) == 1) _completed.Add(i);
        }

        private void ShowMenu()
        {
            var titles = new List<string>();
            foreach (LevelDef l in _levels) titles.Add(l.Title);
            _hud.ShowMenu(titles, PlayerPrefs.GetInt(UnlockedKey, 0), _completed);
            _puzzle = null;
        }

        public void StartLevel(int index)
        {
            _levelIndex = index;
            _puzzle = new Puzzle(_levels[index]);
            _board.Build(_puzzle.Level);
            _hud.SetLevel(_puzzle.Level);
            _hud.ShowGame();
            _status = "";
            _resultDelay = -1f;
            Refresh(true);
        }

        // ------------------------------------------------------------------ actions

        public void TryAct(CharAction action)
        {
            if (_puzzle == null || _hud.ResultVisible) return;
            int loopBefore = _puzzle.CurrentLoop;
            _events.Clear();
            if (!_puzzle.Act(action, _events))
            {
                _status = "Action impossible.";
                _hud.Refresh(_puzzle, _status);
                return;
            }
            _status = DescribeEvents(loopBefore);
            if (_puzzle.CurrentLoop != loopBefore)
                _status = "Fin de la boucle. Au tour de : " + CharacterInfo.Name(_puzzle.Level.Roster[_puzzle.CurrentLoop]) + ".";
            Refresh(_puzzle.CurrentLoop != loopBefore);
        }

        public void EndLoop()
        {
            if (_puzzle == null || !_puzzle.EndLoop()) return;
            _status = "Retour au tour 1. Les boucles précédentes se rejouent.";
            Refresh(true);
        }

        private void Edit(System.Func<bool> edit)
        {
            if (_puzzle == null) return;
            int loopBefore = _puzzle.CurrentLoop;
            if (!edit()) return;
            _status = "";
            _hud.HideResult();
            _resultDelay = -1f;
            Refresh(_puzzle.CurrentLoop != loopBefore);
        }

        private string DescribeEvents(int loop)
        {
            foreach (TurnEvent e in _events)
            {
                if (e.Type == TurnEventType.Captured)
                    return CharacterInfo.Name(_puzzle.Level.Roster[e.Index]) + " a été repéré par une sentinelle !";
                if (e.Type == TurnEventType.Blocked && e.Index < loop)
                    return "Divergence : " + CharacterInfo.Name(_puzzle.Level.Roster[e.Index]) + " (boucle " + (e.Index + 1) + ") n'a pas pu agir.";
            }
            return "";
        }

        private void Refresh(bool snap)
        {
            GameState s = _puzzle.State;
            int cur = _puzzle.CurrentLoop;

            _blocked.Clear();
            for (int k = 0; k < _puzzle.CharacterCount; k++)
                _blocked.Add(k < cur && s.Turn > 0 && _puzzle.ResultAt(k, s.Turn - 1) == ActionResult.Blocked);
            _board.SetState(s, cur, snap, _blocked);

            _future = _puzzle.PredictFuture();

            _sight.Clear();
            for (int i = 0; i < s.Sentinels.Length; i++)
            {
                var cells = new List<Cell>();
                TurnResolver.SightCells(s, i, cells);
                _sight.Add(cells);
            }

            _moveTargets.Clear();
            _abilityTargets.Clear();
            CharacterState me = s.Characters[cur];
            for (int d = 0; d < 4; d++)
            {
                var dir = (Dir)d;
                if (_puzzle.CanAct(CharAction.Move(dir))) _moveTargets[me.Pos.Step(dir)] = CharAction.Move(dir);
                if (_puzzle.CanAct(CharAction.Ability(dir)))
                {
                    Cell target = me.Type == CharacterType.Scout ? me.Pos.Step(dir).Step(dir) : me.Pos.Step(dir);
                    _abilityTargets[target] = CharAction.Ability(dir);
                }
            }

            if (me.Captured && !_puzzle.Won) _status = "Capturé. Annulez ou terminez la boucle.";
            _hud.Refresh(_puzzle, _status);

            if (_puzzle.Won)
            {
                _resultDelay = 0.6f;
                PlayerPrefs.SetInt("chronotrap.done." + _puzzle.Level.Id, 1);
                PlayerPrefs.SetInt(UnlockedKey, Mathf.Max(PlayerPrefs.GetInt(UnlockedKey, 0), _levelIndex + 1));
                PlayerPrefs.Save();
                _completed.Add(_levelIndex);
            }
            else if (_puzzle.Failed)
            {
                _resultDelay = 0.6f;
            }
        }

        private void OnResultPrimary()
        {
            _hud.HideResult();
            if (_puzzle != null && _puzzle.Won)
            {
                if (_levelIndex + 1 < _levels.Count) StartLevel(_levelIndex + 1);
                else ShowMenu();
            }
            else
            {
                Edit(_puzzle.Undo);
            }
        }

        private void OnResultSecondary()
        {
            _hud.HideResult();
            StartLevel(_levelIndex);
        }

        // ------------------------------------------------------------------ boucle Unity

        private void Update()
        {
            if (_puzzle == null) return;

            if (_resultDelay > 0f)
            {
                _resultDelay -= Time.deltaTime;
                if (_resultDelay <= 0f) ShowResult();
            }

            if (!_hud.ResultVisible) HandleKeyboard();
            HandleMouse();
            DrawOverlays();
        }

        private void ShowResult()
        {
            if (_puzzle.Won)
            {
                bool last = _levelIndex + 1 >= _levels.Count;
                _hud.ShowResult("Niveau terminé",
                    "Résolu au tour " + _puzzle.State.Turn + " avec " + (_puzzle.CurrentLoop + 1) + " boucle(s).",
                    last ? "Retour au menu" : "Niveau suivant", "Rejouer");
            }
            else if (_puzzle.Failed)
            {
                _hud.ShowResult("Temps écoulé", "Plus aucun personnage ne peut entrer dans la boucle.",
                    "Annuler le dernier coup", "Recommencer le niveau");
            }
        }

        private void HandleKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { ShowMenu(); return; }

            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (ctrl && Input.GetKeyDown(KeyCode.Z)) { Edit(_puzzle.Undo); return; }
            if (ctrl && Input.GetKeyDown(KeyCode.Y)) { Edit(_puzzle.Redo); return; }
            if (ctrl) return;
            if (Input.GetKeyDown(KeyCode.Backspace)) { Edit(_puzzle.Undo); return; }
            if (Input.GetKeyDown(KeyCode.R)) { Edit(() => { _puzzle.RestartLoop(); return true; }); return; }
            if (Input.GetKeyDown(KeyCode.Space)) { TryAct(CharAction.Wait); return; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { EndLoop(); return; }

            bool ability = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Dir? dir = null;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z)) dir = Dir.North;
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) dir = Dir.East;
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) dir = Dir.South;
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q)) dir = Dir.West;
            if (dir.HasValue) TryAct(ability ? CharAction.Ability(dir.Value) : CharAction.Move(dir.Value));
        }

        private void HandleMouse()
        {
            _hasHover = false;
            if (_hud.ResultVisible || _hud.IsPointerOverUI(Input.mousePosition)) return;

            Vector3 world = _cam.ScreenToWorldPoint(Input.mousePosition);
            _hover = IsoGrid.ToCell(world);
            _hasHover = _puzzle.Level.InBounds(_hover) && _puzzle.Level.TileAt(_hover) != TileType.Void;
            if (!_hasHover) return;

            if (Input.GetMouseButtonDown(0) && _moveTargets.TryGetValue(_hover, out CharAction move)) TryAct(move);
            else if (Input.GetMouseButtonDown(1) && _abilityTargets.TryGetValue(_hover, out CharAction ab)) TryAct(ab);
        }

        // ------------------------------------------------------------------ surcouches

        private void DrawOverlays()
        {
            _board.BeginOverlays();
            GameState s = _puzzle.State;
            int cur = _puzzle.CurrentLoop;

            foreach (List<Cell> cells in _sight)
                foreach (Cell c in cells)
                    _board.Overlay("tile_fill", c.X, c.Y, WithAlpha(Palette.Sight, 0.42f), 0);

            // Ronde à venir des sentinelles (trois prochains tours).
            for (int i = 0; i < s.Sentinels.Length; i++)
                for (int t = 1; t < Mathf.Min(4, _future.Count); t++)
                {
                    Cell p = _future[t].Sentinels[i].Pos;
                    _board.Overlay("dot", p.X, p.Y, WithAlpha(Palette.Sight, 0.9f - 0.25f * t), 1);
                }

            // Trajets à venir des boucles précédentes.
            for (int k = 0; k < cur; k++)
            {
                Color col = Palette.Character(s.Level.Roster[k]);
                Cell last = s.Characters[k].Pos;
                for (int t = 1; t < _future.Count; t++)
                {
                    CharacterState c = _future[t].Characters[k];
                    if (!c.Active || c.Pos == last) continue;
                    float fade = Mathf.Lerp(0.9f, 0.25f, (t - 1) / (float)Mathf.Max(1, _future.Count - 2));
                    _board.Overlay("dot", c.Pos.X, c.Pos.Y, new Color(col.r, col.g, col.b, fade), 1);
                    last = c.Pos;
                }
                if (_future.Count > 1 && _future[1].Characters[k].Active && _future[1].Characters[k].Pos != s.Characters[k].Pos)
                {
                    Cell next = _future[1].Characters[k].Pos;
                    _board.Overlay(CharacterInfo.SpriteName(s.Level.Roster[k]), next.X, next.Y, new Color(1f, 1f, 1f, 0.3f), 6, false);
                }
            }

            if (!_puzzle.Won && s.Characters[cur].Active)
            {
                Vector2 p = _board.ShownPosition(cur);
                _board.Overlay("highlight", p.x, p.y, Palette.Character(s.Level.Roster[cur]), 2);

                foreach (KeyValuePair<Cell, CharAction> t in _moveTargets)
                    _board.Overlay("highlight", t.Key.X, t.Key.Y, WithAlpha(Palette.Move, Hovered(t.Key) ? 0.95f : 0.45f), 3);
                foreach (KeyValuePair<Cell, CharAction> t in _abilityTargets)
                    _board.Overlay("highlight", t.Key.X, t.Key.Y, WithAlpha(Palette.Ability, Hovered(t.Key) ? 0.95f : 0.45f), 4);
            }

            if (_hasHover && !_moveTargets.ContainsKey(_hover) && !_abilityTargets.ContainsKey(_hover))
                _board.Overlay("highlight", _hover.X, _hover.Y, new Color(1f, 1f, 1f, 0.15f), 5);

            _board.EndOverlays();
        }

        private bool Hovered(Cell c) => _hasHover && _hover == c;

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ------------------------------------------------------------------ caméra

        private void LateUpdate()
        {
            if (_puzzle == null) return;
            Rect area = _hud.BoardViewport();
            float left = area.xMin, right = area.xMax, bottom = area.yMin, top = area.yMax;
            Bounds b = _board.WorldBounds;
            float aspect = _cam.aspect;
            float size = Mathf.Max(b.size.y / (2f * (top - bottom)), b.size.x / (2f * aspect * (right - left))) * 1.08f;
            _cam.orthographicSize = size;
            float vx = (left + right) / 2f, vy = (bottom + top) / 2f;
            Vector3 c = b.center;
            _cam.transform.position = new Vector3(c.x - (vx - 0.5f) * 2f * size * aspect, c.y - (vy - 0.5f) * 2f * size, -10f);
        }
    }
}
