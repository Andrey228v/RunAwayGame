using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Assets._Scripts.ObjectsScripts.Coins
{
    internal sealed class PickupBurst
    {
        private readonly ParticleSystem _particles;
        private int _sequence;

        public PickupBurst()
        {
            var root = new GameObject("Pickup sparks");
            _particles = root.AddComponent<ParticleSystem>();
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
            main.gravityModifier = 2;
            var emission = _particles.emission;
            emission.enabled = false;
            var shape = _particles.shape;
            shape.enabled = false;
            var size = _particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Graphic.defaultGraphicMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = .045f;
        }

        public void Coin(Vector3 position) => Burst(position, false);
        public void Flag(Vector3 position) => Burst(position - Vector3.up * 5, true);

        private void Burst(Vector3 center, bool flag)
        {
            if (!_particles.isEmitting) _particles.Play();
            int count = flag ? 16 : 10;
            float offset = ++_sequence * 2.4f;
            for (int i = 0; i < count; i++)
            {
                float angle = offset + i * (2 * Mathf.PI / count);
                var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var spark = new ParticleSystem.EmitParams
                {
                    position = center + dir * (flag ? 5 : 1),
                    velocity = dir * (flag ? 2 : 8) + Vector3.up * (5 + i % 4 * 3),
                    startSize = i % 3 == 0 ? 1.12f : .73f,
                    startLifetime = flag ? .82f : .56f,
                    rotation = 45,
                    angularVelocity = 190,
                    startColor = i % 3 == 0 ? new Color32(255,255,210,255) :
                        flag ? new Color32(42,255,166,255) : new Color32(255,183,12,255)
                };
                _particles.Emit(spark, 1);
            }
        }

        public void Dispose()
        {
            if (_particles) Object.Destroy(_particles.gameObject);
        }
    }
}
