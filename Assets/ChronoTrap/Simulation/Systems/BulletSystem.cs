namespace ChronoTrap.Sim
{
    public static class BulletSystem
    {
        public static void Update(GameState s, SimEvents ev)
        {
            Player p = s.Player;
            for (int i = 0; i < s.Bullets.Count; i++)
            {
                Bullet b = s.Bullets[i];
                if (b.Dead) continue;

                b.Pos = b.Pos + b.Vel;
                b.Ttl--;

                if (TileCollision.IsSolidAt(s, b.Pos))
                {
                    b.Ttl = 0;
                    ev.Emit(SimEventType.BulletImpact, b.Pos, (int)b.Faction);
                    continue;
                }

                if (b.Faction == Faction.Player)
                {
                    for (int j = 0; j < s.Enemies.Count; j++)
                    {
                        Enemy e = s.Enemies[j];
                        if (e.Dead || !e.Active) continue;
                        if (!TileCollision.CirclesOverlap(b.Pos, b.Radius, e.Pos, EnemySystem.HalfSize(e.Type))) continue;
                        EnemySystem.Damage(s, e, b.Damage, ev);
                        b.Ttl = 0;
                        break;
                    }
                }
                else if (TileCollision.CirclesOverlap(b.Pos, b.Radius, p.Pos, GameConfig.PlayerHalfSize))
                {
                    // Pendant l'invulnérabilité la balle est absorbée sans dégâts.
                    PlayerSystem.Damage(s, b.Damage, ev);
                    b.Ttl = 0;
                }
            }
        }
    }
}
