using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    public enum GrenadeType
    {
        Frag = 0,
        HeavyHE = 1,
        Incendiary = 2
    }

    public struct GrenadeSpec
    {
        public GrenadeType type;
        public string id;
        public string displayName;
        public string shortLabel;
        public int cost;
        public string arabicDesc;
    }

    /// <summary>
    /// Throwable Grenade supporting 3 purchasable types:
    /// Frag (Standard HE), HeavyHE (Super Explosive C4-Frag), and Incendiary (Napalm Fire Pool).
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class FragGrenade : MonoBehaviour
    {
        public static readonly GrenadeSpec[] Catalog =
        {
            new GrenadeSpec
            {
                type = GrenadeType.Frag, id = "grenade_frag",
                displayName = "FRAG GRENADE", shortLabel = "FRAG", cost = 0,
                arabicDesc = "قنبلة شظايا قياسية مجانية — انفجار متوسط ضد المجموعات"
            },
            new GrenadeSpec
            {
                type = GrenadeType.HeavyHE, id = "grenade_heavy",
                displayName = "HEAVY C4-FRAG", shortLabel = "HEAVY HE", cost = 1100,
                arabicDesc = "قنبلة شديدة الانفجار — مدى ضخم 11م وموجة صدمة تدمر الزعماء"
            },
            new GrenadeSpec
            {
                type = GrenadeType.Incendiary, id = "grenade_fire",
                displayName = "NAPALM FIRE BOMB", shortLabel = "FIRE", cost = 1350,
                arabicDesc = "قنبلة نار حارقة — تشعل الأرض 6.5 ثانية وتحرق الزومبي والأعداء داخلها"
            }
        };

        public static GrenadeSpec GetSpec(GrenadeType type)
        {
            int idx = Mathf.Clamp((int)type, 0, Catalog.Length - 1);
            return Catalog[idx];
        }

        private TeamSide _ownerTeam;
        private string _ownerName;
        private bool _ownerIsPlayer;
        private GrenadeType _type = GrenadeType.Frag;
        private float _fuseTimer = 1.75f;
        private float _blastRadius = 6.8f;
        private float _maxDamage = 148f;
        private Light _blinkLight;
        private bool _exploded;
        private bool _visualOnly;

        public static FragGrenade SpawnVisualOnly(Vector3 origin, Vector3 velocity, TeamSide ownerTeam, GrenadeType type = GrenadeType.Frag)
        {
            FragGrenade fg = SpawnAndThrow(origin, velocity, ownerTeam, "", false, type);
            fg._visualOnly = true;
            return fg;
        }

        public static FragGrenade SpawnAndThrow(Vector3 origin, Vector3 velocity, TeamSide ownerTeam, string ownerName, bool ownerIsPlayer, GrenadeType type = GrenadeType.Frag)
        {
            GameObject go = new GameObject($"Grenade_{type}");
            go.transform.position = origin;

            SphereCollider col = go.AddComponent<SphereCollider>();
            col.radius = type == GrenadeType.HeavyHE ? 0.17f : 0.14f;
            PhysicsMaterial mat = new PhysicsMaterial("GrenadeBounce")
            {
                bounciness = type == GrenadeType.Incendiary ? 0.22f : 0.50f,
                dynamicFriction = type == GrenadeType.Incendiary ? 0.72f : 0.45f,
                staticFriction = 0.55f,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };
            col.sharedMaterial = mat;

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = type == GrenadeType.HeavyHE ? 0.65f : 0.45f;
            rb.linearDamping = 0.14f;
            rb.angularDamping = 0.65f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = velocity;
            rb.angularVelocity = new Vector3(9f, 4f, -7f);

            FragGrenade fg = go.AddComponent<FragGrenade>();
            fg._ownerTeam = ownerTeam;
            fg._ownerName = ownerName;
            fg._ownerIsPlayer = ownerIsPlayer;
            fg._type = type;

            if (type == GrenadeType.HeavyHE)
            {
                fg._fuseTimer = 1.90f;
                fg._blastRadius = 11.2f;
                fg._maxDamage = 240f;
            }
            else if (type == GrenadeType.Incendiary)
            {
                fg._fuseTimer = 1.25f;
                fg._blastRadius = 6.2f;
                fg._maxDamage = 45f;
            }
            else
            {
                fg._fuseTimer = 1.70f;
                fg._blastRadius = 6.8f;
                fg._maxDamage = 148f;
            }

            fg.BuildVisual();
            return fg;
        }

        private void BuildVisual()
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localScale = _type == GrenadeType.HeavyHE ? new Vector3(0.20f, 0.15f, 0.20f) : new Vector3(0.14f, 0.12f, 0.14f);
            Material bodyMat = new Material(urp);
            Color bodyCol = _type switch
            {
                GrenadeType.HeavyHE => new Color(0.75f, 0.18f, 0.14f),
                GrenadeType.Incendiary => new Color(0.95f, 0.45f, 0.08f),
                _ => Palette.WeaponOlive
            };
            bodyMat.color = bodyCol;
            if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", bodyCol);
            if (_type == GrenadeType.Incendiary)
            {
                bodyMat.EnableKeyword("_EMISSION");
                if (bodyMat.HasProperty("_EmissionColor")) bodyMat.SetColor("_EmissionColor", new Color(1.0f, 0.35f, 0.05f) * 0.9f);
            }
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
            _blinkLight.color = _type == GrenadeType.Incendiary ? new Color(1f, 0.55f, 0.12f) : Palette.DangerRed;
            _blinkLight.range = _type == GrenadeType.HeavyHE ? 3.8f : 2.6f;
            _blinkLight.intensity = 2.2f;
        }

        private void OnCollisionEnter(Collision col)
        {
            if (_type == GrenadeType.Incendiary && !_exploded && _fuseTimer < 1.0f)
                Explode();
        }

        private void Update()
        {
            if (_exploded) return;
            _fuseTimer -= Time.deltaTime;
            if (_blinkLight != null)
            {
                float pulse = Mathf.Sin((1.9f - _fuseTimer) * 26f);
                _blinkLight.intensity = pulse > 0f ? 2.8f : 0.25f;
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

            if (_type == GrenadeType.HeavyHE)
            {
                VfxPool.Instance?.SpawnBombDetonationBlast(pos);
            }
            else if (_type == GrenadeType.Incendiary)
            {
                VfxPool.Instance?.SpawnExplosion(pos);
                // Snap fire pool onto actual ground below grenade!
                Vector3 groundPos = pos;
                if (Physics.Raycast(pos + Vector3.up * 1.2f, Vector3.down, out RaycastHit gh, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    groundPos = gh.point;
                FireZoneHazard.Spawn(groundPos, _blastRadius, 6.5f, _ownerTeam, _ownerName, _ownerIsPlayer, _visualOnly);
            }
            else
            {
                VfxPool.Instance?.SpawnExplosion(pos);
            }

            if (_visualOnly)
            {
                PlayerFPSController vp = GameLoop.Instance?.Player;
                if (vp != null && !vp.IsDead)
                {
                    float d = Vector3.Distance(vp.transform.position, pos);
                    float maxR = _type == GrenadeType.HeavyHE ? 20f : 14f;
                    if (d < maxR) vp.ApplyExplosionShake(1f - (d / maxR));
                }
                Destroy(gameObject);
                return;
            }

            string weapLabel = GetSpec(_type).displayName;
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
                int dmg = Mathf.Max(_type == GrenadeType.Incendiary ? 18 : 34, Mathf.RoundToInt(_maxDamage * Mathf.Pow(falloff, 0.62f)));
                Vector3 dir = toBot.sqrMagnitude > 0.001f ? toBot.normalized : Vector3.up;
                b.TakeDamage(dmg, false, _ownerName, _ownerTeam, b.transform.position + Vector3.up * 1.1f, -dir, dir * (_type == GrenadeType.HeavyHE ? 4.2f : 2.4f), _ownerIsPlayer, weapLabel);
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
                    int dmg = Mathf.Max(24, Mathf.RoundToInt(_maxDamage * Mathf.Pow(falloff, 0.62f)));
                    Vector3 dir = toAv.sqrMagnitude > 0.001f ? toAv.normalized : Vector3.up;
                    av.ApplyExternalDamageOnServer(dmg, _ownerName, _ownerTeam, av.transform.position + Vector3.up, -dir, pos, weapLabel);
                    anyHit = true;
                }
            }

            if (_type != GrenadeType.Incendiary)
            {
                RagdollHelper[] ragdolls = FindObjectsByType<RagdollHelper>(FindObjectsSortMode.None);
                float impulse = _type == GrenadeType.HeavyHE ? 320f : 180f;
                for (int i = 0; i < ragdolls.Length; i++)
                    if (ragdolls[i] != null)
                        ragdolls[i].ApplyExplosionImpulse(pos, impulse, _blastRadius * 1.45f);
            }

            PlayerFPSController player = GameLoop.Instance?.Player;
            if (player != null && !player.IsDead)
            {
                float dPlayer = Vector3.Distance(player.transform.position, pos);
                float shakeR = _type == GrenadeType.HeavyHE ? 22f : 14f;
                if (dPlayer < shakeR)
                    player.ApplyExplosionShake((1f - (dPlayer / shakeR)) * (_type == GrenadeType.HeavyHE ? 1.45f : 1f));
                if (_type != GrenadeType.Incendiary && dPlayer < _blastRadius * 0.58f && _ownerIsPlayer)
                {
                    int selfDmg = Mathf.RoundToInt((_type == GrenadeType.HeavyHE ? 52f : 38f) * (1f - dPlayer / (_blastRadius * 0.58f)));
                    if (selfDmg > 2)
                        player.TakeDamage(selfDmg, false, _ownerName, TeamSide.Hostile == _ownerTeam ? TeamSide.Swat : TeamSide.Hostile, pos);
                }
            }

            if (anyHit && _ownerIsPlayer)
                AudioManager.Instance?.PlayHitmarker(false);

            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Persistent burning fire pool spawned by Incendiary / Napalm Grenades.
    /// Continuously scorches enemy soldiers and zombies standing inside for 6.5 seconds.
    /// </summary>
    public class FireZoneHazard : MonoBehaviour
    {
        private float _radius;
        private float _life;
        private float _maxLife;
        private float _nextTick;
        private TeamSide _ownerTeam;
        private string _ownerName;
        private bool _ownerIsPlayer;
        private bool _visualOnly;
        private Light _fireLight;
        private Material _poolMat;

        public static FireZoneHazard Spawn(Vector3 groundPos, float radius, float duration, TeamSide ownerTeam, string ownerName, bool ownerIsPlayer, bool visualOnly = false)
        {
            GameObject root = new GameObject("NapalmFireZone");
            root.transform.position = groundPos + Vector3.up * 0.04f;
            FireZoneHazard hz = root.AddComponent<FireZoneHazard>();
            hz._radius = radius;
            hz._life = duration;
            hz._maxLife = duration;
            hz._ownerTeam = ownerTeam;
            hz._ownerName = ownerName;
            hz._ownerIsPlayer = ownerIsPlayer;
            hz._visualOnly = visualOnly;
            hz.BuildVisual();
            return hz;
        }

        private Texture2D _discTex;
        private Material _flameMat;

        private void BuildVisual()
        {
            Shader unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");

            // Feathered soft molten ember pool on the ground (no hard solid edge!)
            _discTex = BuildSoftRadialTex(64);
            GameObject disc = new GameObject("FireDisc");
            disc.transform.SetParent(transform, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = Vector3.one * (_radius * 2.0f);
            MeshFilter mf = disc.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildFlatQuad();
            _poolMat = new Material(unlit) { mainTexture = _discTex, color = new Color(1.0f, 0.36f, 0.05f, 0.62f) };
            disc.AddComponent<MeshRenderer>().sharedMaterial = _poolMat;

            // Rising real jagged flame tongues (using muzzle_star_0 texture -> ZERO squares!)
            Texture2D flameTex = Resources.Load<Texture2D>("VFX/muzzle_star_0") ?? _discTex;
            _flameMat = new Material(unlit) { mainTexture = flameTex };

            GameObject psGo = new GameObject("FlameParticles");
            psGo.transform.SetParent(transform, false);
            psGo.transform.localPosition = Vector3.up * 0.08f;
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.duration = _maxLife;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.80f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.65f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.38f;
            main.maxParticles = 64;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.20f, 0.90f), new Color(1f, 0.28f, 0.04f, 0.78f));

            var em = ps.emission;
            em.rateOverTime = 34f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = _radius * 0.76f;
            sh.rotation = new Vector3(90f, 0f, 0f);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.85f, 1f, 0.12f));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.88f, 0.35f), 0f), new GradientColorKey(new Color(1f, 0.32f, 0.04f), 0.55f), new GradientColorKey(new Color(0.25f, 0.12f, 0.08f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.65f, 0.55f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = g;

            var pr = psGo.GetComponent<ParticleSystemRenderer>();
            pr.material = _flameMat;

            // Warm flickering illumination
            GameObject lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = Vector3.up * 1.4f;
            _fireLight = lightGo.AddComponent<Light>();
            _fireLight.type = LightType.Point;
            _fireLight.color = new Color(1f, 0.46f, 0.12f);
            _fireLight.range = _radius * 2.4f;
            _fireLight.intensity = 6.0f;
        }

        private static Texture2D BuildSoftRadialTex(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * a;
                    tex.SetPixel(x, y, new Color(1f, Mathf.Lerp(0.45f, 1f, a), Mathf.Lerp(0.1f, 0.35f, a), a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Mesh BuildFlatQuad()
        {
            Mesh m = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }
            };
            m.RecalculateBounds();
            return m;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            float fade = Mathf.Clamp01(_life / 1.2f);
            if (_fireLight != null)
                _fireLight.intensity = (5.0f + Mathf.Sin(Time.time * 17f) * 1.4f) * fade;
            if (_poolMat != null)
                _poolMat.color = new Color(1.0f, 0.34f, 0.04f, 0.48f * fade);

            if (!_visualOnly && Time.time >= _nextTick)
            {
                _nextTick = Time.time + 0.45f;
                BurnEnemiesInside();
            }

            if (_life <= 0f)
                Destroy(gameObject);
        }

        private void BurnEnemiesInside()
        {
            Vector3 center = transform.position;
            bool burnedAny = false;
            var bots = new List<SoldierBot>(SoldierBot.ActiveBots);
            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot b = bots[i];
                if (b == null || b.IsDead || b.Team == _ownerTeam) continue;
                Vector2 d = new Vector2(b.transform.position.x - center.x, b.transform.position.z - center.z);
                if (d.magnitude <= _radius)
                {
                    b.TakeDamage(26, false, _ownerName, _ownerTeam, b.transform.position + Vector3.up * 0.9f, Vector3.up, Vector3.zero, _ownerIsPlayer, "NAPALM FIRE");
                    burnedAny = true;
                }
            }
            if (burnedAny && _ownerIsPlayer)
                AudioManager.Instance?.PlayHitmarker(false);
        }

        private void OnDestroy()
        {
            if (_poolMat != null) Destroy(_poolMat);
            if (_flameMat != null) Destroy(_flameMat);
            if (_discTex != null) Destroy(_discTex);
        }
    }
}
