namespace ChronoTrap.Sim
{
    /// <summary>
    /// Capacité signature : le joueur revient à sa position d'il y a ~2 s et récupère les PV
    /// perdus depuis. Le monde, lui, NE remonte PAS le temps (ennemis et balles continuent).
    /// À l'arrivée, une onde de choc blesse les ennemis proches et détruit les balles ennemies.
    ///
    /// Cas limites gérés :
    ///  - Historique vide (début d'étage, juste après un rewind) : rewind refusé, cooldown non consommé.
    ///  - Position passée devenue solide (porte refermée depuis) : on prend la plus ancienne position
    ///    encore valide de l'historique.
    ///  - Joueur enfermé dans une salle en combat : la cible doit être DANS cette salle (on ne peut pas
    ///    s'échapper d'un combat en remontant le temps vers le couloir).
    ///  - Les PV ne peuvent que remonter : max(PV actuels, PV passés).
    ///  - L'historique est vidé après usage : pas de rewind en chaîne vers un passé « pré-rewind ».
    /// </summary>
    public static class RewindSystem
    {
        /// <summary>
        /// Cible du rewind si on l'activait maintenant. Fonction PURE (ne modifie rien) :
        /// la présentation l'utilise pour afficher l'ombre de destination.
        /// </summary>
        public static bool TryFindTarget(GameState s, out FixVec2 pos, out int hp)
        {
            Player p = s.Player;
            int lockedRoom = LockedRoom(s);
            for (int i = 0; i < p.History.Count; i++)
            {
                FixVec2 candidate = p.History.PosAt(i);
                if (TileCollision.BoxOverlapsSolid(s, candidate, GameConfig.PlayerHalfSize)) continue;
                if (lockedRoom >= 0 && !s.Level.Rooms[lockedRoom].ContainsBox(candidate, GameConfig.PlayerHalfSize)) continue;
                pos = candidate;
                hp = p.History.HpAt(i);
                return true;
            }
            pos = p.Pos;
            hp = p.Hp;
            return false;
        }

        public static bool TryRewind(GameState s, SimEvents ev)
        {
            Player p = s.Player;
            if (p.RewindCooldown > 0) return false;
            if (!TryFindTarget(s, out FixVec2 target, out int pastHp)) return false;

            FixVec2 from = p.Pos;
            p.Pos = target;
            if (pastHp > p.Hp) p.Hp = pastHp;
            if (p.InvulnTicks < GameConfig.RewindInvulnTicks) p.InvulnTicks = GameConfig.RewindInvulnTicks;
            p.RewindCooldown = GameConfig.RewindCooldownTicks;
            p.History.Clear();
            ev.Emit(SimEventType.Rewind, target, from);

            Fix r = GameConfig.RewindBurstRadius;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                Enemy e = s.Enemies[i];
                if (!e.Active || e.Dead) continue;
                if (FixVec2.DistanceSquared(e.Pos, target) < r * r)
                    EnemySystem.Damage(s, e, GameConfig.RewindBurstDamage, ev);
            }
            for (int i = 0; i < s.Bullets.Count; i++)
            {
                Bullet b = s.Bullets[i];
                if (b.Faction == Faction.Enemy && FixVec2.DistanceSquared(b.Pos, target) < r * r)
                    b.Ttl = 0;
            }
            return true;
        }

        private static int LockedRoom(GameState s)
        {
            for (int i = 0; i < s.Rooms.Length; i++)
                if (s.Rooms[i].Status == RoomStatus.Combat) return i;
            return -1;
        }
    }
}
