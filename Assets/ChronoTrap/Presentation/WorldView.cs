using System.Collections.Generic;
using ChronoTrap.Sim;
using UnityEngine;

namespace ChronoTrap.Presentation
{
    /// <summary>
    /// Rendu de l'état de simulation. LECTURE SEULE : la vue n'écrit jamais dans GameState.
    /// Les positions sont interpolées entre le tick précédent et le tick courant (alpha = fraction
    /// de tick écoulée), ce qui donne un rendu fluide à n'importe quel framerate alors que la
    /// simulation tourne à 60 Hz fixes.
    /// </summary>
    public sealed class WorldView : MonoBehaviour
    {
        private static readonly Color FloorColor = PresentationUtil.Hex("#1c1e29");
        private static readonly Color FloorAltColor = PresentationUtil.Hex("#202331");
        private static readonly Color WallColor = PresentationUtil.Hex("#454a68");
        private static readonly Color PillarColor = PresentationUtil.Hex("#565c80");
        private static readonly Color DoorOpenColor = PresentationUtil.Hex("#2a2d3e");
        private static readonly Color DoorClosedColor = PresentationUtil.Hex("#e8a838");
        private static readonly Color PlayerColor = PresentationUtil.Hex("#4fd8c8");
        private static readonly Color PlayerBulletColor = PresentationUtil.Hex("#fff3b0");
        private static readonly Color EnemyBulletColor = PresentationUtil.Hex("#ff5fa2");
        private static readonly Color PortalColor = PresentationUtil.Hex("#8f7bff");

        private Camera _cam;
        private Level _level;
        private Texture2D _mapTex;
        private SpriteRenderer _map;
        private SpriteRenderer _player, _aim, _ghost, _portal;
        private readonly List<SpriteRenderer> _trail = new List<SpriteRenderer>();
        private RoomStatus[] _lastStatus;
        private readonly List<List<int>> _doorTiles = new List<List<int>>();

        private readonly Dictionary<int, SpriteRenderer> _enemyViews = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> _bulletViews = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, Vector2> _prevPos = new Dictionary<int, Vector2>();
        private readonly Dictionary<int, float> _flashUntil = new Dictionary<int, float>();
        private readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _toRemove = new List<int>();
        private Vector2 _prevPlayer;

        private readonly List<Fx> _fx = new List<Fx>();
        private float _shake;
        private float _hurtFlash;

        public Vector2 PlayerRenderPos { get; private set; }
        public float HurtFlash => _hurtFlash;

        private sealed class Fx
        {
            public SpriteRenderer Sr;
            public float Age, Life;
            public Vector3 From, To;
            public Color Color;
        }

        public void Init(Camera cam)
        {
            _cam = cam;
            _map = NewSprite("Map", null, 0);
            _portal = NewSprite("Portal", PrimitiveSprites.Ring, 1);
            _ghost = NewSprite("RewindGhost", PrimitiveSprites.Circle, 2);
            _player = NewSprite("Player", PrimitiveSprites.Circle, 10);
            _aim = NewSprite("Aim", PrimitiveSprites.Square, 11);
            _player.color = PlayerColor;
            _aim.color = new Color(1f, 1f, 1f, 0.8f);
            _portal.color = PortalColor;
        }

        private SpriteRenderer NewSprite(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // ---------------------------------------------------------------- Carte

        private void BindLevel(GameState s)
        {
            _level = s.Level;
            if (_mapTex != null) Destroy(_mapTex);
            _mapTex = new Texture2D(_level.Width, _level.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            _doorTiles.Clear();
            for (int i = 0; i < _level.Rooms.Count; i++) _doorTiles.Add(new List<int>());

            var px = new Color32[_level.Width * _level.Height];
            for (int y = 0; y < _level.Height; y++)
                for (int x = 0; x < _level.Width; x++)
                {
                    int i = y * _level.Width + x;
                    Tile t = _level.Tiles[i];
                    px[i] = TileColor(t, x, y, false);
                    if (t == Tile.Door && _level.DoorOwner[i] >= 0) _doorTiles[_level.DoorOwner[i]].Add(i);
                }
            _mapTex.SetPixels32(px);
            _mapTex.Apply();
            _map.sprite = Sprite.Create(_mapTex, new Rect(0, 0, _level.Width, _level.Height), Vector2.zero, 1f);

            _lastStatus = new RoomStatus[s.Rooms.Length];
            for (int i = 0; i < _lastStatus.Length; i++) _lastStatus[i] = RoomStatus.Idle;

            _portal.transform.position = _level.PortalPos.ToVector2();
            _portal.transform.localScale = Vector3.one * 1.6f;

            ClearEntities();
            PlayerRenderPos = _prevPlayer = s.Player.Pos.ToVector2();
            SnapCamera();
        }

        private static Color32 TileColor(Tile t, int x, int y, bool doorClosed)
        {
            switch (t)
            {
                case Tile.Floor: return ((x + y) & 1) == 0 ? FloorColor : FloorAltColor;
                case Tile.Wall: return WallColor;
                case Tile.Pillar: return PillarColor;
                case Tile.Door: return doorClosed ? DoorClosedColor : DoorOpenColor;
                default: return Color.black;
            }
        }

        private void RefreshDoors(GameState s)
        {
            bool dirty = false;
            for (int r = 0; r < s.Rooms.Length; r++)
            {
                if (s.Rooms[r].Status == _lastStatus[r]) continue;
                _lastStatus[r] = s.Rooms[r].Status;
                bool closed = s.Rooms[r].Status == RoomStatus.Combat;
                foreach (int i in _doorTiles[r])
                    _mapTex.SetPixel(i % _level.Width, i / _level.Width, TileColor(Tile.Door, 0, 0, closed));
                dirty = true;
            }
            if (dirty) _mapTex.Apply();
        }

        // ---------------------------------------------------------------- Cycle

        /// <summary>Mémorise les positions avant un tick, pour l'interpolation.</summary>
        public void BeforeStep(GameState s)
        {
            if (_level != s.Level) return;
            _prevPlayer = s.Player.Pos.ToVector2();
            _prevPos.Clear();
            foreach (Enemy e in s.Enemies) _prevPos[e.Id] = e.Pos.ToVector2();
            foreach (Bullet b in s.Bullets) _prevPos[b.Id] = b.Pos.ToVector2();
        }

        public void OnEvents(SimEvents ev, GameState s)
        {
            for (int i = 0; i < ev.Count; i++)
            {
                SimEvent e = ev[i];
                Vector2 p = e.Pos.ToVector2();
                switch (e.Type)
                {
                    case SimEventType.Rewind:
                        Vector2 from = e.Pos2.ToVector2();
                        _prevPlayer = p; // téléportation : pas d'interpolation
                        for (int k = 0; k <= 6; k++)
                            Spawn(PrimitiveSprites.Circle, Vector2.Lerp(from, p, k / 6f), 0.7f, 0.7f, new Color(PlayerColor.r, PlayerColor.g, PlayerColor.b, 0.5f), 0.25f + k * 0.04f);
                        Spawn(PrimitiveSprites.Ring, p, 0.5f, GameConfig.RewindBurstRadius.ToFloat() * 2f, PlayerColor, 0.35f);
                        _shake = Mathf.Max(_shake, 0.25f);
                        break;
                    case SimEventType.PlayerHit:
                        _shake = Mathf.Max(_shake, 0.3f);
                        _hurtFlash = 0.25f;
                        break;
                    case SimEventType.EnemyHit:
                        _flashUntil[e.Value] = Time.time + 0.08f;
                        break;
                    case SimEventType.EnemyKilled:
                        Spawn(PrimitiveSprites.Ring, p, 0.3f, 1.6f, EnemyColor((EnemyType)e.Value), 0.25f);
                        _shake = Mathf.Max(_shake, 0.12f);
                        break;
                    case SimEventType.BulletImpact:
                        Spawn(PrimitiveSprites.Circle, p, 0.35f, 0.05f, e.Value == 0 ? PlayerBulletColor : EnemyBulletColor, 0.12f);
                        break;
                    case SimEventType.RoomLocked:
                        _shake = Mathf.Max(_shake, 0.15f);
                        break;
                }
            }
        }

        public void Render(GameState s, float alpha, bool showRewindPreview)
        {
            if (_level != s.Level) BindLevel(s);
            RefreshDoors(s);

            // Joueur
            Vector2 pp = Vector2.Lerp(_prevPlayer, s.Player.Pos.ToVector2(), alpha);
            PlayerRenderPos = pp;
            float size = GameConfig.PlayerHalfSize.ToFloat() * 2f + 0.1f;
            _player.transform.position = pp;
            _player.transform.localScale = Vector3.one * size;
            bool blink = s.Player.InvulnTicks > 0 && (Time.time * 20f) % 2f < 1f;
            _player.color = blink ? new Color(1f, 1f, 1f, 0.6f) : PlayerColor;
            _player.enabled = s.Phase != RunPhase.Dead;

            Vector2 aimDir = FixMath.Direction(s.Player.Aim).ToVector2();
            _aim.transform.position = pp + aimDir * 0.6f;
            _aim.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg);
            _aim.transform.localScale = new Vector3(0.35f, 0.12f, 1f);
            _aim.enabled = _player.enabled;

            RenderRewindPreview(s, showRewindPreview);

            // Ennemis et balles
            SyncEnemies(s, alpha);
            SyncBullets(s, alpha);

            _portal.transform.Rotate(0f, 0f, 90f * Time.deltaTime);

            UpdateFx();
            UpdateCamera(pp);
            if (_hurtFlash > 0f) _hurtFlash -= Time.deltaTime;
        }

        private void RenderRewindPreview(GameState s, bool show)
        {
            Player p = s.Player;
            bool ready = show && p.RewindCooldown == 0 && s.Phase == RunPhase.Playing;
            bool hasTarget = RewindSystem.TryFindTarget(s, out FixVec2 target, out _);
            _ghost.enabled = ready && hasTarget;
            if (_ghost.enabled)
            {
                _ghost.transform.position = target.ToVector2();
                _ghost.transform.localScale = Vector3.one * (GameConfig.PlayerHalfSize.ToFloat() * 2f + 0.1f);
                float pulse = 0.25f + 0.1f * Mathf.Sin(Time.time * 6f);
                _ghost.color = new Color(PlayerColor.r, PlayerColor.g, PlayerColor.b, pulse);
            }

            // Traînée temporelle : un point tous les 8 ticks de l'historique.
            int dots = ready ? p.History.Count / 8 : 0;
            while (_trail.Count < dots) _trail.Add(NewSprite("Trail", PrimitiveSprites.Circle, 1));
            for (int i = 0; i < _trail.Count; i++)
            {
                bool on = i < dots;
                _trail[i].enabled = on;
                if (!on) continue;
                int idx = i * 8;
                _trail[i].transform.position = p.History.PosAt(idx).ToVector2();
                _trail[i].transform.localScale = Vector3.one * 0.18f;
                float t = idx / (float)GameConfig.RewindWindowTicks;
                _trail[i].color = new Color(PlayerColor.r, PlayerColor.g, PlayerColor.b, 0.15f + 0.25f * (1f - t));
            }
        }

        private static Color EnemyColor(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Tank: return PresentationUtil.Hex("#f0954a");
                case EnemyType.Shooter: return PresentationUtil.Hex("#b17af2");
                default: return PresentationUtil.Hex("#ef5b5b");
            }
        }

        private void SyncEnemies(GameState s, float alpha)
        {
            _seen.Clear();
            foreach (Enemy e in s.Enemies)
            {
                _seen.Add(e.Id);
                if (!_enemyViews.TryGetValue(e.Id, out SpriteRenderer sr))
                {
                    sr = Rent(e.Type == EnemyType.Tank ? PrimitiveSprites.Square : PrimitiveSprites.Circle, 5);
                    _enemyViews[e.Id] = sr;
                }
                Vector2 cur = e.Pos.ToVector2();
                Vector2 prev = _prevPos.TryGetValue(e.Id, out Vector2 pv) ? pv : cur;
                sr.transform.position = Vector2.Lerp(prev, cur, alpha);
                float size = EnemySystem.HalfSize(e.Type).ToFloat() * 2f;

                Color c = EnemyColor(e.Type);
                if (!e.Active)
                {
                    // Annonce d'apparition : silhouette qui grandit et clignote.
                    float k = 1f - e.SpawnDelay / (float)GameConfig.EnemySpawnDelayTicks;
                    size *= Mathf.Lerp(0.3f, 1f, k);
                    c.a = 0.3f + 0.3f * Mathf.Sin(Time.time * 25f);
                }
                else if (_flashUntil.TryGetValue(e.Id, out float until) && Time.time < until)
                {
                    c = Color.white;
                }
                sr.color = c;
                sr.transform.localScale = Vector3.one * size;
            }
            Release(_enemyViews);
        }

        private void SyncBullets(GameState s, float alpha)
        {
            _seen.Clear();
            foreach (Bullet b in s.Bullets)
            {
                _seen.Add(b.Id);
                if (!_bulletViews.TryGetValue(b.Id, out SpriteRenderer sr))
                {
                    sr = Rent(PrimitiveSprites.Circle, 8);
                    sr.color = b.Faction == Faction.Player ? PlayerBulletColor : EnemyBulletColor;
                    sr.transform.localScale = Vector3.one * (b.Radius.ToFloat() * 2f + 0.06f);
                    _bulletViews[b.Id] = sr;
                }
                Vector2 cur = b.Pos.ToVector2();
                Vector2 prev = _prevPos.TryGetValue(b.Id, out Vector2 pv) ? pv : cur;
                sr.transform.position = Vector2.Lerp(prev, cur, alpha);
            }
            Release(_bulletViews);
        }

        private SpriteRenderer Rent(Sprite sprite, int order)
        {
            SpriteRenderer sr = _pool.Count > 0 ? _pool.Pop() : NewSprite("Entity", sprite, order);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.gameObject.SetActive(true);
            return sr;
        }

        private void Release(Dictionary<int, SpriteRenderer> views)
        {
            _toRemove.Clear();
            foreach (var kv in views)
                if (!_seen.Contains(kv.Key)) _toRemove.Add(kv.Key);
            foreach (int id in _toRemove)
            {
                SpriteRenderer sr = views[id];
                sr.gameObject.SetActive(false);
                _pool.Push(sr);
                views.Remove(id);
                _flashUntil.Remove(id);
            }
        }

        private void ClearEntities()
        {
            _seen.Clear();
            Release(_enemyViews);
            Release(_bulletViews);
            _prevPos.Clear();
        }

        // ---------------------------------------------------------------- Effets & caméra

        private void Spawn(Sprite sprite, Vector2 pos, float fromScale, float toScale, Color color, float life)
        {
            SpriteRenderer sr = Rent(sprite, 20);
            sr.transform.position = pos;
            _fx.Add(new Fx
            {
                Sr = sr, Life = life, Color = color,
                From = Vector3.one * fromScale, To = Vector3.one * toScale,
            });
        }

        private void UpdateFx()
        {
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                Fx f = _fx[i];
                f.Age += Time.deltaTime;
                float t = f.Age / f.Life;
                if (t >= 1f)
                {
                    f.Sr.gameObject.SetActive(false);
                    _pool.Push(f.Sr);
                    _fx.RemoveAt(i);
                    continue;
                }
                f.Sr.transform.localScale = Vector3.Lerp(f.From, f.To, t);
                Color c = f.Color;
                c.a *= 1f - t;
                f.Sr.color = c;
            }
        }

        private void UpdateCamera(Vector2 target)
        {
            Vector3 pos = _cam.transform.position;
            Vector2 smoothed = Vector2.Lerp(pos, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            Vector2 offset = _shake > 0f ? Random.insideUnitCircle * _shake * 0.6f : Vector2.zero;
            _shake = Mathf.Max(0f, _shake - Time.deltaTime * 1.5f);
            _cam.transform.position = new Vector3(smoothed.x + offset.x, smoothed.y + offset.y, -10f);
        }

        private void SnapCamera()
        {
            _cam.transform.position = new Vector3(PlayerRenderPos.x, PlayerRenderPos.y, -10f);
        }
    }
}
