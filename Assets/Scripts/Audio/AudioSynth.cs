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

        public static AudioClip CreateZombieGrowl()
        {
            float duration = 0.28f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(101);
            float p = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(125f, 68f, t);
                p += (2f * Mathf.PI * freq) / SampleRate;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + 0.14f * (grit - lp);
                float env = Envelope(i, count) * Mathf.Sin(t * Mathf.PI);
                data[i] = (Mathf.Sin(p) * 0.55f + lp * 0.45f) * env * 0.65f;
            }
            return BuildClip("SynthZombieGrowl", data);
        }

        public static AudioClip CreateMilestoneSting(bool victory)
        {
            float[] notes = victory ? new[] { 523.25f, 659.25f, 783.99f } : new[] { 392.00f, 349.23f, 293.66f };
            float noteDur = 0.14f;
            float overlap = 0.02f;
            float totalDur = notes.Length * (noteDur - overlap) + overlap + 0.15f;
            int totalSamples = Mathf.CeilToInt(SampleRate * totalDur);
            float[] data = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                int startSample = Mathf.FloorToInt(n * (noteDur - overlap) * SampleRate);
                int len = Mathf.CeilToInt((noteDur + 0.12f) * SampleRate);
                float phase = 0f;
                for (int j = 0; j < len && (startSample + j) < totalSamples; j++)
                {
                    float t = (float)j / len;
                    phase += (2f * Mathf.PI * notes[n]) / SampleRate;
                    float env = Envelope(j, len) * Mathf.Exp(-2.2f * t);
                    float wave = Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.15f;
                    data[startSample + j] += wave * env * 0.35f;
                }
            }
            return BuildClip(victory ? "SynthWinSting" : "SynthLoseSting", data);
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
