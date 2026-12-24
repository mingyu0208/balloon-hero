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

        /// <summary>파도 마루에서 앞으로 날리는 물보라.</summary>
        public void Spray(Vector3 center, float radius, float height, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                drops.Emit(new ParticleSystem.EmitParams
                {
                    position = center + d * (radius + Random.Range(-0.3f, 0.3f)) + Vector3.up * height * Random.Range(0.7f, 1.2f),
                    velocity = d * Random.Range(3f, 7f) + Vector3.up * Random.Range(0.8f, 3.6f),
                    startSize = Mathf.Lerp(0.04f, 0.20f, Random.value * Random.value),
                    startLifetime = Random.Range(0.35f, 0.8f),
                    startColor = Random.value < 0.5f ? new Color(0.92f, 0.98f, 1f) : new Color(0.35f, 0.78f, 1f)
                }, 1);
            }
        }

        /// <summary>땅에서 천천히 떠오르는 거품이나 김.</summary>
        public void Bubbles(Vector3 center, float radius, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 d = Random.insideUnitCircle * radius;
                drops.Emit(new ParticleSystem.EmitParams { position = center + new Vector3(d.x, 0.1f, d.y), velocity = Vector3.up * Random.Range(3f, 5.5f), startSize = Random.Range(0.10f, 0.28f), startLifetime = Random.Range(0.4f, 0.8f), startColor = color }, 1);
            }
        }

        /// <summary>위로 뿜어 올리는 물줄기.</summary>
        public void Fountain(Vector3 at, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 d = Random.insideUnitCircle;
                drops.Emit(new ParticleSystem.EmitParams { position = at + new Vector3(d.x, 0.2f, d.y) * radius, velocity = new Vector3(d.x * 3f, Random.Range(7f, 13f), d.y * 3f), startSize = Random.Range(0.06f, 0.24f), startLifetime = Random.Range(0.7f, 1.4f), startColor = Random.value < 0.5f ? Color.white : new Color(0.4f, 0.8f, 1f) }, 1);
            }
        }

        /// <summary>한가운데로 빨려 드는 방울.</summary>
        public void Implode(Vector3 at, float radius, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                d.y = Mathf.Abs(d.y) * 0.4f;
                drops.Emit(new ParticleSystem.EmitParams { position = at + d * radius, velocity = -d * radius * 2.4f + Vector3.up * 1.6f, startSize = Random.Range(0.06f, 0.18f), startLifetime = 0.4f, startColor = color }, 1);
            }
        }

        public void Burst(Vector3 center, float radius, Color color, int count, float speed) => Emit(center, radius, color, count, speed * 0.4f, speed, 0.05f, 0.18f);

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
