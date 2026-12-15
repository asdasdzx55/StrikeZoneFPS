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
        private static bool _appliedDesktopResolution;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            EnsureSharpDesktopDisplay();
            ApplyVisualUpgrade(SceneManager.GetActiveScene());
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void EnsureSharpDesktopDisplay()
        {
            if (_appliedDesktopResolution || Application.isMobilePlatform || Application.isBatchMode) return;
            _appliedDesktopResolution = true;

            if (QualitySettings.names != null && QualitySettings.names.Length > 1)
                QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.renderScale = 1.0f;

            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-screen-width" || args[i] == "-screen-height" || args[i] == "-popupwindow")
                    return;
            }

            int targetW = Display.main != null ? Display.main.systemWidth : Screen.currentResolution.width;
            int targetH = Display.main != null ? Display.main.systemHeight : Screen.currentResolution.height;
            Resolution[] modes = Screen.resolutions;
            if (modes != null && modes.Length > 0)
            {
                Resolution nativeMax = modes[modes.Length - 1];
                if (nativeMax.width > targetW)
                {
                    targetW = nativeMax.width;
                    targetH = nativeMax.height;
                }
            }
            if (targetW >= 1280 && targetH >= 720 && (Screen.width != targetW || Screen.height != targetH || !Screen.fullScreen))
                Screen.SetResolution(targetW, targetH, FullScreenMode.FullScreenWindow);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyVisualUpgrade(scene);
        }

        public static void ApplyVisualUpgrade(Scene scene)
        {
            EnvironmentRealismEnhancer.EnhanceScene(scene);

            if (Camera.main != null)
            {
                Camera.main.nearClipPlane = 0.02f;
                UniversalAdditionalCameraData uacd = Camera.main.GetComponent<UniversalAdditionalCameraData>();
                if (uacd != null)
                {
                    uacd.renderPostProcessing = true;
                    if (!Application.isMobilePlatform)
                    {
                        uacd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                        uacd.antialiasingQuality = AntialiasingQuality.High;
                    }
                    else if (uacd.antialiasing == AntialiasingMode.None)
                    {
                        uacd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                    }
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
                bloom.threshold.Override(1.18f);
                bloom.intensity.Override(0.24f);
                bloom.scatter.Override(0.42f);

                ColorAdjustments color = prof.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.08f);
                color.contrast.Override(12f);
                color.saturation.Override(10f);

                Vignette vig = prof.Add<Vignette>(true);
                vig.intensity.Override(0.14f);
                vig.smoothness.Override(0.42f);

                vol.sharedProfile = prof;
            }

            bool isDesert = scene.name == "DesertOutpost";
            bool isMega = scene.name == "MegaOutpost";
            bool isStory = scene.name == "StoryCampaign";
            bool isLab = scene.name == "SecretLabCore";
            int epIdx = (GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign)
                ? GameLoop.Instance.SelectedStoryEpisode
                : -1;

            // Hemisphere trilight bounce + per-stage / per-episode atmosphere so every mission feels unique
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (isLab)
            {
                RenderSettings.ambientSkyColor = new Color(0.24f, 0.42f, 0.48f);
                RenderSettings.ambientEquatorColor = new Color(0.32f, 0.16f, 0.20f);
                RenderSettings.ambientGroundColor = new Color(0.14f, 0.18f, 0.22f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = epIdx == 9 ? new Color(0.16f, 0.08f, 0.12f) : new Color(0.08f, 0.18f, 0.20f);
                RenderSettings.fogDensity = 0.0085f;
            }
            else if (isStory)
            {
                if (epIdx == 3)
                {
                    RenderSettings.ambientSkyColor = new Color(0.36f, 0.56f, 0.44f);
                    RenderSettings.ambientEquatorColor = new Color(0.28f, 0.40f, 0.30f);
                    RenderSettings.ambientGroundColor = new Color(0.18f, 0.24f, 0.18f);
                    RenderSettings.fogColor = new Color(0.14f, 0.28f, 0.18f);
                    RenderSettings.fogDensity = 0.0075f;
                }
                else if (epIdx == 8)
                {
                    RenderSettings.ambientSkyColor = new Color(0.42f, 0.26f, 0.30f);
                    RenderSettings.ambientEquatorColor = new Color(0.38f, 0.22f, 0.24f);
                    RenderSettings.ambientGroundColor = new Color(0.20f, 0.14f, 0.14f);
                    RenderSettings.fogColor = new Color(0.22f, 0.10f, 0.12f);
                    RenderSettings.fogDensity = 0.0072f;
                }
                else
                {
                    RenderSettings.ambientSkyColor = new Color(0.58f, 0.68f, 0.84f);
                    RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.54f);
                    RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.24f);
                    RenderSettings.fogColor = new Color(0.28f, 0.34f, 0.42f);
                    RenderSettings.fogDensity = 0.0042f;
                }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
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
                RenderSettings.fogColor = epIdx == 4 ? new Color(0.78f, 0.56f, 0.40f) : new Color(0.78f, 0.69f, 0.56f);
                RenderSettings.fogDensity = 0.0024f;
            }
            else
            {
                bool redAlert = epIdx == 5;
                RenderSettings.ambientSkyColor = redAlert ? new Color(0.52f, 0.28f, 0.32f) : new Color(0.56f, 0.64f, 0.78f);
                RenderSettings.ambientEquatorColor = redAlert ? new Color(0.44f, 0.22f, 0.24f) : new Color(0.40f, 0.44f, 0.50f);
                RenderSettings.ambientGroundColor = new Color(0.24f, 0.26f, 0.30f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = redAlert ? new Color(0.32f, 0.14f, 0.16f) : new Color(0.22f, 0.27f, 0.35f);
                RenderSettings.fogDensity = 0.0028f;
            }

            // Ensure sun/key directional light casts crisp soft shadows and update procedural sky tint cleanly per map
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_SkyTint"))
            {
                Material skyMat = new Material(RenderSettings.skybox);
                if (isDesert)
                {
                    skyMat.SetColor("_SkyTint", new Color(0.45f, 0.54f, 0.68f));
                    skyMat.SetColor("_GroundColor", new Color(0.55f, 0.44f, 0.30f));
                    if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.28f);
                }
                else if (isMega)
                {
                    skyMat.SetColor("_SkyTint", new Color(0.32f, 0.50f, 0.72f));
                    skyMat.SetColor("_GroundColor", new Color(0.36f, 0.33f, 0.28f));
                    if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.24f);
                }
                else if (isLab)
                {
                    skyMat.SetColor("_SkyTint", new Color(0.08f, 0.14f, 0.18f));
                    if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 0.75f);
                }
                RenderSettings.skybox = skyMat;
                DynamicGI.UpdateEnvironment();
            }

            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l != null && l.type == LightType.Directional)
                {
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = 0.85f;
                    if (l.intensity < 1.35f) l.intensity = isLab ? 1.15f : (isDesert ? 1.75f : (isMega ? 1.65f : (isStory ? 1.55f : 1.50f)));
                }
            }
        }
    }
}
