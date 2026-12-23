using System.Collections;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>물방울 파티클.</summary>
    public sealed class SplashFx : MonoBehaviour
    {
        ParticleSystem drops;

        public void Init()
        {
            var go = new GameObject("Droplets");
            go.transform.SetParent(transform, false);
            drops = go.AddComponent<ParticleSystem>();
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drops.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.85f;
            main.maxParticles = 1500;
            var emission = drops.emission;
            emission.enabled = false;
            var shape = drops.shape;
            shape.enabled = false;
            var size = drops.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(0.75f, 0.85f), new Keyframe(1f, 0f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = Materials.Create("Droplet");
        }

        public void Clear()
        {
            StopAllCoroutines();
            drops.Clear();
        }

        public void Splash(Vector3 center, float radius, Color color, float power)
        {
            // 처음엔 표면에서 잔물방울이, 조금 뒤 물이 무너지며 굵은 물방울이 튄다
            Emit(center, radius, color, Mathf.RoundToInt(16 * power), 2.2f, 5.0f, 0.04f, 0.12f);
            if (power >= 0.5f) StartCoroutine(Collapse(center, radius, color, power));
        }

        IEnumerator Collapse(Vector3 center, float radius, Color color, float power)
        {
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(0.13f);
                Emit(center + Vector3.down * 0.1f * i, radius * 1.15f, color, Mathf.RoundToInt(12 * power), 0.8f, 3.6f, 0.07f, 0.26f);
            }
        }

        void Emit(Vector3 center, float radius, Color color, int count, float minSpeed, float maxSpeed, float minSize, float maxSize)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                float size = Mathf.Lerp(minSize, maxSize, Random.value * Random.value);
                var p = new ParticleSystem.EmitParams
                {
                    position = center + d * radius * Random.Range(0.8f, 1.05f),
                    velocity = d * Random.Range(minSpeed, maxSpeed) + Vector3.up * 1.2f,
                    startSize = size,
                    startLifetime = Random.Range(0.7f, 1.5f),
                    startColor = color
                };
                drops.Emit(p, 1);
            }
        }
    }
}
