namespace ChronoTrap.Sim
{
    public enum Faction : byte { Player, Enemy }

    public enum EnemyType : byte
    {
        /// <summary>Fonce sur le joueur, dégâts au contact.</summary>
        Chaser,
        /// <summary>Erre et tire des balles visées.</summary>
        Shooter,
        /// <summary>Lent et résistant, tire en anneau.</summary>
        Tank,
    }

    public sealed class Enemy
    {
        public int Id;
        public EnemyType Type;
        public FixVec2 Pos;
        public int Hp;
        public int Room;
        /// <summary>Apparition annoncée : inactif et invulnérable tant que > 0.</summary>
        public int SpawnDelay;
        public int FireTimer;
        public int AiTimer;
        public FixVec2 MoveDir;

        public bool Active => SpawnDelay == 0;
        public bool Dead => Hp <= 0;

        public void Write(StateWriter w)
        {
            w.WriteInt(Id);
            w.WriteByte((byte)Type);
            w.WriteVec(Pos);
            w.WriteInt(Hp);
            w.WriteInt(Room);
            w.WriteInt(SpawnDelay);
            w.WriteInt(FireTimer);
            w.WriteInt(AiTimer);
            w.WriteVec(MoveDir);
        }

        public static Enemy Read(StateReader r)
        {
            return new Enemy
            {
                Id = r.ReadInt(),
                Type = (EnemyType)r.ReadByte(),
                Pos = r.ReadVec(),
                Hp = r.ReadInt(),
                Room = r.ReadInt(),
                SpawnDelay = r.ReadInt(),
                FireTimer = r.ReadInt(),
                AiTimer = r.ReadInt(),
                MoveDir = r.ReadVec(),
            };
        }
    }

    public sealed class Bullet
    {
        public int Id;
        public Faction Faction;
        public FixVec2 Pos;
        public FixVec2 Vel;
        public Fix Radius;
        public int Damage;
        public int Ttl;

        public bool Dead => Ttl <= 0;

        public void Write(StateWriter w)
        {
            w.WriteInt(Id);
            w.WriteByte((byte)Faction);
            w.WriteVec(Pos);
            w.WriteVec(Vel);
            w.WriteFix(Radius);
            w.WriteInt(Damage);
            w.WriteInt(Ttl);
        }

        public static Bullet Read(StateReader r)
        {
            return new Bullet
            {
                Id = r.ReadInt(),
                Faction = (Faction)r.ReadByte(),
                Pos = r.ReadVec(),
                Vel = r.ReadVec(),
                Radius = r.ReadFix(),
                Damage = r.ReadInt(),
                Ttl = r.ReadInt(),
            };
        }
    }

    public enum RoomStatus : byte { Idle, Combat, Cleared }

    /// <summary>État mutable d'une salle (la géométrie, elle, est dans Level).</summary>
    public sealed class RoomState
    {
        public RoomStatus Status;
        public int WavesLeft;

        public void Write(StateWriter w)
        {
            w.WriteByte((byte)Status);
            w.WriteInt(WavesLeft);
        }

        public static RoomState Read(StateReader r)
        {
            return new RoomState { Status = (RoomStatus)r.ReadByte(), WavesLeft = r.ReadInt() };
        }
    }
}
