using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    public enum RunPhase : byte { Playing, Dead, Victory }

    public sealed class Player
    {
        public FixVec2 Pos;
        public int Hp;
        public int MaxHp;
        public int InvulnTicks;
        public int FireCooldown;
        public int RewindCooldown;
        public byte Aim;
        public readonly RewindHistory History = new RewindHistory(GameConfig.RewindWindowTicks);

        public void Write(StateWriter w)
        {
            w.WriteVec(Pos);
            w.WriteInt(Hp);
            w.WriteInt(MaxHp);
            w.WriteInt(InvulnTicks);
            w.WriteInt(FireCooldown);
            w.WriteInt(RewindCooldown);
            w.WriteByte(Aim);
            History.Write(w);
        }

        public void ReadInto(StateReader r)
        {
            Pos = r.ReadVec();
            Hp = r.ReadInt();
            MaxHp = r.ReadInt();
            InvulnTicks = r.ReadInt();
            FireCooldown = r.ReadInt();
            RewindCooldown = r.ReadInt();
            Aim = r.ReadByte();
            History.ReadInto(r);
        }
    }

    /// <summary>
    /// État COMPLET de la simulation. Règle d'or : tout ce qui influence le tick suivant est ici,
    /// et tout ce qui est ici est sérialisé par Write (donc inclus dans le hash et les snapshots).
    /// Les entités sont dans des List (ordre d'insertion stable, Id croissants), jamais dans
    /// des Dictionary/HashSet dont l'ordre d'itération n'est pas garanti.
    /// </summary>
    public sealed class GameState
    {
        public ulong Seed;
        public int Tick;
        public int Floor;
        public RunPhase Phase;
        public int NextEntityId;
        public int Kills;
        public DeterministicRandom Rng;
        public readonly Player Player = new Player();
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Bullet> Bullets = new List<Bullet>();
        public RoomState[] Rooms;

        /// <summary>Géométrie dérivée de (Seed, Floor) : non sérialisée, régénérée à la lecture.</summary>
        public Level Level;

        public int AllocateId() => NextEntityId++;

        public void Write(StateWriter w)
        {
            w.WriteULong(Seed);
            w.WriteInt(Tick);
            w.WriteInt(Floor);
            w.WriteByte((byte)Phase);
            w.WriteInt(NextEntityId);
            w.WriteInt(Kills);
            Rng.Write(w);
            Player.Write(w);
            w.WriteInt(Enemies.Count);
            for (int i = 0; i < Enemies.Count; i++) Enemies[i].Write(w);
            w.WriteInt(Bullets.Count);
            for (int i = 0; i < Bullets.Count; i++) Bullets[i].Write(w);
            w.WriteInt(Rooms.Length);
            for (int i = 0; i < Rooms.Length; i++) Rooms[i].Write(w);
        }

        /// <summary>
        /// Reconstruit un état depuis un snapshot. Si l'appelant fournit le Level déjà généré pour
        /// ce (seed, étage), il est réutilisé pour éviter une régénération.
        /// </summary>
        public static GameState Read(StateReader r, Level cachedLevel = null)
        {
            var s = new GameState();
            s.Seed = r.ReadULong();
            s.Tick = r.ReadInt();
            s.Floor = r.ReadInt();
            s.Phase = (RunPhase)r.ReadByte();
            s.NextEntityId = r.ReadInt();
            s.Kills = r.ReadInt();
            s.Rng = DeterministicRandom.Read(r);
            s.Player.ReadInto(r);
            int enemyCount = r.ReadInt();
            for (int i = 0; i < enemyCount; i++) s.Enemies.Add(Enemy.Read(r));
            int bulletCount = r.ReadInt();
            for (int i = 0; i < bulletCount; i++) s.Bullets.Add(Bullet.Read(r));
            int roomCount = r.ReadInt();
            s.Rooms = new RoomState[roomCount];
            for (int i = 0; i < roomCount; i++) s.Rooms[i] = RoomState.Read(r);
            bool cacheValid = cachedLevel != null && cachedLevel.Seed == s.Seed && cachedLevel.Floor == s.Floor;
            s.Level = cacheValid ? cachedLevel : LevelGenerator.Generate(s.Seed, s.Floor);
            return s;
        }

        public byte[] Snapshot()
        {
            var w = new StateWriter();
            Write(w);
            return w.ToArray();
        }

        public static GameState Restore(byte[] snapshot, Level cachedLevel = null)
        {
            return Read(new StateReader(snapshot), cachedLevel);
        }

        public GameState Clone() => Restore(Snapshot(), Level);

        /// <summary>Hash FNV-1a 64 de l'état sérialisé : deux états égaux ont le même hash.</summary>
        public ulong ComputeHash(StateWriter scratch = null)
        {
            var w = scratch ?? new StateWriter();
            w.Reset();
            Write(w);
            return w.ComputeHash();
        }
    }
}
