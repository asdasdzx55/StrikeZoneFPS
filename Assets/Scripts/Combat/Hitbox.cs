using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Routes hitscan damage from Head (bonus multiplier) or Body colliders to the owning combatant.
    /// </summary>
    public class Hitbox : MonoBehaviour
    {
        public bool isHeadshot;
        public float multiplier = 1f;
        public SoldierBot ownerBot;
        public PlayerFPSController ownerPlayer;

        public bool ApplyHit(int baseDamage, float headshotMult, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, Vector3 hitDirection, bool attackerIsPlayer)
        {
            int finalDmg = Mathf.RoundToInt(baseDamage * (isHeadshot ? headshotMult : multiplier));
            if (ownerBot != null)
                return ownerBot.TakeDamage(finalDmg, isHeadshot, attackerName, attackerTeam, hitPoint, hitNormal, hitDirection, attackerIsPlayer);
            if (ownerPlayer != null)
                return ownerPlayer.TakeDamage(finalDmg, isHeadshot, attackerName, attackerTeam, hitPoint);
            return false;
        }
    }
}
