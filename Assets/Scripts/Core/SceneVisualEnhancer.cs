using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Automatically applies crisp URP Post-Processing (ACES Tonemapping, Bloom, Color Grading, Vignette),
    /// hemisphere trilight ambient balance, soft shadow enforcement, and atmospheric fog on every loaded arena.
    /// </summary>
    public static class SceneVisualEnhancer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            ApplyVisualUpgrade(SceneManager.GetActiveScene());
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyVisualUpgrade(scene);
        }

        private static void ApplyVisualUpgrade(Scene scene)
        {
            if (Camera.main != null)
            {
                UniversalAdditionalCameraData uacd = Camera.main.GetComponent<UniversalAdditionalCameraData>();
                if (uacd != null)
                {
                    uacd.renderPostProcessing = true;
                    if (uacd.antialiasing == AntialiasingMode.None)
                        uacd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                }
            }

            // Ensure crisp URP global Volume exists with valid non-null overrides
            GameObject volObj = GameObject.Find("StrikeZone_GlobalVolume");
            if (volObj == null)
            {
                volObj = new GameObject("StrikeZone_GlobalVolume");
                Volume vol = volObj.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 25f;

                VolumeProfile prof = ScriptableObject.CreateInstance<VolumeProfile>();

                Tonemapping tone = prof.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);

                Bloom bloom = prof.Add<Bloom>(true);
                bloom.threshold.Override(0.92f);
                bloom.intensity.Override(0.45f);
                bloom.scatter.Override(0.60f);

                ColorAdjustments color = prof.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.16f);
                color.contrast.Override(16f);
                color.saturation.Override(14f);

                Vignette vig = prof.Add<Vignette>(true);
                vig.intensity.Override(0.18f);
                vig.smoothness.Override(0.45f);

                vol.sharedProfile = prof;
            }

            bool isDesert = scene.name == "DesertOutpost";
            bool isMega = scene.name == "MegaOutpost";
            bool isStory = scene.name == "StoryCampaign";

            // Hemisphere trilight bounce so character armor, rifles, and dark corners pop cleanly
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (isStory)
            {
                RenderSettings.ambientSkyColor = new Color(0.58f, 0.68f, 0.84f);
                RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.54f);
                RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.24f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.28f, 0.34f, 0.42f);
                RenderSettings.fogDensity = 0.0042f;
            }
            else if (isMega)
            {
                RenderSettings.ambientSkyColor = new Color(0.68f, 0.78f, 0.94f);
                RenderSettings.ambientEquatorColor = new Color(0.54f, 0.56f, 0.58f);
                RenderSettings.ambientGroundColor = new Color(0.32f, 0.31f, 0.28f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.84f);
                RenderSettings.fogDensity = 0.0020f;
            }
            else if (isDesert)
            {
                RenderSettings.ambientSkyColor = new Color(0.76f, 0.84f, 0.96f);
                RenderSettings.ambientEquatorColor = new Color(0.68f, 0.60f, 0.48f);
                RenderSettings.ambientGroundColor = new Color(0.42f, 0.34f, 0.24f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.78f, 0.69f, 0.56f);
                RenderSettings.fogDensity = 0.0045f;
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.56f, 0.64f, 0.78f);
                RenderSettings.ambientEquatorColor = new Color(0.40f, 0.44f, 0.50f);
                RenderSettings.ambientGroundColor = new Color(0.24f, 0.26f, 0.30f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.22f, 0.27f, 0.35f);
                RenderSettings.fogDensity = 0.0075f;
            }

            // Ensure sun/key directional light casts crisp soft shadows
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l != null && l.type == LightType.Directional)
                {
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = 0.85f;
                    if (l.intensity < 1.35f) l.intensity = isDesert ? 1.75f : (isMega ? 1.65f : (isStory ? 1.55f : 1.50f));
                }
            }
        }
    }
}
