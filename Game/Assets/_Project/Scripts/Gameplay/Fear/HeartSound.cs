using UnityEngine;

namespace Kaalvan.Gameplay.Fear
{
    /// <summary>Plays one "lub-dub" for each heartbeat. The sound is calculated here, so it needs no file and no licence.</summary>
    public sealed class HeartSound : MonoBehaviour
    {
        private const int Rate = 24000;
        private AudioSource _source;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.clip = Make();
        }

        public void Beat(float volume)
        {
            if (volume > 0.01f) _source.PlayOneShot(_source.clip, volume);
        }

        public static AudioClip Make()
        {
            var samples = new float[(int)(Rate * 0.4f)];
            Thump(samples, 0f, 52f, 1f);
            Thump(samples, 0.16f, 66f, 0.7f);
            AudioClip clip = AudioClip.Create("Heart", samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>A short low knock. The tone falls a little; a second tone lets small phone speakers carry it.</summary>
        private static void Thump(float[] samples, float at, float tone, float strength)
        {
            int start = (int)(at * Rate);
            for (int i = start; i < samples.Length; i++)
            {
                float t = (i - start) / (float)Rate;
                float shape = Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * 26f);
                float turn = 2f * Mathf.PI * tone * (t - t * t * 1.2f);
                samples[i] += (Mathf.Sin(turn) * 0.75f + Mathf.Sin(turn * 3f) * 0.18f * Mathf.Exp(-t * 30f)) * shape * strength;
            }
        }
    }
}
