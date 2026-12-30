using UnityEngine;

namespace Kaalvan.Gameplay.Hunt
{
    /// <summary>A short flash and a little grey smoke that the wind takes away.</summary>
    public sealed class GunSmoke : MonoBehaviour
    {
        private ParticleSystem _smoke, _flash;

        public void Initialise(Material material)
        {
            _smoke = Make("Smoke", material, 1.6f, new Color(0.75f, 0.76f, 0.78f, 0.30f), 0.12f, 0.9f);
            _flash = Make("Flash", material, 0.05f, new Color(3f, 2.1f, 1.1f, 1f), 0.10f, 0.22f);
        }

        private ParticleSystem Make(string name, Material material, float life, Color colour, float from, float to)
        {
            var part = new GameObject(name);
            part.transform.SetParent(transform, false);
            var system = part.AddComponent<ParticleSystem>();
            system.Stop();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.startColor = colour;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, from, 1f, to));
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return system;
        }

        public void Puff(Vector3 mouth, Vector3 way)
        {
            for (int i = 0; i < 14; i++)
            {
                float far = Random.value;
                _smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = mouth + way * (far * 1.1f),
                    velocity = way * (1.4f * (1f - far)) + Random.insideUnitSphere * 0.25f + new Vector3(-0.5f, 0.12f, 0.2f)
                }, 1);
            }
            _flash.Emit(new ParticleSystem.EmitParams { position = mouth + way * 0.05f }, 1);
            _flash.Emit(new ParticleSystem.EmitParams { position = mouth + way * 0.20f }, 1);
        }
    }
}
