using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    public enum PbrSurfaceKind
    {
        Asphalt,
        Concrete,
        DesertSand,
        CorrugatedSteel,
        GunMetal,
        WalnutWood,
        PolymerGrip,
        SandbagFabric,
        DesertRock,
        BrushedGold
    }

    /// <summary>
    /// Generates and caches seamless procedural Albedo + NormalMap PBR textures at startup
    /// so terrain, structures, and weapons show authentic surface grain, seams, and specular detail
    /// instead of flat untextured plastic blocks.
    /// </summary>
    public static class ProceduralPbrTextures
    {
        private struct SurfacePair
        {
            public Texture2D albedo;
            public Texture2D normal;
        }

        private static readonly Dictionary<PbrSurfaceKind, SurfacePair> Cache = new Dictionary<PbrSurfaceKind, SurfacePair>();

        public static void ApplyToMaterial(Material mat, PbrSurfaceKind kind, Vector2 tiling, Color tint, float metallic, float smoothness, float normalStrength = 1.0f)
        {
            if (mat == null) return;
            SurfacePair pair = GetOrBuild(kind);

            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", pair.albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", pair.albedo);
                mat.SetTextureScale("_MainTex", tiling);
            }
            if (mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", pair.normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", normalStrength);
            }
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        }

        public static Material CreatePbrMaterial(PbrSurfaceKind kind, Vector2 tiling, Color tint, float metallic, float smoothness, float normalStrength = 1.0f)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(lit);
            ApplyToMaterial(m, kind, tiling, tint, metallic, smoothness, normalStrength);
            return m;
        }

        private static SurfacePair GetOrBuild(PbrSurfaceKind kind)
        {
            if (Cache.TryGetValue(kind, out SurfacePair existing) && existing.albedo != null && existing.normal != null)
                return existing;

            const int size = 256;
            float[] heights = new float[size * size];
            Color[] colors = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    EvalSurfacePixel(kind, u, v, x, y, size, out Color col, out float h);
                    int idx = y * size + x;
                    colors[idx] = col;
                    heights[idx] = h;
                }
            }

            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = $"ProcAlb_{kind}",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            albedo.SetPixels(colors);
            albedo.Apply(true, false);

            Texture2D normal = BuildNormalMapFromHeights(heights, size, kind);
            normal.name = $"ProcNrm_{kind}";

            SurfacePair pair = new SurfacePair { albedo = albedo, normal = normal };
            Cache[kind] = pair;
            return pair;
        }

        private static void EvalSurfacePixel(PbrSurfaceKind kind, float u, float v, int x, int y, int size, out Color col, out float h)
        {
            float n1 = TileNoise(u * 8f, v * 8f, 8f, 17);
            float n2 = TileNoise(u * 24f, v * 24f, 24f, 53);
            float n3 = Hash2D(x, y);

            switch (kind)
            {
                case PbrSurfaceKind.Asphalt:
                {
                    float fine = n3 * 0.45f + n2 * 0.35f + n1 * 0.20f;
                    float seam = Mathf.Abs(v - 0.5f) < 0.008f ? -0.25f : 0f;
                    float g = 0.72f + fine * 0.28f + seam * 0.2f;
                    col = new Color(g, g * 1.01f, g * 1.03f, 1f);
                    h = fine + seam;
                    break;
                }
                case PbrSurfaceKind.Concrete:
                {
                    float slabU = (u < 0.014f || u > 0.986f || v < 0.014f || v > 0.986f) ? -0.35f : 0f;
                    float mottle = n1 * 0.55f + n2 * 0.30f + n3 * 0.15f;
                    float lum = Mathf.Clamp01(0.76f + (mottle - 0.5f) * 0.24f + slabU * 0.22f);
                    col = new Color(lum * 1.01f, lum, lum * 0.96f, 1f);
                    h = mottle + slabU;
                    break;
                }
                case PbrSurfaceKind.DesertSand:
                {
                    float fine = TileNoise(u * 18f, v * 18f, 18f, 41);
                    float ripple = 0.5f + 0.5f * Mathf.Sin((v * 8f + n1 * 0.9f) * Mathf.PI * 2f);
                    float grain = n2 * 0.52f + fine * 0.30f + n3 * 0.18f;
                    h = ripple * 0.16f + grain * 0.84f;
                    float shade = 0.86f + (h - 0.5f) * 0.12f;
                    col = new Color(shade * 1.04f, shade * 0.97f, shade * 0.85f, 1f);
                    break;
                }
                case PbrSurfaceKind.CorrugatedSteel:
                {
                    float wave = 0.5f + 0.5f * Mathf.Cos(u * 24f * Mathf.PI * 2f);
                    float streak = TileNoise(u * 4f, v * 32f, 32f, 91);
                    float rivet = (Mathf.Abs(v - 0.08f) < 0.025f || Mathf.Abs(v - 0.92f) < 0.025f) && ((x % 16) < 3) ? 0.25f : 0f;
                    h = wave * 0.72f + streak * 0.20f + rivet;
                    float lum = 0.68f + wave * 0.26f + (n2 - 0.5f) * 0.10f;
                    col = new Color(lum * 0.98f, lum, lum * 1.04f, 1f);
                    break;
                }
                case PbrSurfaceKind.WalnutWood:
                {
                    float warp = TileNoise(u * 6f, v * 28f, 28f, 113) * 0.65f + n2 * 0.35f;
                    float rings = 0.5f + 0.5f * Mathf.Sin((v * 16f + warp * 2.2f) * Mathf.PI * 2f);
                    h = rings * 0.4f + n3 * 0.25f;
                    col = new Color(0.68f + rings * 0.28f, 0.52f + rings * 0.22f, 0.38f + rings * 0.14f, 1f);
                    break;
                }
                case PbrSurfaceKind.PolymerGrip:
                {
                    int gx = x % 8;
                    int gy = y % 8;
                    float knurl = ((gx + gy) == 7 || Mathf.Abs(gx - gy) == 1) ? 0.82f : 0.35f;
                    h = knurl * 0.8f + n3 * 0.2f;
                    float shade = 0.74f + knurl * 0.22f;
                    col = new Color(shade, shade, shade, 1f);
                    break;
                }
                case PbrSurfaceKind.SandbagFabric:
                {
                    float weave = (Mathf.Sin(x * 1.4f) * Mathf.Sin(y * 1.4f)) * 0.25f + 0.5f;
                    h = weave * 0.55f + n1 * 0.45f;
                    float lum = 0.78f + (h - 0.5f) * 0.24f;
                    col = new Color(lum * 1.03f, lum * 0.98f, lum * 0.86f, 1f);
                    break;
                }
                case PbrSurfaceKind.DesertRock:
                {
                    float strata = 0.5f + 0.5f * Mathf.Sin((v * 9f + n1 * 1.8f) * Mathf.PI * 2f);
                    h = strata * 0.45f + n2 * 0.40f + n3 * 0.15f;
                    float lum = 0.66f + (h - 0.5f) * 0.32f;
                    col = new Color(lum * 1.06f, lum * 0.96f, lum * 0.84f, 1f);
                    break;
                }
                case PbrSurfaceKind.BrushedGold:
                case PbrSurfaceKind.GunMetal:
                default:
                {
                    float brush = TileNoise(u * 4f, v * 48f, 48f, 71);
                    h = brush * 0.65f + n3 * 0.35f;
                    float lum = 0.80f + (brush - 0.5f) * 0.18f;
                    col = new Color(lum, lum, lum, 1f);
                    break;
                }
            }
        }

        private static Texture2D BuildNormalMapFromHeights(float[] h, int size, PbrSurfaceKind kind)
        {
            float strength = kind switch
            {
                PbrSurfaceKind.CorrugatedSteel => 3.6f,
                PbrSurfaceKind.DesertRock => 3.2f,
                PbrSurfaceKind.PolymerGrip => 2.8f,
                PbrSurfaceKind.Concrete => 2.2f,
                PbrSurfaceKind.DesertSand => 2.0f,
                PbrSurfaceKind.Asphalt => 2.2f,
                _ => 1.6f
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float dx = (h[y * size + xp] - h[y * size + xm]) * strength;
                    float dy = (h[yp * size + x] - h[ym * size + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static float TileNoise(float x, float y, float period, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            int p = Mathf.Max(1, Mathf.RoundToInt(period));
            int x0 = ((ix % p) + p) % p;
            int x1 = (x0 + 1) % p;
            int y0 = ((iy % p) + p) % p;
            int y1 = (y0 + 1) % p;

            float v00 = Hash2D(x0 + seed * 31, y0 + seed * 17);
            float v10 = Hash2D(x1 + seed * 31, y0 + seed * 17);
            float v01 = Hash2D(x0 + seed * 31, y1 + seed * 17);
            float v11 = Hash2D(x1 + seed * 31, y1 + seed * 17);

            return Mathf.Lerp(Mathf.Lerp(v00, v10, fx), Mathf.Lerp(v01, v11, fx), fy);
        }

        private static float Hash2D(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= n >> 16;
            return (n & 0xFFFF) / 65535f;
        }
    }
}
