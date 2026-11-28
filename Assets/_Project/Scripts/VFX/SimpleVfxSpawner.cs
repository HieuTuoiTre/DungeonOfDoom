using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Spawns lightweight one-shot pixel particle bursts using URP/WebGL-safe Sprites/Default material.
    /// </summary>
    public static class SimpleVfxSpawner
    {
        private static Material _cachedParticleMaterial;

        public static Material GetDefaultSpriteMaterial()
        {
            if (_cachedParticleMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    _cachedParticleMaterial = new Material(shader);
                }
            }
            return _cachedParticleMaterial;
        }

        public static void SpawnBurst(
            Vector3 position,
            Color color,
            int count = 10,
            float speed = 4.5f,
            float size = 0.18f,
            float lifetime = 0.35f)
        {
            var go = new GameObject("VFX_Burst");
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = lifetime;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.15f);
            main.startColor = color;
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)Mathf.Max(1, count))
            });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetDefaultSpriteMaterial();
                renderer.sortingOrder = 25;
            }

            ps.Play();
        }
    }
}
