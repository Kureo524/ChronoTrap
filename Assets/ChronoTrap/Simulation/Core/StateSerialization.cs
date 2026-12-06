using System;

namespace ChronoTrap.Sim
{
    /// <summary>
    /// Écrivain binaire little-endian explicite (indépendant de l'endianness de la machine).
    /// La même sérialisation sert à trois choses :
    ///  - les snapshots (historique / keyframes du replay),
    ///  - le hash d'état (preuve de déterminisme),
    ///  - la mesure de la taille mémoire d'un état.
    /// </summary>
    public sealed class StateWriter
    {
        private byte[] _buffer;
        public int Length { get; private set; }

        public StateWriter(int capacity = 4096) { _buffer = new byte[capacity]; }

        public void Reset() { Length = 0; }

        private void Ensure(int extra)
        {
            if (Length + extra <= _buffer.Length) return;
            int size = _buffer.Length * 2;
            while (size < Length + extra) size *= 2;
            Array.Resize(ref _buffer, size);
        }

        public void WriteByte(byte v) { Ensure(1); _buffer[Length++] = v; }
        public void WriteBool(bool v) => WriteByte(v ? (byte)1 : (byte)0);

        public void WriteInt(int v) => WriteUInt(unchecked((uint)v));

        public void WriteUInt(uint v)
        {
            Ensure(4);
            _buffer[Length++] = (byte)v;
            _buffer[Length++] = (byte)(v >> 8);
            _buffer[Length++] = (byte)(v >> 16);
            _buffer[Length++] = (byte)(v >> 24);
        }

        public void WriteLong(long v) => WriteULong(unchecked((ulong)v));

        public void WriteULong(ulong v)
        {
            WriteUInt((uint)v);
            WriteUInt((uint)(v >> 32));
        }

        public void WriteFix(Fix v) => WriteLong(v.Raw);
        public void WriteVec(FixVec2 v) { WriteFix(v.X); WriteFix(v.Y); }

        public byte[] ToArray()
        {
            var result = new byte[Length];
            Buffer.BlockCopy(_buffer, 0, result, 0, Length);
            return result;
        }

        public ulong ComputeHash() => Fnv1a64.Hash(_buffer, 0, Length);
    }

    public sealed class StateReader
    {
        private readonly byte[] _data;
        private int _pos;

        public StateReader(byte[] data) { _data = data; }

        public bool AtEnd => _pos >= _data.Length;

        public byte ReadByte() => _data[_pos++];
        public bool ReadBool() => ReadByte() != 0;
        public int ReadInt() => unchecked((int)ReadUInt());

        public uint ReadUInt()
        {
            uint v = (uint)(_data[_pos] | (_data[_pos + 1] << 8) | (_data[_pos + 2] << 16) | (_data[_pos + 3] << 24));
            _pos += 4;
            return v;
        }

        public long ReadLong() => unchecked((long)ReadULong());

        public ulong ReadULong()
        {
            ulong lo = ReadUInt();
            ulong hi = ReadUInt();
            return lo | (hi << 32);
        }

        public Fix ReadFix() => Fix.FromRaw(ReadLong());
        public FixVec2 ReadVec() { Fix x = ReadFix(); Fix y = ReadFix(); return new FixVec2(x, y); }
    }

    /// <summary>FNV-1a 64 bits : hash rapide, stable et documenté, suffisant pour détecter une divergence.</summary>
    public static class Fnv1a64
    {
        public const ulong OffsetBasis = 14695981039346656037UL;
        public const ulong Prime = 1099511628211UL;

        public static ulong Hash(byte[] data, int offset, int count)
        {
            ulong h = OffsetBasis;
            for (int i = offset; i < offset + count; i++)
            {
                h ^= data[i];
                h = unchecked(h * Prime);
            }
            return h;
        }

        public static ulong Combine(ulong a, ulong b)
        {
            ulong h = OffsetBasis;
            for (int i = 0; i < 8; i++) { h ^= (byte)(a >> (i * 8)); h = unchecked(h * Prime); }
            for (int i = 0; i < 8; i++) { h ^= (byte)(b >> (i * 8)); h = unchecked(h * Prime); }
            return h;
        }
    }
}
