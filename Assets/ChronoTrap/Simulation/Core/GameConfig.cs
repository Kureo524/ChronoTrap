namespace ChronoTrap.Sim
{
    /// <summary>
    /// Constantes de gameplay. Toutes en entiers ou en Fix construits à partir de ratios entiers :
    /// aucune valeur flottante n'entre dans la simulation, même à l'initialisation.
    /// Les vitesses sont exprimées en tuiles par tick.
    /// </summary>
    public static class GameConfig
    {
        public const int TickRate = 60;
        public const int FloorCount = 3;

        // --- Joueur
        public static readonly Fix PlayerSpeed = Fix.Ratio(7, TickRate);
        public static readonly Fix PlayerHalfSize = Fix.Ratio(35, 100);
        public const int PlayerMaxHp = 6;
        public const int PlayerHitInvulnTicks = 45;
        public const int PlayerFireInterval = 9;
        public const int PlayerBulletDamage = 2;
        public static readonly Fix PlayerBulletSpeed = Fix.Ratio(18, TickRate);
        public static readonly Fix PlayerBulletRadius = Fix.Ratio(15, 100);
        public const int PlayerBulletTtl = 90;

        /// <summary>1/sqrt(2) en Q16 (arrondi) pour normaliser les déplacements en diagonale.</summary>
        public static readonly Fix InvSqrt2 = Fix.FromRaw(46341);

        // --- Rewind (capacité signature)
        /// <summary>Profondeur du retour dans le temps : 2 secondes.</summary>
        public const int RewindWindowTicks = 2 * TickRate;
        public const int RewindCooldownTicks = 10 * TickRate;
        public const int RewindInvulnTicks = 30;
        public static readonly Fix RewindBurstRadius = Fix.FromInt(3);
        public const int RewindBurstDamage = 6;

        // --- Ennemis
        public const int EnemySpawnDelayTicks = 45;
        public const int ContactDamage = 1;
        public static readonly Fix EnemyBulletSpeed = Fix.Ratio(7, TickRate);
        public static readonly Fix EnemyBulletRadius = Fix.Ratio(2, 10);
        public const int EnemyBulletTtl = 240;
    }
}
