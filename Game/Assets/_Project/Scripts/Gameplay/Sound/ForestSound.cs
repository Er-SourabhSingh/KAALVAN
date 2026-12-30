using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using UnityEngine;

namespace Kaalvan.Gameplay.Sound
{
    /// <summary>Wind, insects and the stream. When a tigress is near, the insects stop: the player learns to fear quiet.</summary>
    public sealed class ForestSound : MonoBehaviour
    {
        private const float QuietIn = 5f, BackIn = 14f;

        private AudioSource _wind, _insects, _stream;
        private Land _land;
        private Transform _listener;
        private float _life = 1f;

        /// <summary>0 lets the forest sing, 1 makes it silent.</summary>
        public float Danger { get; set; }

        public void Initialise(SoundSet sounds, Land land, Transform listener)
        {
            _land = land;
            _listener = listener;
            _wind = Loop(gameObject, sounds.forestWind, 0.22f);
            _insects = Loop(gameObject, sounds.cicadas, 0f);
            _stream = Loop(new GameObject("Stream sound"), sounds.stream, 0.55f);
            _stream.spatialBlend = 0.9f;
            _stream.rolloffMode = AudioRolloffMode.Logarithmic;
            _stream.minDistance = 4f;
            _stream.maxDistance = 220f;
        }

        public static AudioSource Loop(GameObject on, AudioClip clip, float volume)
        {
            var source = on.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.dopplerLevel = 0f;
            source.time = Random.Range(0f, clip.length * 0.9f);
            source.Play();
            return source;
        }

        private void Update()
        {
            if (_land == null) return;
            _life = Mathf.MoveTowards(_life, 1f - Mathf.Clamp01(Danger), Time.deltaTime / (Danger > 0.5f ? QuietIn : BackIn));
            _insects.volume = 0.16f * _life * _life;
            // Gusts rise and fall over some ten seconds.
            _wind.volume = 0.12f + 0.20f * Mathf.PerlinNoise(Time.time * 0.09f, 3.7f);
            Vector3 ear = _listener.position, nearest = _stream.transform.position;
            float best = float.MaxValue;
            for (int i = 0; i < _land.Brook.Count; i += 2)
            {
                float d = (_land.Brook[i] - ear).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                nearest = _land.Brook[i];
            }
            _stream.transform.position = Vector3.MoveTowards(_stream.transform.position, nearest, best < 1e9f && _stream.transform.position == Vector3.zero ? 1e5f : 12f * Time.deltaTime);
        }
    }
}
