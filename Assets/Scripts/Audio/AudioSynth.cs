using UnityEngine;

namespace StrikeZone
{
    /// <summary>
    /// Runtime PCM audio synthesizer with 5 ms fade-in/out envelopes so zero clicks occur.
    /// </summary>
    public static class AudioSynth
    {
        private const int SampleRate = 44100;

        public static AudioClip CreateBlip(float startHz = 880f, float endHz = 1320f, float duration = 0.09f)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Envelope(i, count) * Mathf.Exp(-3.5f * t);
                data[i] = Mathf.Sin(phase) * env * 0.45f;
            }
            return BuildClip("SynthBlip", data);
        }

        public static AudioClip CreateHeadshotDink()
        {
            float duration = 0.14f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                p1 += (2f * Mathf.PI * 2450f) / SampleRate;
                p2 += (2f * Mathf.PI * 3680f) / SampleRate;
                float env = Envelope(i, count) * Mathf.Exp(-14f * t);
                data[i] = (Mathf.Sin(p1) * 0.6f + Mathf.Sin(p2) * 0.4f) * env * 0.55f;
            }
            return BuildClip("SynthHeadshotDink", data);
        }

        public static AudioClip CreateHitmarker()
        {
            float duration = 0.045f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                p += (2f * Mathf.PI * 1450f) / SampleRate;
                float env = Envelope(i, count) * (1f - t);
                data[i] = Mathf.Sin(p) * env * 0.4f;
            }
            return BuildClip("SynthHitmarker", data);
        }

        public static AudioClip CreateKnifeSlash(bool heavy)
        {
            float duration = heavy ? 0.20f : 0.14f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(heavy ? 77 : 42);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = Mathf.Lerp(heavy ? 0.35f : 0.45f, 0.08f, t);
                lp = lp + cutoff * (white - lp);
                float env = Envelope(i, count) * Mathf.Sin(t * Mathf.PI);
                data[i] = lp * env * 0.5f;
            }
            return BuildClip("SynthKnifeSlash", data);
        }

        public static AudioClip CreateReloadClick()
        {
            float duration = 0.24f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                p1 += (2f * Mathf.PI * 520f) / SampleRate;
                p2 += (2f * Mathf.PI * 1320f) / SampleRate;
                float pulse1 = Mathf.Exp(-35f * t);
                float pulse2 = t > 0.55f ? Mathf.Exp(-38f * (t - 0.55f)) : 0f;
                data[i] = (Mathf.Sin(p1) * pulse1 + Mathf.Sin(p2) * pulse2) * Envelope(i, count) * 0.52f;
            }
            return BuildClip("SynthReload", data);
        }

        public static AudioClip CreateDryFireClick()
        {
            float duration = 0.055f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                p1 += (2f * Mathf.PI * 1850f) / SampleRate;
                p2 += (2f * Mathf.PI * 3100f) / SampleRate;
                float env = Envelope(i, count) * Mathf.Exp(-45f * t);
                data[i] = (Mathf.Sin(p1) * 0.65f + Mathf.Sin(p2) * 0.35f) * env * 0.55f;
            }
            return BuildClip("SynthDryFire", data);
        }

        public static AudioClip CreateBodyHitThump()
        {
            float duration = 0.14f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(150f, 52f, t);
                p += (2f * Mathf.PI * freq) / SampleRate;
                float env = Envelope(i, count) * Mathf.Exp(-14f * t);
                data[i] = Mathf.Sin(p) * env * 0.65f;
            }
            return BuildClip("SynthBodyHit", data);
        }

        public static AudioClip CreateZombieGrowl(int variant = 0)
        {
            float duration = variant == 0 ? 0.62f : 0.78f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(101 + variant * 37);
            float p = 0f, pSub = 0f, lp = 0f;
            float baseHz = variant == 0 ? 112f : 86f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float wobble = Mathf.Sin(t * 26f) * 9f;
                float freq = Mathf.Lerp(baseHz, baseHz * 0.58f, t) + wobble;
                p += (2f * Mathf.PI * freq) / SampleRate;
                pSub += (2f * Mathf.PI * freq * 0.5f) / SampleRate;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.16f * (grit - lp);
                float rasp = Mathf.Sign(Mathf.Sin(p)) * 0.35f + Mathf.Sin(p) * 0.35f + Mathf.Sin(pSub) * 0.3f;
                float formant = 0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 3f);
                float env = Envelope(i, count) * Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Clamp((rasp * 0.58f + lp * 0.42f) * formant * env * 0.72f, -0.95f, 0.95f);
            }
            return BuildClip($"SynthZombieGrowl_{variant}", data);
        }

        public static AudioClip CreateBossZombieRoar()
        {
            float duration = 1.05f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(404);
            float p = 0f, pSub = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(78f, 38f, t) + Mathf.Sin(t * 34f) * 6f;
                p += (2f * Mathf.PI * freq) / SampleRate;
                pSub += (2f * Mathf.PI * freq * 0.5f) / SampleRate;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.14f * (grit - lp);
                float raw = (float)System.Math.Tanh(Mathf.Sin(p) * 2.4f) * 0.5f + Mathf.Sin(pSub) * 0.4f + lp * 0.45f;
                float env = Envelope(i, count) * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.7f);
                data[i] = Mathf.Clamp(raw * env * 0.85f, -0.95f, 0.95f);
            }
            return BuildClip("SynthBossZombieRoar", data);
        }

        public static AudioClip CreateZombieAttackBite()
        {
            float duration = 0.34f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(313);
            float p = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(210f, 75f, t);
                p += (2f * Mathf.PI * freq) / SampleRate;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.28f * (grit - lp);
                float snap = t < 0.22f ? Mathf.Exp(-24f * t) * 0.4f : 0f;
                float env = Envelope(i, count) * Mathf.Exp(-3.2f * t);
                data[i] = Mathf.Clamp(((float)System.Math.Tanh(Mathf.Sin(p) * 2f) * 0.5f + lp * 0.55f + snap) * env * 0.78f, -0.95f, 0.95f);
            }
            return BuildClip("SynthZombieAttack", data);
        }

        public static AudioClip CreateZombieDeathGroan()
        {
            float duration = 0.75f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(515);
            float p = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(135f, 44f, t);
                p += (2f * Mathf.PI * freq) / SampleRate;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.12f * (grit - lp);
                float env = Envelope(i, count) * Mathf.Exp(-2.4f * t);
                data[i] = Mathf.Clamp((Mathf.Sin(p) * 0.5f + lp * 0.5f) * env * 0.75f, -0.95f, 0.95f);
            }
            return BuildClip("SynthZombieDeath", data);
        }

        public static AudioClip CreateMilestoneSting(bool victory)
        {
            if (victory)
            {
                // Epic 2.9s triumphant brass/chime Victory Fanfare!
                float totalDur = 2.95f;
                int totalSamples = Mathf.CeilToInt(SampleRate * totalDur);
                float[] data = new float[totalSamples];

                // Timpani opening punch
                for (int j = 0; j < Mathf.Min(totalSamples, (int)(0.42f * SampleRate)); j++)
                {
                    float t = (float)j / SampleRate;
                    float f = Mathf.Lerp(145f, 52f, Mathf.Clamp01(t * 4.5f));
                    data[j] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-7.5f * t) * 0.42f;
                }

                // Rising heroic brass fanfare motif: C4 -> E4 -> G4 -> C5 -> triumphant hold
                (float start, float dur, float hz, float amp)[] motif = {
                    (0.04f, 0.22f, 261.63f, 0.28f),
                    (0.24f, 0.22f, 329.63f, 0.30f),
                    (0.44f, 0.22f, 392.00f, 0.32f),
                    (0.66f, 0.40f, 523.25f, 0.38f),
                    (1.02f, 1.85f, 523.25f, 0.24f), // C5
                    (1.02f, 1.85f, 659.25f, 0.22f), // E5
                    (1.02f, 1.85f, 783.99f, 0.22f), // G5
                    (1.02f, 1.85f, 1046.5f, 0.16f), // C6 shimmer
                    (1.02f, 1.85f, 261.63f, 0.22f), // bass C4
                };
                foreach (var n in motif)
                {
                    int s0 = Mathf.FloorToInt(n.start * SampleRate);
                    int len = Mathf.CeilToInt(n.dur * SampleRate);
                    float ph = 0f;
                    for (int j = 0; j < len && s0 + j < totalSamples; j++)
                    {
                        float t = (float)j / len;
                        ph += 2f * Mathf.PI * n.hz / SampleRate;
                        float att = Mathf.Clamp01(j / (0.025f * SampleRate));
                        float dec = n.dur > 0.6f ? Mathf.Exp(-1.6f * t) : Mathf.Exp(-2.8f * t);
                        float brass = Mathf.Sin(ph) * 0.55f + Mathf.Sin(ph * 2f) * 0.26f + Mathf.Sin(ph * 3f) * 0.12f;
                        data[s0 + j] += brass * att * dec * n.amp;
                    }
                }
                for (int i = 0; i < totalSamples; i++) data[i] = Mathf.Clamp(data[i] * 1.15f, -0.95f, 0.95f);
                return BuildClip("SynthVictoryFanfare", data);
            }
            else
            {
                // Unmistakable 2.8s dramatic low minor Defeat Sting!
                float totalDur = 2.85f;
                int totalSamples = Mathf.CeilToInt(SampleRate * totalDur);
                float[] data = new float[totalSamples];

                // Heavy low somber sub thud
                for (int j = 0; j < Mathf.Min(totalSamples, (int)(0.75f * SampleRate)); j++)
                {
                    float t = (float)j / SampleRate;
                    float f = Mathf.Lerp(95f, 36f, Mathf.Clamp01(t * 2.2f));
                    data[j] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-3.8f * t) * 0.45f;
                }

                // Descending minor horn phrase: D4 -> C4 -> Bb3 -> A3 -> dark D minor chord
                (float start, float dur, float hz, float amp)[] motif = {
                    (0.05f, 0.46f, 293.66f, 0.30f), // D4
                    (0.46f, 0.46f, 261.63f, 0.30f), // C4
                    (0.88f, 0.48f, 233.08f, 0.32f), // Bb3
                    (1.30f, 1.48f, 220.00f, 0.34f), // A3
                    (1.30f, 1.48f, 146.83f, 0.28f), // D3
                    (1.30f, 1.48f, 174.61f, 0.24f), // F3
                    (1.30f, 1.48f, 73.42f,  0.26f), // deep D2 drone
                };
                foreach (var n in motif)
                {
                    int s0 = Mathf.FloorToInt(n.start * SampleRate);
                    int len = Mathf.CeilToInt(n.dur * SampleRate);
                    float ph = 0f;
                    for (int j = 0; j < len && s0 + j < totalSamples; j++)
                    {
                        float t = (float)j / len;
                        ph += 2f * Mathf.PI * n.hz / SampleRate;
                        float att = Mathf.Clamp01(j / (0.045f * SampleRate));
                        float dec = n.dur > 0.8f ? Mathf.Exp(-1.55f * t) : Mathf.Exp(-2.2f * t);
                        float horn = Mathf.Sin(ph) * 0.62f + Mathf.Sin(ph * 2f) * 0.22f + Mathf.Sin(ph * 3f) * 0.08f;
                        data[s0 + j] += horn * att * dec * n.amp;
                    }
                }
                for (int i = 0; i < totalSamples; i++) data[i] = Mathf.Clamp(data[i] * 1.15f, -0.95f, 0.95f);
                return BuildClip("SynthDefeatSting", data);
            }
        }

        public static AudioClip CreateAmbientDepotLoop()
        {
            float duration = 5.0f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(101);
            float brown = 0f;
            float humPhase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.992f + white * 0.025f, -0.5f, 0.5f);
                humPhase += (2f * Mathf.PI * 58f) / SampleRate;
                float swell = 0.7f + 0.3f * Mathf.Sin(t * 2f * Mathf.PI * 2f);
                float env = Envelope(i, count);
                data[i] = (brown * 0.45f + Mathf.Sin(humPhase) * 0.04f) * swell * env * 0.35f;
            }
            return BuildClip("SynthAmbientDepot", data);
        }

        public static AudioClip CreateUiClick()
        {
            float duration = 0.025f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(2026);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.3f * (white - lp);
                data[i] = lp * Envelope(i, count) * (1f - t) * 0.4f;
            }
            return BuildClip("SynthUiClick", data);
        }

        public static AudioClip CreateGrenadeThrow()
        {
            float duration = 0.16f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(77);
            float lp = 0f, p = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                p += (2f * Mathf.PI * 1950f) / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.22f * (white - lp);
                float pin = t < 0.25f ? Mathf.Sin(p) * Mathf.Exp(-32f * t) * 0.45f : 0f;
                float whoosh = lp * Mathf.Sin(t * Mathf.PI) * 0.5f;
                data[i] = (pin + whoosh) * Envelope(i, count);
            }
            return BuildClip("SynthGrenadeThrow", data);
        }

        public static AudioClip CreateExplosionBoom()
        {
            float duration = 0.88f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(909);
            float lp = 0f, p = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(95f, 28f, t);
                p += (2f * Mathf.PI * freq) / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.16f * (white - lp);
                float sub = Mathf.Sin(p) * Mathf.Exp(-4.2f * t) * 0.7f;
                float blast = lp * Mathf.Exp(-3.4f * t) * 0.85f;
                data[i] = Mathf.Clamp((sub + blast) * Envelope(i, count), -0.95f, 0.95f);
            }
            return BuildClip("SynthExplosionBoom", data);
        }

        public static AudioClip CreateShotgunBlast()
        {
            float duration = 0.62f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(1201);
            float lp = 0f, pSub = 0f, pRack = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = t * duration;
                float subFreq = Mathf.Lerp(155f, 38f, Mathf.Min(1f, t * 2.5f));
                pSub += (2f * Mathf.PI * subFreq) / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.32f * (white - lp);

                float blast = (Mathf.Sin(pSub) * 0.65f + white * 0.55f + lp * 0.65f) * Mathf.Exp(-9.5f * sec);
                // Crisp metallic pump-action rack ("chk-chk") around 0.34s and 0.44s
                pRack += (2f * Mathf.PI * (sec > 0.41f ? 1950f : 1420f)) / SampleRate;
                float rackA = sec > 0.32f && sec < 0.39f ? Mathf.Exp(-42f * (sec - 0.32f)) * 0.34f : 0f;
                float rackB = sec > 0.41f && sec < 0.50f ? Mathf.Exp(-42f * (sec - 0.41f)) * 0.36f : 0f;
                float rack = (Mathf.Sin(pRack) * 0.6f + white * 0.4f) * (rackA + rackB);

                data[i] = Mathf.Clamp((blast + rack) * Envelope(i, count), -0.95f, 0.95f);
            }
            return BuildClip("SynthShotgunBlast", data);
        }

        public static AudioClip CreateWeaponProfileShot(string weaponId)
        {
            float duration;
            float basePitch;
            float crackStrength;
            float subDecay;
            int seed;

            switch (weaponId)
            {
                case "ak_heavy":
                    duration = 0.24f; basePitch = 148f; crackStrength = 0.72f; subDecay = 16f; seed = 762;
                    break;
                case "smg_mp":
                    duration = 0.11f; basePitch = 210f; crackStrength = 0.34f; subDecay = 34f; seed = 919;
                    break;
                case "awp_sniper":
                    duration = 0.68f; basePitch = 135f; crackStrength = 0.92f; subDecay = 5.5f; seed = 338;
                    break;
                case "deagle_gold":
                    duration = 0.32f; basePitch = 175f; crackStrength = 0.85f; subDecay = 11f; seed = 500;
                    break;
                case "m1911":
                    duration = 0.16f; basePitch = 225f; crackStrength = 0.65f; subDecay = 24f; seed = 450;
                    break;
                case "glock18_auto":
                    duration = 0.12f; basePitch = 255f; crackStrength = 0.60f; subDecay = 30f; seed = 618;
                    break;
                case "nf8_tactical":
                    duration = 0.18f; basePitch = 205f; crackStrength = 0.80f; subDecay = 21f; seed = 808;
                    break;
                case "m249_lmg":
                    duration = 0.25f; basePitch = 138f; crackStrength = 0.88f; subDecay = 14f; seed = 249;
                    break;
                case "hybrid_sniper_ar":
                    duration = 0.21f; basePitch = 165f; crackStrength = 0.84f; subDecay = 17f; seed = 909;
                    break;
                case "minigun_500":
                    duration = 0.14f; basePitch = 118f; crackStrength = 0.90f; subDecay = 22f; seed = 134;
                    break;
                case "barrett_m82_50":
                    duration = 0.82f; basePitch = 96f; crackStrength = 1.0f; subDecay = 4.2f; seed = 505;
                    break;
                case "plasma_laser_x":
                    // Clean harmonic sci-fi laser zap sweep!
                    {
                        int lc = Mathf.CeilToInt(SampleRate * 0.16f);
                        float[] lData = new float[lc];
                        float ph = 0f;
                        for (int i = 0; i < lc; i++)
                        {
                            float lt = (float)i / lc;
                            float secL = lt * 0.16f;
                            float freq = Mathf.Lerp(1850f, 340f, Mathf.Pow(lt, 0.55f));
                            ph += (2f * Mathf.PI * freq) / SampleRate;
                            float env = Mathf.Exp(-14f * secL) * Mathf.Clamp01(secL / 0.003f);
                            lData[i] = Mathf.Clamp((Mathf.Sin(ph) * 0.65f + Mathf.Sin(ph * 2f) * 0.25f) * env * 0.92f, -1f, 1f);
                        }
                        AudioClip lClip = AudioClip.Create("LaserZap_plasma_laser_x", lc, 1, SampleRate, false);
                        lClip.SetData(lData, 0);
                        return lClip;
                    }
                default: // hk416 tactical
                    duration = 0.20f; basePitch = 185f; crackStrength = 0.78f; subDecay = 19f; seed = 556;
                    break;
            }

            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(seed);
            float lp = 0f, pSub = 0f;
            float cutoff = weaponId == "smg_mp" ? 0.14f : (weaponId == "awp_sniper" ? 0.48f : 0.38f);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float sec = t * duration;
                float subFreq = Mathf.Lerp(basePitch, basePitch * 0.28f, Mathf.Min(1f, t * 2.8f));
                pSub += (2f * Mathf.PI * subFreq) / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + cutoff * (white - lp);

                float snap = sec < 0.018f ? white * crackStrength * Mathf.Exp(-140f * sec) : 0f;
                float body = (Mathf.Sin(pSub) * 0.58f + lp * 0.72f) * Mathf.Exp(-subDecay * sec);
                float tail = weaponId == "awp_sniper" ? lp * 0.38f * Mathf.Exp(-3.4f * sec) : lp * 0.18f * Mathf.Exp(-8f * sec);

                // Subtle bolt clack on suppressed SMG
                float mech = (weaponId == "smg_mp" && sec > 0.03f && sec < 0.06f)
                    ? white * 0.25f * Mathf.Exp(-95f * (sec - 0.03f))
                    : 0f;

                data[i] = Mathf.Clamp((snap + body + tail + mech) * Envelope(i, count) * 0.92f, -0.95f, 0.95f);
            }
            return BuildClip($"SynthShot_{weaponId}", data);
        }

        public static AudioClip CreateReloadRack()
        {
            float duration = 0.22f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(808);
            float p1 = 0f, p2 = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                p1 += (2f * Mathf.PI * 1650f) / SampleRate;
                p2 += (2f * Mathf.PI * 2450f) / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.38f * (white - lp);
                float clackA = sec < 0.06f ? Mathf.Exp(-58f * sec) * 0.55f : 0f;
                float clackB = sec >= 0.09f ? Mathf.Exp(-50f * (sec - 0.09f)) * 0.65f : 0f;
                float tone = Mathf.Sin(p1) * 0.45f + Mathf.Sin(p2) * 0.30f + lp * 0.35f;
                data[i] = Mathf.Clamp(tone * (clackA + clackB) * Envelope(i, count), -0.9f, 0.9f);
            }
            return BuildClip("SynthReloadRack", data);
        }

        public static AudioClip CreateFootstepClip()
        {
            float duration = 0.09f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(303);
            float lp = 0f, p = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                p += (2f * Mathf.PI * Mathf.Lerp(115f, 52f, t)) / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.12f * (white - lp);
                float env = Envelope(i, count) * Mathf.Exp(-24f * t);
                data[i] = (Mathf.Sin(p) * 0.42f + lp * 0.58f) * env * 0.32f;
            }
            return BuildClip("SynthFootstep", data);
        }

        private static float Envelope(int i, int total)
        {
            int fadeSamples = Mathf.Min(Mathf.CeilToInt(SampleRate * 0.005f), total / 4);
            if (fadeSamples <= 0) return 1f;
            if (i < fadeSamples) return (float)i / fadeSamples;
            int rem = total - 1 - i;
            if (rem < fadeSamples) return (float)rem / fadeSamples;
            return 1f;
        }

        private static AudioClip BuildClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
