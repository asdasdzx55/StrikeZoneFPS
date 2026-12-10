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
        private ObjectPool<ParticleSystem> _sparkPool;
        private ObjectPool<LineRenderer> _tracerPool;
        private ParticleSystem _ambientMotes;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Shader spriteShader = Shader.Find("Sprites/Default");
            _particleMat = new Material(spriteShader);
            _tracerMat = new Material(spriteShader);

            _sparkPool = new ObjectPool<ParticleSystem>(
                createFunc: CreateSparkSystem,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps => { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.gameObject.SetActive(false); },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                defaultCapacity: 12,
                maxSize: 32
            );

            _tracerPool = new ObjectPool<LineRenderer>(
                createFunc: CreateTracerRenderer,
                actionOnGet: lr => lr.gameObject.SetActive(true),
                actionOnRelease: lr => lr.gameObject.SetActive(false),
                actionOnDestroy: lr => { if (lr != null) Destroy(lr.gameObject); },
                defaultCapacity: 12,
                maxSize: 32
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
            ps.Play();
            StartCoroutine(ReleaseAfter(ps, 0.55f));
        }

        public void SpawnMuzzleBurst(Vector3 pos, Vector3 forward)
        {
            ParticleSystem ps = _sparkPool.Get();
            ps.transform.position = pos;
            ps.transform.rotation = Quaternion.LookRotation(forward);
            var main = ps.main;
            main.startColor = Palette.MuzzleFlash;
            ps.Play();
            StartCoroutine(ReleaseAfter(ps, 0.35f));
        }

        public void SpawnTracer(Vector3 start, Vector3 end, bool isPlayer)
        {
            LineRenderer lr = _tracerPool.Get();
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            Color c = isPlayer ? Palette.MuzzleFlash : Palette.Accent;
            lr.startColor = new Color(c.r, c.g, c.b, 0.85f);
            lr.endColor = new Color(c.r, c.g, c.b, 0.1f);
            StartCoroutine(FadeTracerRoutine(lr, c));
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
    }
}
