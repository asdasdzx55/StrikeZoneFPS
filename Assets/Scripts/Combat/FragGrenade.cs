using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Throwable HE Frag Grenade with parabolic physics bounce, blinking fuse LED,
    /// fiery blast VFX/SFX, camera shockwave, and radial damage falloff against enemies.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class FragGrenade : MonoBehaviour
    {
        private TeamSide _ownerTeam;
        private string _ownerName;
        private bool _ownerIsPlayer;
        private float _fuseTimer = 1.75f;
        private float _blastRadius = 6.8f;
        private float _maxDamage = 148f;
        private Light _blinkLight;
        private bool _exploded;
        private bool _visualOnly;

        public static FragGrenade SpawnVisualOnly(Vector3 origin, Vector3 velocity, TeamSide ownerTeam)
        {
            FragGrenade fg = SpawnAndThrow(origin, velocity, ownerTeam, "", false);
            fg._visualOnly = true;
            return fg;
        }

        public static FragGrenade SpawnAndThrow(Vector3 origin, Vector3 velocity, TeamSide ownerTeam, string ownerName, bool ownerIsPlayer)
        {
            GameObject go = new GameObject("HE_FragGrenade");
            go.transform.position = origin;

            SphereCollider col = go.AddComponent<SphereCollider>();
            col.radius = 0.14f;
            PhysicsMaterial mat = new PhysicsMaterial("GrenadeBounce")
            {
                bounciness = 0.52f,
                dynamicFriction = 0.45f,
                staticFriction = 0.5f,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
            col.sharedMaterial = mat;

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.45f;
            rb.linearDamping = 0.14f;
            rb.angularDamping = 0.65f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = velocity;
            rb.angularVelocity = new Vector3(9f, 4f, -7f);

            FragGrenade fg = go.AddComponent<FragGrenade>();
            fg._ownerTeam = ownerTeam;
            fg._ownerName = ownerName;
            fg._ownerIsPlayer = ownerIsPlayer;
            fg.BuildVisual();
            return fg;
        }

        private void BuildVisual()
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(0.14f, 0.12f, 0.14f);
            Material bodyMat = new Material(urp);
            bodyMat.color = Palette.WeaponOlive;
            if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", Palette.WeaponOlive);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(neck.GetComponent<Collider>());
            neck.transform.SetParent(transform, false);
            neck.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            neck.transform.localScale = new Vector3(0.06f, 0.04f, 0.06f);
            Material metalMat = new Material(urp);
            metalMat.color = Palette.WeaponDarkSteel;
            if (metalMat.HasProperty("_BaseColor")) metalMat.SetColor("_BaseColor", Palette.WeaponDarkSteel);
            neck.GetComponent<Renderer>().sharedMaterial = metalMat;

            GameObject ledObj = new GameObject("FuseLed");
            ledObj.transform.SetParent(transform, false);
            ledObj.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            _blinkLight = ledObj.AddComponent<Light>();
            _blinkLight.type = LightType.Point;
            _blinkLight.color = Palette.DangerRed;
            _blinkLight.range = 2.6f;
            _blinkLight.intensity = 2.0f;
        }

        private void Update()
        {
            if (_exploded) return;
            _fuseTimer -= Time.deltaTime;
            if (_blinkLight != null)
            {
                float pulse = Mathf.Sin((1.75f - _fuseTimer) * 24f);
                _blinkLight.intensity = pulse > 0f ? 2.5f : 0.2f;
            }
            if (_fuseTimer <= 0f)
                Explode();
        }

        private void Explode()
        {
            if (_exploded) return;
            _exploded = true;

            Vector3 pos = transform.position;
            AudioManager.Instance?.PlayExplosion(pos);
            VfxPool.Instance?.SpawnExplosion(pos);

            if (_visualOnly)
            {
                PlayerFPSController vp = GameLoop.Instance?.Player;
                if (vp != null && !vp.IsDead)
                {
                    float d = Vector3.Distance(vp.transform.position, pos);
                    if (d < 14f) vp.ApplyExplosionShake(1f - (d / 14f));
                }
                Destroy(gameObject);
                return;
            }

            // Damage all opposing combatants (bots & online enemy avatars) within blast radius
            IReadOnlyList<SoldierBot> bots = SoldierBot.ActiveBots;
            var hitBots = new List<SoldierBot>();
            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot b = bots[i];
                if (b != null && !b.IsDead && b.Team != _ownerTeam)
                    hitBots.Add(b);
            }

            bool anyHit = false;
            for (int i = 0; i < hitBots.Count; i++)
            {
                SoldierBot b = hitBots[i];
                Vector3 toBot = (b.transform.position + Vector3.up * 0.9f) - pos;
                float dist = toBot.magnitude;
                if (dist > _blastRadius) continue;

                float falloff = Mathf.Clamp01(1f - (dist / _blastRadius));
                int dmg = Mathf.Max(28, Mathf.RoundToInt(_maxDamage * Mathf.Pow(falloff, 0.65f)));
                Vector3 dir = toBot.sqrMagnitude > 0.001f ? toBot.normalized : Vector3.up;
                b.TakeDamage(dmg, false, _ownerName, _ownerTeam, b.transform.position + Vector3.up * 1.1f, -dir, dir * 2.4f, _ownerIsPlayer, "HE GRENADE");
                anyHit = true;
            }

            if (NetworkSessionService.IsHostOrServer)
            {
                var avatars = NetworkPlayerAvatar.ActiveAvatars;
                for (int i = 0; i < avatars.Count; i++)
                {
                    NetworkPlayerAvatar av = avatars[i];
                    if (av == null || av.NetIsDead.Value || SoldierBot.AreAllied((TeamSide)av.NetTeam.Value, _ownerTeam)) continue;
                    Vector3 toAv = (av.transform.position + Vector3.up * 0.9f) - pos;
                    float dist = toAv.magnitude;
                    if (dist > _blastRadius) continue;
                    float falloff = Mathf.Clamp01(1f - (dist / _blastRadius));
                    int dmg = Mathf.Max(28, Mathf.RoundToInt(_maxDamage * Mathf.Pow(falloff, 0.65f)));
                    Vector3 dir = toAv.sqrMagnitude > 0.001f ? toAv.normalized : Vector3.up;
                    av.ApplyExternalDamageOnServer(dmg, _ownerName, _ownerTeam, av.transform.position + Vector3.up, -dir, pos, "HE GRENADE");
                    anyHit = true;
                }
            }

            // Apply physical shockwave impulse to fallen ragdolls within blast radius
            RagdollHelper[] ragdolls = FindObjectsByType<RagdollHelper>(FindObjectsSortMode.None);
            for (int i = 0; i < ragdolls.Length; i++)
                if (ragdolls[i] != null)
                    ragdolls[i].ApplyExplosionImpulse(pos, 180f, _blastRadius * 1.45f);

            // Friendly shockwave shake + minor self-damage if player stood right on top of it
            PlayerFPSController player = GameLoop.Instance?.Player;
            if (player != null && !player.IsDead)
            {
                float dPlayer = Vector3.Distance(player.transform.position, pos);
                if (dPlayer < 14f)
                    player.ApplyExplosionShake(1f - (dPlayer / 14f));
                if (dPlayer < _blastRadius * 0.65f && _ownerIsPlayer)
                {
                    int selfDmg = Mathf.RoundToInt(42f * (1f - dPlayer / (_blastRadius * 0.65f)));
                    if (selfDmg > 2)
                        player.TakeDamage(selfDmg, false, _ownerName, TeamSide.Hostile == _ownerTeam ? TeamSide.Swat : TeamSide.Hostile, pos);
                }
            }

            if (anyHit && _ownerIsPlayer)
                AudioManager.Instance?.PlayHitmarker(false);

            Destroy(gameObject);
        }
    }
}
