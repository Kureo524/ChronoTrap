namespace ChronoTrap.Sim
{
    public static class PlayerSystem
    {
        public static void Update(GameState s, InputFrame input, SimEvents ev)
        {
            Player p = s.Player;
            p.Aim = input.Aim;
            if (p.InvulnTicks > 0) p.InvulnTicks--;
            if (p.FireCooldown > 0) p.FireCooldown--;
            if (p.RewindCooldown > 0) p.RewindCooldown--;

            // Le rewind remplace le déplacement et le tir de ce tick.
            if (input.Has(InputButtons.RewindPressed) && RewindSystem.TryRewind(s, ev))
                return;

            if (input.MoveX != 0 || input.MoveY != 0)
            {
                Fix speed = GameConfig.PlayerSpeed;
                if (input.MoveX != 0 && input.MoveY != 0) speed = speed * GameConfig.InvSqrt2;
                var delta = new FixVec2(speed * input.MoveX, speed * input.MoveY);
                p.Pos = TileCollision.MoveAndCollide(s, p.Pos, delta, GameConfig.PlayerHalfSize);
            }

            if (input.Has(InputButtons.Fire) && p.FireCooldown == 0)
            {
                FixVec2 dir = FixMath.Direction(p.Aim);
                s.Bullets.Add(new Bullet
                {
                    Id = s.AllocateId(),
                    Faction = Faction.Player,
                    Pos = p.Pos + dir * Fix.Half,
                    Vel = dir * GameConfig.PlayerBulletSpeed,
                    Radius = GameConfig.PlayerBulletRadius,
                    Damage = GameConfig.PlayerBulletDamage,
                    Ttl = GameConfig.PlayerBulletTtl,
                });
                p.FireCooldown = GameConfig.PlayerFireInterval;
                ev.Emit(SimEventType.PlayerShot, p.Pos, p.Aim);
            }
        }

        public static void Damage(GameState s, int amount, SimEvents ev)
        {
            Player p = s.Player;
            if (p.InvulnTicks > 0 || s.Phase != RunPhase.Playing) return;
            p.Hp -= amount;
            p.InvulnTicks = GameConfig.PlayerHitInvulnTicks;
            ev.Emit(SimEventType.PlayerHit, p.Pos, amount);
            if (p.Hp <= 0)
            {
                p.Hp = 0;
                s.Phase = RunPhase.Dead;
                ev.Emit(SimEventType.PlayerDied, p.Pos);
            }
        }
    }
}
