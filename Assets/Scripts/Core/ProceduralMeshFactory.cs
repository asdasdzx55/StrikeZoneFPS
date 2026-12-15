using System.Collections.Generic;
using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Generates and caches smooth sculpted procedural meshes (beveled receivers, arched optic hoods,
    /// curved banana magazines, tapered stocks, Quonset hangar vaults, sandbags, rocks, and mountain horizon rings)
    /// to eliminate harsh primitive Cube blockiness across weapons and arenas.
    /// </summary>
    public static class ProceduralMeshFactory
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh GetChamferedBox()
        {
            const string key = "ChamferBox";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            // Octagonal beveled cross-sections stacked across depth for clean light-catching edges inside [-0.5..+0.5]^3
            Vector2[] loop =
            {
                new Vector2( 0.36f, -0.50f), new Vector2( 0.50f, -0.36f),
                new Vector2( 0.50f,  0.36f), new Vector2( 0.36f,  0.50f),
                new Vector2(-0.36f,  0.50f), new Vector2(-0.50f,  0.36f),
                new Vector2(-0.50f, -0.36f), new Vector2(-0.36f, -0.50f)
            };
            float[] xRings = { -0.50f, -0.40f, 0.40f, 0.50f };
            float[] rScale = { 0.80f, 1.00f, 1.00f, 0.80f };

            m = BuildLoftedRings("ChamferBoxMesh", xRings, rScale, loop);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetCurvedBananaMag()
        {
            const string key = "BananaMag";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            Vector2[] sec =
            {
                new Vector2( 0.015f, -0.008f), new Vector2( 0.015f,  0.008f),
                new Vector2(-0.015f,  0.008f), new Vector2(-0.015f, -0.008f)
            };

            const int segs = 7;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int ringVerts = sec.Length;

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float angle = t * 0.46f;
                Vector3 center = new Vector3(Mathf.Sin(angle) * 0.042f, -t * 0.105f, 0f);
                Quaternion rot = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg * 1.15f);
                for (int j = 0; j < ringVerts; j++)
                {
                    Vector3 local = new Vector3(sec[j].x, 0f, sec[j].y);
                    verts.Add(center + rot * local);
                    uvs.Add(new Vector2(j / (float)ringVerts, t));
                }
            }

            for (int i = 0; i < segs; i++)
            {
                int r0 = i * ringVerts;
                int r1 = (i + 1) * ringVerts;
                for (int j = 0; j < ringVerts; j++)
                {
                    int jn = (j + 1) % ringVerts;
                    AddOutwardQuad(verts, tris, r0 + j, r0 + jn, r1 + jn, r1 + j, verts[r0 + j] - new Vector3(0f, verts[r0 + j].y, 0f));
                }
            }
            // Cap bottom baseplate
            int lastBase = segs * ringVerts;
            int capIdx = verts.Count;
            verts.Add(verts[lastBase] * 0.25f + verts[lastBase + 1] * 0.25f + verts[lastBase + 2] * 0.25f + verts[lastBase + 3] * 0.25f - Vector3.up * 0.003f);
            uvs.Add(new Vector2(0.5f, 1f));
            for (int j = 0; j < ringVerts; j++)
            {
                int jn = (j + 1) % ringVerts;
                AddOutwardTri(verts, tris, lastBase + j, lastBase + jn, capIdx, Vector3.down);
            }

            m = FinalizeMesh("CurvedBananaMagMesh", verts, uvs, tris);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetTaperedStock()
        {
            const string key = "TaperedStock";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            // Runs along -X from wrist (0,0,0) back to butt (-0.15, -0.025, 0)
            Vector2[] loop =
            {
                new Vector2( 0.34f, -0.50f), new Vector2( 0.50f, -0.25f),
                new Vector2( 0.50f,  0.30f), new Vector2( 0.25f,  0.50f),
                new Vector2(-0.25f,  0.50f), new Vector2(-0.50f,  0.30f),
                new Vector2(-0.50f, -0.25f), new Vector2(-0.34f, -0.50f)
            };
            float[] xs = { 0.00f, -0.04f, -0.10f, -0.155f, -0.165f };
            float[] ys = { 0.00f, -0.004f, -0.012f, -0.020f, -0.022f };
            float[] ws = { 0.020f, 0.021f, 0.023f, 0.024f, 0.022f };
            float[] hs = { 0.024f, 0.030f, 0.042f, 0.056f, 0.052f };

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int k = loop.Length;
            for (int i = 0; i < xs.Length; i++)
            {
                for (int j = 0; j < k; j++)
                {
                    verts.Add(new Vector3(xs[i], ys[i] + loop[j].y * hs[i], loop[j].x * ws[i]));
                    uvs.Add(new Vector2(i / (float)(xs.Length - 1), j / (float)k));
                }
            }
            for (int i = 0; i < xs.Length - 1; i++)
            {
                int r0 = i * k;
                int r1 = (i + 1) * k;
                Vector3 ringCenter = new Vector3(xs[i], ys[i], 0f);
                for (int j = 0; j < k; j++)
                {
                    int jn = (j + 1) % k;
                    Vector3 outHint = (verts[r0 + j] - ringCenter);
                    outHint.x = 0f;
                    AddOutwardQuad(verts, tris, r0 + j, r0 + jn, r1 + jn, r1 + j, outHint);
                }
            }
            // Butt cap
            int lastRing = (xs.Length - 1) * k;
            int endCap = verts.Count;
            verts.Add(new Vector3(xs[xs.Length - 1], ys[ys.Length - 1], 0f));
            uvs.Add(new Vector2(1f, 0.5f));
            for (int j = 0; j < k; j++)
                AddOutwardTri(verts, tris, lastRing + j, lastRing + (j + 1) % k, endCap, Vector3.left);

            m = FinalizeMesh("TaperedStockMesh", verts, uvs, tris);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetHoloHoodArch()
        {
            const string key = "HoloHoodArch";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            // Arched curved U-hood along X-axis (window looking along X), height ~0.022, width ~0.026
            const int arcSegs = 12;
            float halfLen = 0.022f;
            float rOuter = 0.0145f;
            float rInner = 0.0112f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 4 points per angle step: frontOuter, backOuter, backInner, frontInner
            for (int i = 0; i <= arcSegs; i++)
            {
                float t = i / (float)arcSegs;
                float ang = Mathf.Lerp(-0.18f, Mathf.PI + 0.18f, t);
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                verts.Add(new Vector3(-halfLen, s * rOuter, c * rOuter)); // +0
                verts.Add(new Vector3( halfLen, s * rOuter, c * rOuter)); // +1
                verts.Add(new Vector3( halfLen, s * rInner, c * rInner)); // +2
                verts.Add(new Vector3(-halfLen, s * rInner, c * rInner)); // +3
                for (int q = 0; q < 4; q++) uvs.Add(new Vector2(t, q * 0.25f));
            }

            for (int i = 0; i < arcSegs; i++)
            {
                int a = i * 4;
                int b = (i + 1) * 4;
                Vector3 radDir = new Vector3(0f, verts[a].y, verts[a].z).normalized;
                AddOutwardQuad(verts, tris, a + 0, b + 0, b + 1, a + 1, radDir);      // Outer arc
                AddOutwardQuad(verts, tris, a + 2, b + 2, b + 3, a + 3, -radDir);     // Inner arc
                AddOutwardQuad(verts, tris, a + 1, b + 1, b + 2, a + 2, Vector3.right); // Front rim
                AddOutwardQuad(verts, tris, a + 3, b + 3, b + 0, a + 0, Vector3.left);  // Rear rim
            }

            m = FinalizeMesh("HoloHoodArchMesh", verts, uvs, tris);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetTorusRing(float majorRadius = 0.011f, float tubeRadius = 0.0022f)
        {
            string key = $"Torus_{majorRadius:F4}_{tubeRadius:F4}";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            const int maj = 18;
            const int min = 8;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= maj; i++)
            {
                float u = i / (float)maj;
                float phi = u * Mathf.PI * 2f;
                Vector3 ringCenter = new Vector3(0f, Mathf.Sin(phi) * majorRadius, Mathf.Cos(phi) * majorRadius);
                Vector3 radDir = ringCenter.normalized;
                for (int j = 0; j <= min; j++)
                {
                    float v = j / (float)min;
                    float theta = v * Mathf.PI * 2f;
                    Vector3 pos = ringCenter + radDir * (Mathf.Cos(theta) * tubeRadius) + Vector3.right * (Mathf.Sin(theta) * tubeRadius);
                    verts.Add(pos);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = min + 1;
            for (int i = 0; i < maj; i++)
            {
                for (int j = 0; j < min; j++)
                {
                    int i0 = i * stride + j;
                    int i1 = (i + 1) * stride + j;
                    Vector3 center = new Vector3(0f, verts[i0].y, verts[i0].z);
                    Vector3 outDir = (verts[i0] - center * 0.85f).normalized;
                    AddOutwardQuad(verts, tris, i0, i1, i1 + 1, i0 + 1, outDir);
                }
            }

            m = FinalizeMesh("TorusRingMesh", verts, uvs, tris);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetQuonsetArchRoof(float width = 21f, float archHeight = 3.2f, float length = 25f)
        {
            string key = $"Quonset_{width:F1}_{archHeight:F1}_{length:F1}";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            const int segs = 14;
            float halfW = width * 0.5f;
            float halfL = length * 0.5f;
            float thick = 0.42f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float ang = Mathf.Lerp(Mathf.PI, 0f, t);
                float x = Mathf.Cos(ang) * halfW;
                float y = Mathf.Sin(ang) * archHeight;
                float xIn = Mathf.Cos(ang) * (halfW - thick);
                float yIn = Mathf.Sin(ang) * (archHeight - thick * 0.85f);

                verts.Add(new Vector3(x, y, -halfL));     // +0 South Outer
                verts.Add(new Vector3(x, y,  halfL));     // +1 North Outer
                verts.Add(new Vector3(xIn, yIn,  halfL)); // +2 North Inner
                verts.Add(new Vector3(xIn, yIn, -halfL)); // +3 South Inner

                uvs.Add(new Vector2(t * 4f, 0f));
                uvs.Add(new Vector2(t * 4f, 4f));
                uvs.Add(new Vector2(t * 4f, 4f));
                uvs.Add(new Vector2(t * 4f, 0f));
            }

            for (int i = 0; i < segs; i++)
            {
                int a = i * 4;
                int b = (i + 1) * 4;
                Vector3 upRad = new Vector3(verts[a].x, verts[a].y + 1f, 0f).normalized;
                AddOutwardQuad(verts, tris, a + 0, b + 0, b + 1, a + 1, upRad);
                AddOutwardQuad(verts, tris, a + 2, b + 2, b + 3, a + 3, -upRad);
                AddOutwardQuad(verts, tris, a + 1, b + 1, b + 2, a + 2, Vector3.forward);
                AddOutwardQuad(verts, tris, a + 3, b + 3, b + 0, a + 0, Vector3.back);
            }

            m = FinalizeMesh("QuonsetArchMesh", verts, uvs, tris);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetSandbagPillow()
        {
            const string key = "SandbagPillow";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            float[] xs = { -0.50f, -0.35f, 0.0f, 0.35f, 0.50f };
            float[] scales = { 0.55f, 0.96f, 1.04f, 0.96f, 0.55f };
            Vector2[] loop =
            {
                new Vector2( 0.42f, -0.45f), new Vector2( 0.52f,  0.00f),
                new Vector2( 0.38f,  0.46f), new Vector2(-0.38f,  0.46f),
                new Vector2(-0.52f,  0.00f), new Vector2(-0.42f, -0.45f)
            };
            m = BuildLoftedRings("SandbagPillowMesh", xs, scales, loop);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetBoulderMesh(int seed = 0)
        {
            string key = $"Boulder_{seed}";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            // Subdivided icosahedral/lat-lon displaced smooth rock
            const int lat = 6;
            const int lon = 10;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= lat; i++)
            {
                float v = i / (float)lat;
                float phi = v * Mathf.PI;
                for (int j = 0; j <= lon; j++)
                {
                    float u = j / (float)lon;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi) * 0.72f,
                        Mathf.Sin(phi) * Mathf.Sin(theta));

                    float w = 1f
                        + 0.22f * Mathf.Sin((n.x * 3.1f + n.z * 2.4f) + seed * 1.7f)
                        + 0.14f * Mathf.Cos((n.y * 4.2f - n.x * 2.9f) + seed * 3.1f);
                    Vector3 p = n * (0.5f * w);
                    if (p.y < -0.26f) p.y = -0.26f; // Flatten base nicely onto terrain
                    verts.Add(p);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = lon + 1;
            for (int i = 0; i < lat; i++)
            {
                for (int j = 0; j < lon; j++)
                {
                    int i0 = i * stride + j;
                    int i1 = (i + 1) * stride + j;
                    AddOutwardQuad(verts, tris, i0, i0 + 1, i1 + 1, i1, verts[i0]);
                }
            }

            m = FinalizeMesh($"BoulderMesh_{seed}", verts, uvs, tris);
            Cache[key] = m;
            return m;
        }

        public static Mesh GetMountainHorizonRing(float innerR = 148f, float ridgeR = 215f, float outerR = 300f, float maxPeak = 44f, int seed = 11)
        {
            string key = $"Mountains_{innerR:F0}_{maxPeak:F0}_{seed}";
            if (Cache.TryGetValue(key, out Mesh m)) return m;

            const int segs = 72;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 4 concentric rings: inner flat skirt, foot, jagged high ridge, outer falloff
            float[] radii = { innerR, (innerR + ridgeR) * 0.52f, ridgeR, outerR };
            for (int r = 0; r < radii.Length; r++)
            {
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float h = 0f;
                    if (r == 1 || r == 2)
                    {
                        float wave = 0.55f
                            + 0.30f * Mathf.Sin(ang * 5f + seed)
                            + 0.22f * Mathf.Cos(ang * 11f - seed * 0.7f)
                            + 0.14f * Mathf.Sin(ang * 23f + seed * 1.9f);
                        h = Mathf.Max(4f, wave * maxPeak * (r == 1 ? 0.42f : 1.0f));
                    }
                    else if (r == 0)
                    {
                        h = -0.6f;
                    }
                    else
                    {
                        h = -2.0f;
                    }
                    verts.Add(new Vector3(Mathf.Cos(ang) * radii[r], h, Mathf.Sin(ang) * radii[r]));
                    uvs.Add(new Vector2(u * 12f, r / 3f));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < radii.Length - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = (r + 1) * stride + s;
                    AddOutwardQuad(verts, tris, i0, i0 + 1, i1 + 1, i1, Vector3.up);
                }
            }

            m = FinalizeMesh("MountainHorizonMesh", verts, uvs, tris);
            Cache[key] = m;
            return m;
        }

        private static Mesh BuildLoftedRings(string name, float[] xs, float[] rScale, Vector2[] loop)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int k = loop.Length;

            for (int i = 0; i < xs.Length; i++)
            {
                for (int j = 0; j < k; j++)
                {
                    verts.Add(new Vector3(xs[i], loop[j].y * rScale[i], loop[j].x * rScale[i]));
                    uvs.Add(new Vector2(i / (float)(xs.Length - 1), j / (float)k));
                }
            }

            for (int i = 0; i < xs.Length - 1; i++)
            {
                int r0 = i * k;
                int r1 = (i + 1) * k;
                for (int j = 0; j < k; j++)
                {
                    int jn = (j + 1) % k;
                    Vector3 outDir = new Vector3(0f, verts[r0 + j].y, verts[r0 + j].z);
                    AddOutwardQuad(verts, tris, r0 + j, r0 + jn, r1 + jn, r1 + j, outDir);
                }
            }

            // Cap start (-X) & end (+X)
            int c0 = verts.Count;
            verts.Add(new Vector3(xs[0], 0f, 0f));
            uvs.Add(new Vector2(0f, 0.5f));
            int c1 = verts.Count;
            verts.Add(new Vector3(xs[xs.Length - 1], 0f, 0f));
            uvs.Add(new Vector2(1f, 0.5f));

            int endRing = (xs.Length - 1) * k;
            for (int j = 0; j < k; j++)
            {
                int jn = (j + 1) % k;
                AddOutwardTri(verts, tris, j, jn, c0, Vector3.left);
                AddOutwardTri(verts, tris, endRing + j, endRing + jn, c1, Vector3.right);
            }

            return FinalizeMesh(name, verts, uvs, tris);
        }

        private static void AddOutwardQuad(List<Vector3> verts, List<int> tris, int a, int b, int c, int d, Vector3 outHint)
        {
            AddOutwardTri(verts, tris, a, b, c, outHint);
            AddOutwardTri(verts, tris, a, c, d, outHint);
        }

        private static void AddOutwardTri(List<Vector3> verts, List<int> tris, int a, int b, int c, Vector3 outHint)
        {
            Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(n, outHint) >= 0f)
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
            }
            else
            {
                tris.Add(a); tris.Add(c); tris.Add(b);
            }
        }

        private static Mesh FinalizeMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
