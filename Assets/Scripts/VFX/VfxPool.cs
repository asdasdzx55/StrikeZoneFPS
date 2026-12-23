using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace StrikeZone
{
    /// <summary>
    /// Pooled VFX manager using UnityEngine.Pool.ObjectPool for sparks, hits, tracers, and ambient dust.
    /// </summary>
    public class VfxPool : MonoBehaviour
    {
        public static VfxPool Instance { get; private set; }

        private Material _particleMat;
        private Material _tracerMat;
        private Material[] _muzzleStarMats;
        private Material _muzzlePlumeMat;
        private Texture2D _softGlowTex;
        private Material _copperMat;
        private Material _brassMat;
        private Material _pelletMat;
        private Material _shotHullMat;
        private Mesh _spitzerBulletMesh;
        private Mesh _cylinderMesh;
        private Mesh _sphereMesh;
        private Mesh _frontQuadMesh;
        private Mesh _plumeQuadMesh;
        private ObjectPool<ParticleSystem> _sparkPool;
        private ObjectPool<ParticleSystem> _smokePool;
        private ObjectPool<MuzzleFlashRig> _muzzlePool;
        private ObjectPool<LineRenderer> _tracerPool;
        private ObjectPool<BulletProjectile> _bulletPool;
        private ObjectPool<ShellCasing> _casingPool;
        private ParticleSystem _ambientMotes;

        private class MuzzleFlashRig
        {
            public GameObject root;
            public Transform starPivot;
            public MeshRenderer starRenderer;
            public Transform plumeH;
            public Transform plumeV;
            public MeshRenderer plumeHRenderer;
            public MeshRenderer plumeVRenderer;
        }

        public bool HasRealisticMuzzleFlash => _muzzleStarMats != null && _muzzleStarMats.Length > 0 && _muzzleStarMats[0] != null && _muzzlePlumeMat != null;

        private class BulletProjectile
        {
            public GameObject root;
            public MeshFilter meshFilter;
            public MeshRenderer meshRenderer;
            public LineRenderer wake;
            public Transform spinBody;
        }

        private class ShellCasing
        {
            public GameObject root;
            public MeshRenderer hullRenderer;
            public MeshRenderer baseRenderer;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Shader spriteShader = Shader.Find("Sprites/Default");
            _softGlowTex = BuildRadialGlowTexture(64);
            _particleMat = new Material(spriteShader) { mainTexture = _softGlowTex };
            _tracerMat = new Material(spriteShader);

            Texture2D star0 = Resources.Load<Texture2D>("VFX/muzzle_star_0");
            Texture2D star1 = Resources.Load<Texture2D>("VFX/muzzle_star_1");
            Texture2D plumeTex = Resources.Load<Texture2D>("VFX/muzzle_side_plume");
            _muzzleStarMats = new[]
            {
                new Material(spriteShader) { mainTexture = star0 != null ? star0 : _softGlowTex },
                new Material(spriteShader) { mainTexture = star1 != null ? star1 : (star0 != null ? star0 : _softGlowTex) }
            };
            _muzzlePlumeMat = new Material(spriteShader) { mainTexture = plumeTex != null ? plumeTex : _softGlowTex };
            _frontQuadMesh = BuildDoubleSidedFrontQuad();
            _plumeQuadMesh = BuildCrossedPlumeQuad();

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _copperMat = MakeMetalMat(litShader, new Color(0.86f, 0.50f, 0.20f, 1f), 0.90f, 0.80f, new Color(1.0f, 0.58f, 0.14f) * 0.65f);
            _brassMat = MakeMetalMat(litShader, new Color(0.90f, 0.72f, 0.24f, 1f), 0.92f, 0.82f, Color.black);
            _pelletMat = MakeMetalMat(litShader, new Color(0.24f, 0.26f, 0.30f, 1f), 0.85f, 0.65f, new Color(0.95f, 0.55f, 0.15f) * 0.35f);
            _shotHullMat = MakeMetalMat(litShader, new Color(0.76f, 0.14f, 0.12f, 1f), 0.15f, 0.45f, Color.black);

            _spitzerBulletMesh = BuildSpitzerBulletMesh();
            GameObject tmpCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _cylinderMesh = tmpCyl.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmpCyl);
            GameObject tmpSph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _sphereMesh = tmpSph.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmpSph);

            _sparkPool = new ObjectPool<ParticleSystem>(
                createFunc: CreateSparkSystem,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps => { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.gameObject.SetActive(false); },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                defaultCapacity: 12,
                maxSize: 32
            );

            _smokePool = new ObjectPool<ParticleSystem>(
                createFunc: CreateWispySmokeSystem,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps => { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.gameObject.SetActive(false); },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                defaultCapacity: 8,
                maxSize: 20
            );

            _muzzlePool = new ObjectPool<MuzzleFlashRig>(
                createFunc: CreateMuzzleFlashRig,
                actionOnGet: m => m.root.SetActive(true),
                actionOnRelease: m => m.root.SetActive(false),
                actionOnDestroy: m => { if (m?.root != null) Destroy(m.root); },
                defaultCapacity: 10,
                maxSize: 24
            );

            _tracerPool = new ObjectPool<LineRenderer>(
                createFunc: CreateTracerRenderer,
                actionOnGet: lr => lr.gameObject.SetActive(true),
                actionOnRelease: lr => lr.gameObject.SetActive(false),
                actionOnDestroy: lr => { if (lr != null) Destroy(lr.gameObject); },
                defaultCapacity: 12,
                maxSize: 32
            );

            _bulletPool = new ObjectPool<BulletProjectile>(
                createFunc: CreateBulletProjectile,
                actionOnGet: b => b.root.SetActive(true),
                actionOnRelease: b => b.root.SetActive(false),
                actionOnDestroy: b => { if (b?.root != null) Destroy(b.root); },
                defaultCapacity: 24,
                maxSize: 64
            );

            _casingPool = new ObjectPool<ShellCasing>(
                createFunc: CreateShellCasing,
                actionOnGet: c => c.root.SetActive(true),
                actionOnRelease: c => c.root.SetActive(false),
                actionOnDestroy: c => { if (c?.root != null) Destroy(c.root); },
                defaultCapacity: 16,
                maxSize: 40
            );

            CreateAmbientDepotMotes();
        }

        public void SpawnImpact(Vector3 pos, Vector3 normal, bool isCharacterHit)
        {
            ParticleSystem ps = _sparkPool.Get();
            ps.transform.position = pos;
            ps.transform.rotation = Quaternion.LookRotation(normal.sqrMagnitude > 0.01f ? normal : Vector3.up);
            var main = ps.main;
            main.startColor = isCharacterHit ? Palette.DangerRed : Palette.Accent;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.gravityModifier = 0.7f;
            ps.Play();
            StartCoroutine(ReleaseAfter(ps, 0.50f));
        }

        public void SpawnShieldDeflect(Vector3 pos, Vector3 normal)
        {
            ParticleSystem ps = _sparkPool.Get();
            ps.transform.position = pos;
            ps.transform.rotation = Quaternion.LookRotation(normal.sqrMagnitude > 0.01f ? normal : Vector3.up);
            var main = ps.main;
            main.startColor = Palette.ArmorBlue;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.0f, 8.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.065f);
            main.gravityModifier = 0.55f;
            ps.Emit(14);
            StartCoroutine(ReleaseAfter(ps, 0.42f));
        }

        public void SpawnMuzzleBurst(Vector3 pos, Vector3 forward, string weaponId = null)
        {
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            bool isSuppressed = weaponId == "smg_mp";
            bool isHeavy = weaponId == "shotgun_m870" || weaponId == "awp_sniper" || weaponId == "m249_lmg" || weaponId == "minigun_500";
            bool isMagnum = weaponId == "deagle_gold";
            bool isSmallPistol = weaponId == "m1911" || weaponId == "glock18_auto";

            float starScale = isSuppressed ? 0.048f : (isSmallPistol ? 0.092f : (isMagnum ? 0.145f : (isHeavy ? 0.195f : 0.130f)));
            float plumeLen  = isSuppressed ? 0.085f : (isSmallPistol ? 0.145f : (isMagnum ? 0.220f : (isHeavy ? 0.290f : 0.195f)));
            float plumeWid  = isSuppressed ? 0.032f : (isSmallPistol ? 0.056f : (isMagnum ? 0.084f : (isHeavy ? 0.105f : 0.072f)));
            float peakAlpha = isSuppressed ? 0.34f  : (isSmallPistol ? 0.86f  : 0.96f);
            float duration  = isSuppressed ? 0.030f : (isHeavy ? 0.055f : 0.042f);

            // 1. Realistic multi-layer directional star + crossed flame plume (zero popcorn blobs!)
            MuzzleFlashRig rig = _muzzlePool.Get();
            rig.root.transform.position = pos;
            rig.root.transform.rotation = Quaternion.LookRotation(forward);
            int starIdx = UnityEngine.Random.Range(0, _muzzleStarMats.Length);
            rig.starRenderer.sharedMaterial = _muzzleStarMats[starIdx];
            rig.starPivot.localPosition = new Vector3(0f, 0f, 0.012f);
            rig.starPivot.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            rig.plumeH.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-18f, 18f));
            rig.plumeV.localRotation = rig.plumeH.localRotation * Quaternion.Euler(0f, 0f, 90f);
            StartCoroutine(MuzzleFlashRoutine(rig, starScale, plumeLen, plumeWid, peakAlpha, duration));

            // 2. Subtle hairline ember spark (only 1-2 tiny fast streaks, never round drooping balls)
            if (!isSuppressed)
            {
                ParticleSystem sp = _sparkPool.Get();
                sp.transform.position = pos + forward * 0.02f;
                sp.transform.rotation = Quaternion.LookRotation(forward);
                var main = sp.main;
                main.startColor = new Color(1f, 0.84f, 0.45f, 0.92f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.020f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 11f);
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
                main.gravityModifier = 0.05f;
                sp.Emit(isHeavy ? 4 : 2);
                StartCoroutine(ReleaseAfter(sp, 0.14f));
            }

            // 3. Faint pale gunsmoke wisp drifting gently upward from muzzle
            ParticleSystem sm = _smokePool.Get();
            sm.transform.position = pos + forward * 0.06f;
            sm.transform.rotation = Quaternion.LookRotation((forward * 0.55f + Vector3.up * 0.85f).normalized);
            var smMain = sm.main;
            smMain.startColor = new Color(0.84f, 0.86f, 0.90f, isSuppressed ? 0.06f : 0.10f);
            sm.Emit(isHeavy ? 2 : 1);
            StartCoroutine(ReleaseSmokeAfter(sm, 0.42f));
        }

        public void SpawnTracer(Vector3 start, Vector3 end, bool isPlayer, string weaponId = null)
        {
            Vector3 delta = end - start;
            float dist = delta.magnitude;
            if (dist < 0.05f) return;

            if (weaponId == "plasma_laser_x")
            {
                SpawnLaserBeam(start, end, new Color(0.10f, 0.92f, 1.0f));
                return;
            }

            bool isShotgun = weaponId == "shotgun_m870";
            bool isSniper = weaponId == "awp_sniper" || weaponId == "barrett_m82_50";
            bool isPistol = weaponId == "m1911" || weaponId == "deagle_gold";

            BulletProjectile bp = _bulletPool.Get();
            bp.meshFilter.sharedMesh = isShotgun ? _sphereMesh : _spitzerBulletMesh;
            bp.meshRenderer.sharedMaterial = isShotgun ? _pelletMat : (isPistol ? _brassMat : _copperMat);

            Vector3 bScale = isShotgun
                ? new Vector3(0.024f, 0.024f, 0.036f)
                : (isSniper ? new Vector3(0.034f, 0.034f, 0.28f)
                : (isPistol ? new Vector3(0.030f, 0.030f, 0.16f)
                : new Vector3(0.024f, 0.024f, 0.21f)));
            bp.spinBody.localScale = bScale;

            Color wakeColor = isPlayer
                ? (isSniper ? new Color(1f, 0.90f, 0.45f, 0.72f) : (isShotgun ? new Color(0.95f, 0.75f, 0.45f, 0.45f) : new Color(1f, 0.80f, 0.35f, 0.52f)))
                : new Color(1f, 0.48f, 0.22f, 0.50f);

            bp.wake.startWidth = isSniper ? 0.022f : (isShotgun ? 0.012f : 0.016f);
            bp.wake.endWidth = 0.002f;
            bp.wake.startColor = wakeColor;
            bp.wake.endColor = new Color(wakeColor.r, wakeColor.g, wakeColor.b, 0f);

            float speed = isSniper ? 220f : (isShotgun ? 115f : 155f);
            float flightDur = Mathf.Clamp(dist / speed, 0.035f, 0.16f);
            StartCoroutine(FlyRealisticBulletRoutine(bp, start, end, flightDur, wakeColor));
        }

        public void SpawnLaserBeam(Vector3 start, Vector3 end, Color beamColor)
        {
            StartCoroutine(LaserBeamRoutine(start, end, beamColor));
        }

        private System.Collections.IEnumerator LaserBeamRoutine(Vector3 start, Vector3 end, Color beamColor)
        {
            GameObject go = new GameObject("LaserBeamFX");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            Material mat = new Material(sh);
            mat.color = beamColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", beamColor);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", beamColor * 4.0f);
            lr.sharedMaterial = mat;
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.useWorldSpace = true;

            float dur = 0.09f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(t / dur);
                lr.startWidth = 0.036f * k + 0.004f;
                lr.endWidth = 0.022f * k + 0.002f;
                yield return null;
            }
            Destroy(mat);
            Destroy(go);
        }

        public void SpawnShellCasing(Vector3 pos, Vector3 rightDir, Vector3 upDir, Vector3 forwardDir, bool isShotgunShell)
        {
            ShellCasing sc = _casingPool.Get();
            sc.root.transform.position = pos;
            sc.root.transform.rotation = Quaternion.LookRotation(forwardDir, upDir);
            if (isShotgunShell)
            {
                sc.root.transform.localScale = new Vector3(0.015f, 0.015f, 0.048f);
                sc.hullRenderer.sharedMaterial = _shotHullMat;
            }
            else
            {
                sc.root.transform.localScale = new Vector3(0.009f, 0.009f, 0.032f);
                sc.hullRenderer.sharedMaterial = _brassMat;
            }
            Vector3 vel = rightDir * UnityEngine.Random.Range(1.8f, 3.0f)
                        + upDir * UnityEngine.Random.Range(1.5f, 2.5f)
                        - forwardDir * UnityEngine.Random.Range(0.2f, 0.9f);
            Vector3 spin = new Vector3(
                UnityEngine.Random.Range(-720f, 720f),
                UnityEngine.Random.Range(-720f, 720f),
                UnityEngine.Random.Range(-720f, 720f));
            StartCoroutine(ShellCasingRoutine(sc, vel, spin));
        }

        public void SpawnExplosion(Vector3 center)
        {
            Color[] cols = { Palette.MuzzleFlash, Palette.DangerRed, Palette.SmokeTint, Palette.Accent };
            for (int i = 0; i < 4; i++)
            {
                ParticleSystem ps = _sparkPool.Get();
                ps.transform.position = center + Vector3.up * (0.25f + i * 0.25f);
                ps.transform.rotation = Quaternion.Euler(-90f, i * 90f, 0f);
                var main = ps.main;
                main.startColor = cols[i];
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.48f);
                ps.Emit(24);
                StartCoroutine(ReleaseAfter(ps, 0.9f));
            }
        }

        public void SpawnBombDetonationBlast(Vector3 center)
        {
            SpawnExplosion(center + Vector3.up * 0.6f);
            for (int ring = 0; ring < 6; ring++)
            {
                float ang = ring * (Mathf.PI * 2f / 6f);
                Vector3 off = new Vector3(Mathf.Cos(ang) * 2.2f, 0.9f + (ring % 2) * 0.8f, Mathf.Sin(ang) * 2.2f);
                SpawnExplosion(center + off);
            }
            StartCoroutine(BombShockwaveRoutine(center + Vector3.up * 0.45f));
        }

        private System.Collections.IEnumerator BombShockwaveRoutine(Vector3 center)
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");

            GameObject fireball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fireball.name = "C4DetonationFireball";
            Destroy(fireball.GetComponent<Collider>());
            fireball.transform.position = center;
            Material fireMat = new Material(unlit);
            Color fireCol = new Color(1f, 0.52f, 0.12f, 0.95f);
            fireMat.color = fireCol;
            if (fireMat.HasProperty("_BaseColor")) fireMat.SetColor("_BaseColor", fireCol);
            fireball.GetComponent<Renderer>().sharedMaterial = fireMat;

            GameObject wave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wave.name = "C4ShockwaveRing";
            Destroy(wave.GetComponent<Collider>());
            wave.transform.position = new Vector3(center.x, center.y + 0.15f, center.z);
            Material waveMat = new Material(unlit);
            Color waveCol = new Color(1f, 0.78f, 0.30f, 0.75f);
            waveMat.color = waveCol;
            if (waveMat.HasProperty("_BaseColor")) waveMat.SetColor("_BaseColor", waveCol);
            wave.GetComponent<Renderer>().sharedMaterial = waveMat;

            GameObject flashObj = new GameObject("C4BlastFlash");
            flashObj.transform.position = center + Vector3.up * 2.2f;
            Light flash = flashObj.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.65f, 0.25f);
            flash.range = 38f;
            flash.intensity = 16f;

            float dur = 1.9f;
            float t = 0f;
            bool secondaryBurst = false;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                if (!secondaryBurst && t >= 0.32f)
                {
                    secondaryBurst = true;
                    SpawnExplosion(center + new Vector3(0f, 2.4f, 0f));
                }

                float fbScale = k < 0.35f ? Mathf.Lerp(1.2f, 9.5f, k / 0.35f) : Mathf.Lerp(9.5f, 14.5f, (k - 0.35f) / 0.65f);
                fireball.transform.localScale = Vector3.one * fbScale;
                Color fc = Color.Lerp(new Color(1f, 0.68f, 0.18f, 0.95f), new Color(0.20f, 0.08f, 0.04f, 0f), k);
                fireMat.color = fc;
                if (fireMat.HasProperty("_BaseColor")) fireMat.SetColor("_BaseColor", fc);

                float ringR = Mathf.Lerp(2.0f, 24.0f, Ease.OutCubic(k));
                wave.transform.localScale = new Vector3(ringR, Mathf.Lerp(0.45f, 0.08f, k), ringR);
                Color wc = Color.Lerp(new Color(1f, 0.80f, 0.35f, 0.72f), new Color(0.4f, 0.25f, 0.15f, 0f), k);
                waveMat.color = wc;
                if (waveMat.HasProperty("_BaseColor")) waveMat.SetColor("_BaseColor", wc);

                flash.intensity = Mathf.Lerp(16f, 0f, k);
                yield return null;
            }

            Destroy(fireball);
            Destroy(wave);
            Destroy(flashObj);
            Destroy(fireMat);
            Destroy(waveMat);
        }

        public void SpawnCelebrationBurst(Vector3 center)
        {
            for (int i = 0; i < 3; i++)
            {
                ParticleSystem ps = _sparkPool.Get();
                ps.transform.position = center + new Vector3((i - 1) * 1.4f, 0.5f, 0f);
                ps.transform.rotation = Quaternion.Euler(-75f, 0f, 0f);
                var main = ps.main;
                main.startColor = i == 1 ? Palette.HealthGreen : Palette.Accent;
                ps.Emit(18);
                StartCoroutine(ReleaseAfter(ps, 0.85f));
            }
        }

        private ParticleSystem CreateSparkSystem()
        {
            GameObject go = new GameObject("PooledSparkVfx");
            go.transform.SetParent(transform);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.35f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.gravityModifier = 0.7f;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.05f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.material = _particleMat;
            return ps;
        }

        private LineRenderer CreateTracerRenderer()
        {
            GameObject go = new GameObject("PooledTracer");
            go.transform.SetParent(transform);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.025f;
            lr.endWidth = 0.008f;
            lr.material = _tracerMat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private void CreateAmbientDepotMotes()
        {
            GameObject go = new GameObject("AmbientDepotMotes");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(0f, 4.5f, 0f);
            _ambientMotes = go.AddComponent<ParticleSystem>();
            _ambientMotes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _ambientMotes.main;
            main.loop = true;
            main.startLifetime = 6.5f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startColor = Palette.SmokeTint;
            main.maxParticles = 24;

            var emission = _ambientMotes.emission;
            emission.rateOverTime = 3.5f;

            var shape = _ambientMotes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 5f, 32f);

            var vel = _ambientMotes.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.25f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(0.15f);

            var rend = _ambientMotes.GetComponent<ParticleSystemRenderer>();
            rend.material = _particleMat;
            _ambientMotes.Play();
        }

        private IEnumerator ReleaseAfter(ParticleSystem ps, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null && ps.gameObject.activeSelf)
                _sparkPool.Release(ps);
        }

        private IEnumerator ReleaseSmokeAfter(ParticleSystem ps, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null && ps.gameObject.activeSelf)
                _smokePool.Release(ps);
        }

        private IEnumerator MuzzleFlashRoutine(MuzzleFlashRig rig, float starScale, float plumeLen, float plumeWid, float peakAlpha, float duration)
        {
            float elapsed = 0f;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            Color starCol = new Color(1f, 0.95f, 0.80f, peakAlpha);
            Color plumeCol = new Color(1f, 0.88f, 0.62f, peakAlpha * 0.88f);
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float fade = 1f - (t * t);
                float sz = Mathf.Lerp(1.06f, 0.58f, t);

                rig.starPivot.localScale = Vector3.one * (starScale * sz);
                rig.plumeH.localScale = new Vector3(plumeWid * sz, plumeWid * sz, plumeLen * Mathf.Lerp(1.0f, 0.65f, t));
                rig.plumeV.localScale = rig.plumeH.localScale;

                starCol.a = peakAlpha * fade;
                mpb.SetColor("_Color", starCol);
                rig.starRenderer.SetPropertyBlock(mpb);

                plumeCol.a = peakAlpha * 0.88f * fade;
                mpb.SetColor("_Color", plumeCol);
                rig.plumeHRenderer.SetPropertyBlock(mpb);
                rig.plumeVRenderer.SetPropertyBlock(mpb);

                elapsed += Time.deltaTime;
                yield return null;
            }
            if (rig?.root != null && rig.root.activeSelf)
                _muzzlePool.Release(rig);
        }

        private ParticleSystem CreateWispySmokeSystem()
        {
            GameObject go = new GameObject("PooledGunSmoke");
            go.transform.SetParent(transform);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.40f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
            main.gravityModifier = -0.18f;
            main.maxParticles = 12;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.015f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 2.2f));

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.7f, 0.72f, 0.76f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = g;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.material = _particleMat;
            return ps;
        }

        private MuzzleFlashRig CreateMuzzleFlashRig()
        {
            GameObject root = new GameObject("PooledMuzzleFlash");
            root.transform.SetParent(transform);

            GameObject starGo = new GameObject("StarFront");
            starGo.transform.SetParent(root.transform, false);
            starGo.AddComponent<MeshFilter>().sharedMesh = _frontQuadMesh;
            MeshRenderer starMr = starGo.AddComponent<MeshRenderer>();
            starMr.sharedMaterial = _muzzleStarMats[0];
            starMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            starMr.receiveShadows = false;

            GameObject phGo = new GameObject("PlumeH");
            phGo.transform.SetParent(root.transform, false);
            phGo.AddComponent<MeshFilter>().sharedMesh = _plumeQuadMesh;
            MeshRenderer phMr = phGo.AddComponent<MeshRenderer>();
            phMr.sharedMaterial = _muzzlePlumeMat;
            phMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            phMr.receiveShadows = false;

            GameObject pvGo = new GameObject("PlumeV");
            pvGo.transform.SetParent(root.transform, false);
            pvGo.AddComponent<MeshFilter>().sharedMesh = _plumeQuadMesh;
            MeshRenderer pvMr = pvGo.AddComponent<MeshRenderer>();
            pvMr.sharedMaterial = _muzzlePlumeMat;
            pvMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pvMr.receiveShadows = false;

            return new MuzzleFlashRig
            {
                root = root,
                starPivot = starGo.transform,
                starRenderer = starMr,
                plumeH = phGo.transform,
                plumeV = pvGo.transform,
                plumeHRenderer = phMr,
                plumeVRenderer = pvMr
            };
        }

        private static Mesh BuildDoubleSidedFrontQuad()
        {
            Vector3[] verts =
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),   new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),   new Vector3(-0.5f, 0.5f, 0f)
            };
            Vector2[] uvs =
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            int[] tris = { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 };
            Mesh m = new Mesh { name = "MuzzleStarQuad", vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCrossedPlumeQuad()
        {
            // Double-sided quad running from z=0 (muzzle exit, u=0) to z=1 (tip, u=1)
            Vector3[] verts =
            {
                new Vector3(0f, -0.5f, 0f), new Vector3(0f, -0.5f, 1f),
                new Vector3(0f,  0.5f, 1f), new Vector3(0f,  0.5f, 0f),
                new Vector3(0f, -0.5f, 0f), new Vector3(0f, -0.5f, 1f),
                new Vector3(0f,  0.5f, 1f), new Vector3(0f,  0.5f, 0f)
            };
            Vector2[] uvs =
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            int[] tris = { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 };
            Mesh m = new Mesh { name = "MuzzlePlumeQuad", vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateBounds();
            return m;
        }

        private IEnumerator FadeTracerRoutine(LineRenderer lr, Color baseColor)
        {
            float elapsed = 0f;
            const float dur = 0.09f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(0.85f, 0f, elapsed / dur);
                lr.startColor = new Color(baseColor.r, baseColor.g, baseColor.b, a);
                lr.endColor = new Color(baseColor.r, baseColor.g, baseColor.b, a * 0.2f);
                yield return null;
            }
            if (lr != null && lr.gameObject.activeSelf)
                _tracerPool.Release(lr);
        }

        private IEnumerator FlyRealisticBulletRoutine(BulletProjectile bp, Vector3 start, Vector3 end, float flightDur, Color wakeColor)
        {
            Vector3 dir = (end - start).normalized;
            Quaternion lookRot = Quaternion.LookRotation(dir);
            bp.root.transform.rotation = lookRot;
            float wakeLen = Mathf.Min(Vector3.Distance(start, end) * 0.45f, 4.2f);

            float elapsed = 0f;
            while (elapsed < flightDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flightDur);
                Vector3 headPos = Vector3.Lerp(start, end, t);
                Vector3 tailPos = Vector3.Lerp(start, headPos, Mathf.Clamp01(1f - (wakeLen / Mathf.Max(0.1f, Vector3.Distance(start, end)))));
                if (Vector3.Distance(headPos, tailPos) > wakeLen)
                    tailPos = headPos - dir * wakeLen;

                bp.root.transform.position = headPos;
                bp.spinBody.Rotate(0f, 0f, 2400f * Time.deltaTime, Space.Self);
                bp.wake.SetPosition(0, headPos);
                bp.wake.SetPosition(1, tailPos);
                float alpha = Mathf.Lerp(wakeColor.a, wakeColor.a * 0.35f, t);
                bp.wake.startColor = new Color(wakeColor.r, wakeColor.g, wakeColor.b, alpha);
                bp.wake.endColor = new Color(wakeColor.r, wakeColor.g, wakeColor.b, 0f);
                yield return null;
            }

            // Brief vapor trail linger after bullet hits
            bp.spinBody.gameObject.SetActive(false);
            float linger = 0f;
            while (linger < 0.055f)
            {
                linger += Time.deltaTime;
                float a = Mathf.Lerp(wakeColor.a * 0.35f, 0f, linger / 0.055f);
                bp.wake.startColor = new Color(wakeColor.r, wakeColor.g, wakeColor.b, a);
                yield return null;
            }
            bp.spinBody.gameObject.SetActive(true);
            if (bp.root != null && bp.root.activeSelf)
                _bulletPool.Release(bp);
        }

        private IEnumerator ShellCasingRoutine(ShellCasing sc, Vector3 vel, Vector3 spin)
        {
            float elapsed = 0f;
            const float life = 0.85f;
            Vector3 pos = sc.root.transform.position;
            float floorY = pos.y - 1.35f;
            RaycastHit[] floorHits = Physics.RaycastAll(pos, Vector3.down, 4.5f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            System.Array.Sort(floorHits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < floorHits.Length; i++)
            {
                if (floorHits[i].collider is CharacterController || floorHits[i].collider.GetComponent<Hitbox>() != null) continue;
                floorY = floorHits[i].point.y + 0.015f;
                break;
            }

            while (elapsed < life)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                vel.y -= 13.5f * dt;
                pos += vel * dt;
                if (pos.y <= floorY && vel.y < 0f)
                {
                    pos.y = floorY;
                    vel.y = -vel.y * 0.42f;
                    vel.x *= 0.65f;
                    vel.z *= 0.65f;
                    spin *= 0.55f;
                }
                sc.root.transform.position = pos;
                sc.root.transform.Rotate(spin * dt, Space.Self);
                yield return null;
            }
            if (sc.root != null && sc.root.activeSelf)
                _casingPool.Release(sc);
        }

        private BulletProjectile CreateBulletProjectile()
        {
            GameObject root = new GameObject("PooledRealisticBullet");
            root.transform.SetParent(transform);

            GameObject spin = new GameObject("SpinBody");
            spin.transform.SetParent(root.transform, false);
            MeshFilter mf = spin.AddComponent<MeshFilter>();
            mf.sharedMesh = _spitzerBulletMesh;
            MeshRenderer mr = spin.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _copperMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            LineRenderer lr = root.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.material = _tracerMat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;

            return new BulletProjectile
            {
                root = root,
                meshFilter = mf,
                meshRenderer = mr,
                wake = lr,
                spinBody = spin.transform
            };
        }

        private ShellCasing CreateShellCasing()
        {
            GameObject root = new GameObject("PooledShellCasing");
            root.transform.SetParent(transform);

            GameObject hull = new GameObject("Hull");
            hull.transform.SetParent(root.transform, false);
            hull.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hull.transform.localScale = new Vector3(1f, 0.42f, 1f);
            MeshFilter hmf = hull.AddComponent<MeshFilter>();
            hmf.sharedMesh = _cylinderMesh;
            MeshRenderer hmr = hull.AddComponent<MeshRenderer>();
            hmr.sharedMaterial = _brassMat;
            hmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject rim = new GameObject("Rim");
            rim.transform.SetParent(root.transform, false);
            rim.transform.localPosition = new Vector3(0f, 0f, -0.35f);
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rim.transform.localScale = new Vector3(1.12f, 0.14f, 1.12f);
            MeshFilter rmf = rim.AddComponent<MeshFilter>();
            rmf.sharedMesh = _cylinderMesh;
            MeshRenderer rmr = rim.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = _brassMat;
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return new ShellCasing { root = root, hullRenderer = hmr, baseRenderer = rmr };
        }

        private static Material MakeMetalMat(Shader shader, Color col, float metallic, float smoothness, Color emission)
        {
            Material mat = new Material(shader);
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            }
            return mat;
        }

        private static Texture2D BuildRadialGlowTexture(int size)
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
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Mesh BuildSpitzerBulletMesh()
        {
            // Pointed ogive rifle/pistol bullet aligned along +Z (z: -0.50 base -> +0.50 spitzer tip)
            const int seg = 10;
            Vector3[] verts = new Vector3[seg * 2 + 2];
            int[] tris = new int[seg * 12];
            float rBase = 0.42f;
            float rNeck = 0.46f;
            for (int i = 0; i < seg; i++)
            {
                float ang = (i / (float)seg) * Mathf.PI * 2f;
                float x = Mathf.Cos(ang);
                float y = Mathf.Sin(ang);
                verts[i] = new Vector3(x * rBase, y * rBase, -0.50f);
                verts[seg + i] = new Vector3(x * rNeck, y * rNeck, 0.05f);
            }
            int backCenter = seg * 2;
            int tipCenter = seg * 2 + 1;
            verts[backCenter] = new Vector3(0f, 0f, -0.52f);
            verts[tipCenter] = new Vector3(0f, 0f, 0.55f);

            int idx = 0;
            for (int i = 0; i < seg; i++)
            {
                int next = (i + 1) % seg;
                // Cylindrical body quad (2 tris)
                tris[idx++] = i; tris[idx++] = next; tris[idx++] = seg + next;
                tris[idx++] = i; tris[idx++] = seg + next; tris[idx++] = seg + i;
                // Pointed spitzer nose cone
                tris[idx++] = seg + i; tris[idx++] = seg + next; tris[idx++] = tipCenter;
                // Base cap
                tris[idx++] = backCenter; tris[idx++] = next; tris[idx++] = i;
            }
            Mesh m = new Mesh { name = "SpitzerBulletMesh", vertices = verts, triangles = tris };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
