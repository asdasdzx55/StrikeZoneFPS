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
        public NetworkPlayerAvatar ownerAvatar;

        public bool IsValidEnemyTarget(TeamSide attackerTeam)
        {
            if (ownerPlayer != null) return false;
            if (ownerBot != null)
                return !ownerBot.IsDead && !SoldierBot.AreAllied(ownerBot.Team, attackerTeam);
            if (ownerAvatar != null)
                return !ownerAvatar.IsOwner && !ownerAvatar.NetIsDead.Value && !SoldierBot.AreAllied((TeamSide)ownerAvatar.NetTeam.Value, attackerTeam);
            return false;
        }

        public bool ApplyHit(int baseDamage, float headshotMult, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, Vector3 hitDirection, bool attackerIsPlayer, string weaponNameOverride = null, Vector3 attackerWorldPos = default)
        {
            int finalDmg = Mathf.RoundToInt(baseDamage * (isHeadshot ? headshotMult : multiplier));

            if (ownerAvatar != null)
            {
                if (ownerAvatar.IsOwner || ownerAvatar.NetIsDead.Value) return false;
                if (SoldierBot.AreAllied((TeamSide)ownerAvatar.NetTeam.Value, attackerTeam)) return false;

                if (ownerAvatar.NetSpawnProtected.Value)
                {
                    if (attackerIsPlayer)
                    {
                        VfxPool.Instance?.SpawnShieldDeflect(hitPoint, hitNormal);
                        GameLoop.Instance?.NotifyPickup("ENEMY SPAWN SHIELD ACTIVE", Palette.ArmorBlue);
                    }
                    return false;
                }

                if (attackerIsPlayer && NetworkPlayerAvatar.LocalAvatar != null)
                {
                    string wName = !string.IsNullOrEmpty(weaponNameOverride)
                        ? weaponNameOverride
                        : (GameLoop.Instance?.Player?.Arsenal?.ActiveWeapon?.displayName ?? "HK416");
                    NetworkPlayerAvatar.LocalAvatar.RequestHitPlayerServerRpc(
                        ownerAvatar.OwnerClientId, finalDmg, isHeadshot, hitPoint, hitNormal, attackerWorldPos, new Unity.Collections.FixedString32Bytes(wName));
                    return true;
                }
                if (NetworkSessionService.IsHostOrServer)
                {
                    ownerAvatar.ApplyExternalDamageOnServer(finalDmg, attackerName, attackerTeam, hitPoint, hitNormal, attackerWorldPos, weaponNameOverride ?? "RIFLE");
                    return true;
                }
                return false;
            }

            if (ownerBot != null)
            {
                if (attackerIsPlayer && NetworkSessionService.IsPureClient && NetworkPlayerAvatar.LocalAvatar != null && ownerBot.NetworkIndex >= 0)
                {
                    string wName = !string.IsNullOrEmpty(weaponNameOverride)
                        ? weaponNameOverride
                        : (GameLoop.Instance?.Player?.Arsenal?.ActiveWeapon?.displayName ?? "HK416");
                    NetworkPlayerAvatar.LocalAvatar.RequestHitBotServerRpc(
                        ownerBot.NetworkIndex, finalDmg, isHeadshot, hitPoint, hitNormal, hitDirection, new Unity.Collections.FixedString32Bytes(wName));
                    return !ownerBot.IsDead;
                }
                return ownerBot.TakeDamage(finalDmg, isHeadshot, attackerName, attackerTeam, hitPoint, hitNormal, hitDirection, attackerIsPlayer, weaponNameOverride);
            }

            if (ownerPlayer != null)
                return ownerPlayer.TakeDamage(finalDmg, isHeadshot, attackerName, attackerTeam, hitPoint, attackerWorldPos);
            return false;
        }
    }
}
