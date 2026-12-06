using System.Collections.Generic;
using ChronoTrap.Sim;
using UnityEngine;

namespace ChronoTrap.Presentation
{
    // Affiche un GameState en isométrique. Ne modifie jamais l'état : il reçoit l'état
    // à afficher (SetState) et anime les entités vers leurs nouvelles cases.
    public sealed class BoardView : MonoBehaviour
    {
        private const int FloorLayer = -30000;
        private const int DecalLayer = -20000;
        private const int OverlayLayer = -10000;
        private const float StepDuration = 0.16f;

        private sealed class Mover
        {
            public SpriteRenderer Renderer;
            public Vector2 From, To, Shown;
            public float T = 1f;
            public int Sub;
            public bool Hop;
        }

        private LevelDef _level;
        private Transform _staticRoot;
        private readonly List<Mover> _characters = new List<Mover>();
        private readonly List<Mover> _crates = new List<Mover>();
        private readonly List<Mover> _sentinels = new List<Mover>();
        private readonly List<SpriteRenderer> _doors = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _plates = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _pits = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _markers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _overlays = new List<SpriteRenderer>();
        private int _overlayCount;
        private GameState _state;
        private int _currentLoop;
        private readonly bool[] _blocked = new bool[8];

        public Bounds WorldBounds { get; private set; }

        public void Build(LevelDef level)
        {
            _level = level;
            if (_staticRoot != null) Destroy(_staticRoot.gameObject);
            _staticRoot = new GameObject("Board").transform;
            _staticRoot.SetParent(transform, false);
            _characters.Clear(); _crates.Clear(); _sentinels.Clear();
            _doors.Clear(); _plates.Clear(); _pits.Clear(); _markers.Clear(); _overlays.Clear();
            _overlayCount = 0;

            var bounds = new Bounds(IsoGrid.ToWorld(level.Width / 2f, level.Height / 2f), Vector3.zero);
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                {
                    var cell = new Cell(x, y);
                    TileType tile = level.TileAt(cell);
                    if (tile == TileType.Void) continue;
                    bounds.Encapsulate(IsoGrid.ToWorld(x, y) + new Vector3(0.5f, 0.35f));
                    bounds.Encapsulate(IsoGrid.ToWorld(x, y) - new Vector3(0.5f, 0.35f));

                    switch (tile)
                    {
                        case TileType.Wall:
                            Place("wall", cell, IsoGrid.Order(x, y, 1));
                            break;
                        case TileType.Exit:
                            Place("exit", cell, FloorLayer + x + y);
                            break;
                        case TileType.Pit:
                            _pits.Add(Place("pit", cell, FloorLayer + x + y));
                            break;
                        default:
                            Place(((x + y) & 1) == 0 ? "floor_a" : "floor_b", cell, FloorLayer + x + y);
                            break;
                    }
                }
            WorldBounds = bounds;

            foreach (PlateDef p in level.Plates)
            {
                SpriteRenderer r = Place("plate", p.Cell, DecalLayer + p.Cell.X + p.Cell.Y);
                r.color = Palette.Group(p.Group);
                _plates.Add(r);
            }
            foreach (DoorDef d in level.Doors)
            {
                SpriteRenderer r = Place("door_closed", d.Cell, IsoGrid.Order(d.Cell.X, d.Cell.Y, 2));
                r.color = Palette.Group(d.Group);
                _doors.Add(r);
            }
            for (int i = 0; i < level.Roster.Count; i++)
            {
                _characters.Add(NewMover(CharacterInfo.SpriteName(level.Roster[i]), level.Spawns[i], 5, true));
                SpriteRenderer marker = Place("icon_blocked", level.Spawns[i], 0);
                marker.color = Palette.Blocked;
                marker.transform.localScale = Vector3.one * 0.45f;
                _markers.Add(marker);
            }
            foreach (CrateDef c in level.Crates)
                _crates.Add(NewMover(c.Heavy ? "heavy" : "crate", c.Cell, 3, false));
            foreach (SentinelDef s in level.Sentinels)
                _sentinels.Add(NewMover("sentinel", s.Cell, 4, false));
        }

        private SpriteRenderer Place(string sprite, Cell cell, int order)
        {
            var go = new GameObject(sprite);
            go.transform.SetParent(_staticRoot, false);
            go.transform.localPosition = IsoGrid.ToWorld(cell);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Sprites.Get(sprite);
            r.sortingOrder = order;
            return r;
        }

        private Mover NewMover(string sprite, Cell cell, int sub, bool hop)
        {
            var pos = new Vector2(cell.X, cell.Y);
            return new Mover { Renderer = Place(sprite, cell, 0), From = pos, To = pos, Shown = pos, Sub = sub, Hop = hop };
        }

        // blocked[k] : le personnage k vient de voir une action enregistrée échouer.
        public void SetState(GameState state, int currentLoop, bool snap, IList<bool> blocked = null)
        {
            _state = state;
            _currentLoop = currentLoop;
            for (int i = 0; i < _blocked.Length; i++) _blocked[i] = blocked != null && i < blocked.Count && blocked[i];

            for (int i = 0; i < state.Characters.Length; i++)
                SetTarget(_characters[i], state.Characters[i].Pos, snap);
            for (int i = 0; i < state.Crates.Length; i++)
                SetTarget(_crates[i], state.Crates[i].Pos, snap);
            for (int i = 0; i < state.Sentinels.Length; i++)
                SetTarget(_sentinels[i], state.Sentinels[i].Pos, snap);

            for (int i = 0; i < _plates.Count; i++)
                _plates[i].sprite = Sprites.Get(state.IsPlatePressed(i) ? "plate_down" : "plate");
            for (int i = 0; i < _pits.Count; i++)
                _pits[i].sprite = Sprites.Get(state.PitFilled[i] ? "pit_filled" : "pit");
            for (int i = 0; i < _doors.Count; i++)
                _doors[i].sprite = Sprites.Get(state.DoorOpen[i] ? "door_open" : "door_closed");
        }

        private static void SetTarget(Mover m, Cell cell, bool snap)
        {
            var target = new Vector2(cell.X, cell.Y);
            if (snap || Vector2.Distance(m.Shown, target) > 2.5f)
            {
                m.From = m.To = m.Shown = target;
                m.T = 1f;
                return;
            }
            if (target == m.To) return;
            m.From = m.Shown;
            m.To = target;
            m.T = 0f;
        }

        private void Update()
        {
            if (_state == null) return;
            float dt = Time.deltaTime;

            for (int i = 0; i < _characters.Count; i++)
            {
                CharacterState c = _state.Characters[i];
                Mover m = _characters[i];
                Animate(m, dt);
                m.Renderer.enabled = true;
                Color tint = Color.white;
                if (!c.Present) tint.a = 0.22f;                          // personnage d'une boucle future
                else if (c.Captured) tint = new Color(0.45f, 0.45f, 0.55f, 0.45f);
                m.Renderer.color = tint;

                SpriteRenderer marker = _markers[i];
                marker.enabled = _blocked[i] && c.Active;
                marker.transform.localPosition = IsoGrid.ToWorld(m.Shown.x, m.Shown.y) + new Vector3(0f, 1.05f + Mathf.Sin(Time.time * 6f) * 0.04f);
                marker.sortingOrder = 30000;
            }
            for (int i = 0; i < _crates.Count; i++)
            {
                Animate(_crates[i], dt);
                _crates[i].Renderer.enabled = !_state.Crates[i].Sunk || _crates[i].T < 1f;
            }
            for (int i = 0; i < _sentinels.Count; i++)
            {
                Animate(_sentinels[i], dt);
                float bob = Mathf.Sin(Time.time * 3f + i) * 0.03f;
                _sentinels[i].Renderer.transform.localPosition += new Vector3(0f, bob);
            }

            for (int i = 0; i < _doors.Count; i++)
            {
                Color c = Palette.Group(_level.Doors[i].Group);
                if (_state.DoorFrozen[i] > 0)
                    c = Color.Lerp(c, Palette.Ability, 0.5f + 0.25f * Mathf.Sin(Time.time * 5f));
                if (!_state.DoorOpen[i]) c.a = 0.85f;
                _doors[i].color = c;
            }
        }

        private static void Animate(Mover m, float dt)
        {
            float duration = StepDuration * Mathf.Max(1f, Vector2.Distance(m.From, m.To));
            m.T = Mathf.Min(1f, m.T + dt / duration);
            float k = 1f - (1f - m.T) * (1f - m.T);
            m.Shown = Vector2.Lerp(m.From, m.To, k);

            float hop = m.Hop && m.T < 1f ? Mathf.Sin(m.T * Mathf.PI) * 0.12f * Vector2.Distance(m.From, m.To) : 0f;
            m.Renderer.transform.localPosition = IsoGrid.ToWorld(m.Shown.x, m.Shown.y) + new Vector3(0f, hop);

            // Pendant un déplacement, on trie selon la case la plus en avant pour ne pas passer derrière un mur.
            float depthX = Mathf.Max(m.From.x, m.To.x), depthY = Mathf.Max(m.From.y, m.To.y);
            if (m.T >= 1f) { depthX = m.To.x; depthY = m.To.y; }
            m.Renderer.sortingOrder = IsoGrid.Order(depthX, depthY, m.Sub);
        }

        // --- Surcouches redessinées à chaque frame par le contrôleur

        public void BeginOverlays() { _overlayCount = 0; }

        // Au sol (sous les objets) ou, si onFloor est faux, triée avec les objets (fantômes).
        public void Overlay(string sprite, float x, float y, Color color, int sub, bool onFloor = true, float scale = 1f)
        {
            if (_overlayCount == _overlays.Count)
            {
                var go = new GameObject("overlay");
                go.transform.SetParent(_staticRoot, false);
                _overlays.Add(go.AddComponent<SpriteRenderer>());
            }
            SpriteRenderer r = _overlays[_overlayCount++];
            r.enabled = true;
            r.sprite = Sprites.Get(sprite);
            r.color = color;
            r.transform.localPosition = IsoGrid.ToWorld(x, y);
            r.transform.localScale = Vector3.one * scale;
            r.sortingOrder = (onFloor ? OverlayLayer : 0) + IsoGrid.Order(x, y, sub);
        }

        public void EndOverlays()
        {
            for (int i = _overlayCount; i < _overlays.Count; i++) _overlays[i].enabled = false;
        }

        public Vector2 ShownPosition(int character) => _characters[character].Shown;
    }
}
