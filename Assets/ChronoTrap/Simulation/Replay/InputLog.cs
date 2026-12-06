using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    /// <summary>
    /// Enregistrement d'une run : seed + une InputFrame compactée (4 octets) par tick.
    /// C'est tout ce qu'il faut pour reconstruire n'importe quel état de la partie, grâce au déterminisme.
    /// Une run de 5 minutes = 18 000 ticks = ~70 Ko.
    /// </summary>
    public sealed class InputLog
    {
        private const uint Magic = 0x43485254; // "CHRT"
        private const int Version = 1;

        public ulong Seed { get; }
        private readonly List<uint> _frames = new List<uint>();

        public InputLog(ulong seed) { Seed = seed; }

        public int Count => _frames.Count;
        public InputFrame this[int tick] => InputFrame.Unpack(_frames[tick]);

        public void Add(InputFrame frame) => _frames.Add(frame.Pack());

        /// <summary>Coupe le journal à `count` ticks (utile si l'on reprend la main pendant un replay).</summary>
        public void Truncate(int count)
        {
            if (count < _frames.Count) _frames.RemoveRange(count, _frames.Count - count);
        }

        public int SizeInBytes => _frames.Count * 4;

        public byte[] Serialize()
        {
            var w = new StateWriter(16 + _frames.Count * 4);
            w.WriteUInt(Magic);
            w.WriteInt(Version);
            w.WriteULong(Seed);
            w.WriteInt(_frames.Count);
            for (int i = 0; i < _frames.Count; i++) w.WriteUInt(_frames[i]);
            return w.ToArray();
        }

        public static InputLog Deserialize(byte[] data)
        {
            var r = new StateReader(data);
            if (r.ReadUInt() != Magic) throw new System.FormatException("Fichier de replay invalide");
            if (r.ReadInt() != Version) throw new System.FormatException("Version de replay non supportée");
            var log = new InputLog(r.ReadULong());
            int count = r.ReadInt();
            for (int i = 0; i < count; i++) log._frames.Add(r.ReadUInt());
            return log;
        }
    }
}
