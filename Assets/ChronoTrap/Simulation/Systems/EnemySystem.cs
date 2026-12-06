namespace ChronoTrap.Sim
{
    public static class EnemySystem
    {
        public static Fix HalfSize(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Tank: return Fix.Ratio(6, 10);
                case EnemyType.Shooter: return Fix.Ratio(4, 10);
                default: return Fix.Ratio(35, 100);
            }
        }

        private static Fix Speed(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Tank: return Fix.Ratio(3, 2 * GameConfig.TickRate);
                case EnemyType.Shooter: return Fix.Ratio(5, 2 * GameConfig.TickRate);
                default: return Fix.Ratio(4, GameConfig.TickRate);
            }
        }

        private static int BaseHp(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Tank: return 24;
                case EnemyType.Shooter: return 6;
                default: return 6;
            }
        }

        public static Enemy Spawn(GameState s, EnemyType type, FixVec2 pos, int room)
        {
            var e = new Enemy
            {
                Id = s.AllocateId(),
                Type = type,
                Pos = pos,
                Hp = BaseHp(type) + s.Floor * 2,
                Room = room,
                SpawnDelay = GameConfig.EnemySpawnDelayTicks,
                FireTimer = type == EnemyType.Tank ? 120 : 60 + s.Rng.Range(0, 60),
                AiTimer = 0,
                MoveDir = FixVec2.Zero,
            };
            s.Enemies.Add(e);
            return e;
        }

        public static void Update(GameState s, SimEvents ev)
        {
            FixVec2 playerPos = s.Player.Pos;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                Enemy e = s.Enemies[i];
                if (e.Dead) continue;
                if (e.SpawnDelay > 0) { e.SpawnDelay--; continue; }

                FixVec2 toPlayer = (playerPos - e.Pos).Normalized();
                FixVec2 dir;
                switch (e.Type)
                {
                    case EnemyType.Chaser:
                        dir = toPlayer;
                        break;

                    case EnemyType.Shooter:
                        if (--e.AiTimer <= 0)
                        {
                            e.AiTimer = 40 + s.Rng.Range(0, 50);
                            e.MoveDir = s.Rng.Chance(30) ? FixVec2.Zero : FixMath.Direction(s.Rng.Range(0, 256));
                        }
                        dir = e.MoveDir;
                        if (--e.FireTimer <= 0)
                        {
                            e.FireTimer = 80 + s.Rng.Range(0, 40);
                            FireBullet(s, e.Pos, toPlayer);
                            ev.Emit(SimEventType.EnemyShot, e.Pos);
                        }
                        break;

                    default: // Tank
                        dir = toPlayer;
                        if (--e.FireTimer <= 0)
                        {
                            e.FireTimer = 140 + s.Rng.Range(0, 30);
                            int offset = s.Rng.Range(0, 32);
                            for (int k = 0; k < 8; k++)
                                FireBullet(s, e.Pos, FixMath.Direction(offset + k * 32));
                            ev.Emit(SimEventType.EnemyShot, e.Pos);
                        }
                        break;
                }

                e.Pos = TileCollision.MoveAndCollide(s, e.Pos, dir * Speed(e.Type), HalfSize(e.Type));
            }

            Separate(s);
        }

        /// <summary>
        /// Évite que les ennemis se superposent. Double boucle i &lt; j sur une List :
        /// ordre de traitement fixe, donc résultat identique à chaque exécution.
        /// </summary>
        private static void Separate(GameState s)
        {
            var list = s.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                Enemy a = list[i];
                if (a.Dead || !a.Active) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    Enemy b = list[j];
                    if (b.Dead || !b.Active) continue;
                    Fix minDist = HalfSize(a.Type) + HalfSize(b.Type);
                    FixVec2 d = b.Pos - a.Pos;
                    Fix distSq = d.LengthSquared();
                    if (distSq >= minDist * minDist) continue;

                    Fix dist = FixMath.Sqrt(distSq);
                    // Superposition parfaite : direction arbitraire mais déterministe (dérivée des Id).
                    FixVec2 n = dist.Raw == 0 ? FixMath.Direction((a.Id * 37 + b.Id * 11) & 255) : d / dist;
                    FixVec2 push = n * ((minDist - dist) / 2);
                    a.Pos = TileCollision.MoveAndCollide(s, a.Pos, -push, HalfSize(a.Type));
                    b.Pos = TileCollision.MoveAndCollide(s, b.Pos, push, HalfSize(b.Type));
                }
            }
        }

        private static void FireBullet(GameState s, FixVec2 from, FixVec2 dir)
        {
            s.Bullets.Add(new Bullet
            {
                Id = s.AllocateId(),
                Faction = Faction.Enemy,
                Pos = from,
                Vel = dir * GameConfig.EnemyBulletSpeed,
                Radius = GameConfig.EnemyBulletRadius,
                Damage = 1,
                Ttl = GameConfig.EnemyBulletTtl,
            });
        }

        public static void Damage(GameState s, Enemy e, int amount, SimEvents ev)
        {
            if (e.Dead || !e.Active) return;
            e.Hp -= amount;
            if (e.Hp <= 0)
            {
                s.Kills++;
                ev.Emit(SimEventType.EnemyKilled, e.Pos, (int)e.Type);
            }
            else
            {
                ev.Emit(SimEventType.EnemyHit, e.Pos, e.Id);
            }
        }

        public static void ApplyContactDamage(GameState s, SimEvents ev)
        {
            Player p = s.Player;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                Enemy e = s.Enemies[i];
                if (e.Dead || !e.Active || e.Type == EnemyType.Shooter) continue;
                if (TileCollision.BoxesOverlap(p.Pos, GameConfig.PlayerHalfSize, e.Pos, HalfSize(e.Type)))
                    PlayerSystem.Damage(s, GameConfig.ContactDamage, ev);
            }
        }
    }
}
