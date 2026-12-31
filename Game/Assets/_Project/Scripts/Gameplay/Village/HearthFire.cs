using UnityEngine;

namespace Kaalvan.Gameplay.Village
{
    /// <summary>Flames that lick up and a thin smoke. No light of its own: it burns by day.</summary>
    public sealed class HearthFire : MonoBehaviour
    {
        private ParticleSystem _flames, _smoke;
        private AudioSource _sound;

        private static readonly int Shine = Shader.PropertyToID("_HearthLight");
        private bool _room;

        public bool Burning { get; private set; }

        public void Initialise(Material flame, Material smoke)
        {
            _flames = Make("Flames", flame, 0.55f, 0.75f, new Color(1f, 1f, 1f, 0.9f), 0.16f, 0.34f, 0.10f, 26f, 0.85f);
            _smoke = Make("Thin smoke", smoke, 5.5f, 0.8f, new Color(0.62f, 0.63f, 0.66f, 0.13f), 0.06f, 0.3f, 1.3f, 6f, 0.25f);
            _sound = gameObject.AddComponent<AudioSource>();
            _sound.clip = Crackle();
            _sound.loop = true;
            _sound.spatialBlend = 1f;
            _sound.minDistance = 2f;
            _sound.maxDistance = 30f;
            _sound.volume = 0.6f;
        }

        /// <summary>The small fire in a house. It lights the room, and moves to the house whose door is open.</summary>
        public void InRoom(Vector3? place)
        {
            if (place == null)
            {
                if (!_room) return;
                _room = Burning = false;
                _flames.Stop();
                _smoke.Stop();
                _sound.Stop();
                Shader.SetGlobalVector(Shine, Vector4.zero);
                return;
            }
            transform.position = place.Value;
            if (_room) return;
            _room = true;
            _sound.maxDistance = 8f;
            _sound.volume = 0.35f;
            Light();
        }

        private void Update()
        {
            if (!_room) return;
            float t = Time.time, flicker = 0.82f + 0.36f * (Mathf.PerlinNoise(t * 3.1f, 0.4f) * 0.6f + Mathf.PerlinNoise(8.2f, t * 7.7f) * 0.4f);
            Vector3 p = transform.position + Vector3.up * 0.28f;
            Shader.SetGlobalVector(Shine, new Vector4(p.x, p.y, p.z, 2.6f * flicker));
        }

        private void OnDestroy() => Shader.SetGlobalVector(Shine, Vector4.zero);

        public void Light()
        {
            Burning = true;
            _flames.Play();
            _smoke.Play();
            _sound.Play();
        }

        private ParticleSystem Make(string name, Material material, float life, float speed, Color colour, float spread, float from, float to, float rate, float start)
        {
            var part = new GameObject(name);
            part.transform.SetParent(transform, false);
            part.transform.localPosition = Vector3.up * (name == "Flames" ? 0.06f : 0.5f);
            part.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var system = part.AddComponent<ParticleSystem>();
            system.Stop();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed * 1.2f);
            main.startSize = 1f;
            main.startColor = colour;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5f;
            shape.radius = spread;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, from, 1f, to));
            ParticleSystem.VelocityOverLifetimeModule wind = system.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0f, name == "Flames" ? 0.1f : 0.55f);
            wind.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            wind.z = new ParticleSystem.MinMaxCurve(0f, name == "Flames" ? 0.05f : 0.2f);
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, start * 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return system;
        }

        /// <summary>Small dry snaps over a soft rush of air. Calculated, so it needs no licence.</summary>
        private static AudioClip Crackle()
        {
            const int rate = 22050;
            var samples = new float[rate * 4];
            var random = new System.Random(4);
            float soft = 0f, snap = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float hiss = (float)random.NextDouble() * 2f - 1f;
                soft += (hiss - soft) * 0.03f;
                if (random.NextDouble() < 9.0 / rate) snap = 0.25f + 0.6f * (float)random.NextDouble();
                snap *= 0.985f;
                samples[i] = soft * 0.5f + hiss * snap * snap;
            }
            AudioClip clip = AudioClip.Create("Crackle", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
