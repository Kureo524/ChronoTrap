using System;

namespace ChronoTrap.Sim
{
    [Flags]
    public enum InputButtons : byte
    {
        None = 0,
        /// <summary>Maintenu : tir automatique tant que le bouton est enfoncé.</summary>
        Fire = 1 << 0,
        /// <summary>Front montant : la présentation verrouille l'appui jusqu'au tick suivant.</summary>
        RewindPressed = 1 << 1,
    }

    /// <summary>
    /// Entrées d'UN tick. C'est la seule source d'influence extérieure sur la simulation.
    /// Tout est discret : direction sur 3x3, visée quantifiée sur 256 angles, boutons en bits.
    /// Une frame tient dans 32 bits, ce qui rend le journal d'entrées très compact (4 o/tick).
    /// </summary>
    public readonly struct InputFrame : IEquatable<InputFrame>
    {
        public readonly sbyte MoveX;   // -1, 0, 1
        public readonly sbyte MoveY;   // -1, 0, 1
        public readonly byte Aim;      // 0..255 (1/256e de tour, 0 = +X, 64 = +Y)
        public readonly InputButtons Buttons;

        public InputFrame(int moveX, int moveY, int aim, InputButtons buttons)
        {
            MoveX = (sbyte)(moveX < 0 ? -1 : (moveX > 0 ? 1 : 0));
            MoveY = (sbyte)(moveY < 0 ? -1 : (moveY > 0 ? 1 : 0));
            Aim = (byte)(aim & 255);
            Buttons = buttons;
        }

        public static readonly InputFrame Empty = new InputFrame(0, 0, 0, InputButtons.None);

        public bool Has(InputButtons b) => (Buttons & b) != 0;

        public uint Pack()
        {
            return (uint)(MoveX + 1)
                 | ((uint)(MoveY + 1) << 2)
                 | ((uint)Aim << 8)
                 | ((uint)Buttons << 16);
        }

        public static InputFrame Unpack(uint packed)
        {
            return new InputFrame(
                (int)(packed & 3) - 1,
                (int)((packed >> 2) & 3) - 1,
                (int)((packed >> 8) & 255),
                (InputButtons)((packed >> 16) & 255));
        }

        public bool Equals(InputFrame other) => Pack() == other.Pack();
        public override bool Equals(object obj) => obj is InputFrame f && Equals(f);
        public override int GetHashCode() => (int)Pack();
    }
}
