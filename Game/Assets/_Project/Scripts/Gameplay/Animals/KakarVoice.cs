using UnityEngine;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>The bark: short, hoarse and loud, like a dog's. It is calculated here, so it needs no file and no licence.</summary>
    public sealed class KakarVoice : MonoBehaviour
    {
        private const int Rate = 24000;
        private const float SpeedOfSound = 343f;
        private AudioSource _source;
        private Transform _listener;

        public void Initialise(KakarBrain brain, Transform listener)
        {
            _listener = listener;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.dopplerLevel = 0f;
            _source.rolloffMode = AudioRolloffMode.Logarithmic;
            _source.minDistance = 9f;
            _source.maxDistance = 400f;
            _source.clip = Make();
            brain.Barked += Bark;
        }

        private void Bark()
        {
            _source.pitch = Random.Range(0.95f, 1.06f);
            _source.PlayDelayed(0.12f + Vector3.Distance(_listener.position, transform.position) / SpeedOfSound); // far barks arrive late
        }

        public static AudioClip Make()
        {
            float[] samples = Samples();
            AudioClip clip = AudioClip.Create("Bark", samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static float[] Samples()
        {
            var samples = new float[(int)(Rate * 0.75f)];
            var random = new System.Random(1907);
            float turn = 0f, b1 = 0f, b2 = 0f, c1 = 0f, c2 = 0f, peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate, hiss = (float)random.NextDouble() * 2f - 1f;
                float shape = Mathf.Min(1f, t / 0.012f) * Mathf.Exp(-Mathf.Max(0f, t - 0.07f) * 21f);
                // The voice jumps up and falls; roughness comes from an uneven throat.
                float tone = 250f + 210f * Mathf.Exp(-Mathf.Pow((t - 0.045f) / 0.055f, 2f)) + hiss * 60f;
                turn += tone / Rate;
                float saw = (turn - Mathf.Floor(turn)) * 2f - 1f;
                float throat = (saw * (0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 71f)) + hiss * 0.55f) * shape;
                float mouth = Ring(throat, 880f, 5f, ref b1, ref b2) + 0.6f * Ring(throat, 1750f, 6f, ref c1, ref c2);
                samples[i] = mouth + throat * 0.12f;
            }
            // The other side of the gorge answers softly.
            for (int i = samples.Length - 1; i >= 0; i--)
            {
                int early = i - (int)(Rate * 0.21f), late = i - (int)(Rate * 0.34f);
                if (early >= 0) samples[i] += samples[early] * 0.10f;
                if (late >= 0) samples[i] += samples[late] * 0.05f;
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            int fade = Rate / 20;
            for (int i = 0; i < samples.Length; i++) samples[i] *= 0.9f / Mathf.Max(peak, 0.001f) * Mathf.Min(1f, (samples.Length - 1 - i) / (float)fade);
            return samples;
        }

        /// <summary>A mouth-like resonance around one tone.</summary>
        private static float Ring(float input, float tone, float narrow, ref float low, ref float band)
        {
            float f = 2f * Mathf.Sin(Mathf.PI * tone / Rate);
            low += f * band;
            band += f * (input - low - band / narrow);
            return band;
        }
    }
}
