using UnityEngine;

namespace BalloonHero
{
    /// <summary>주인공 둘레에 단계마다 다른 것을 날린다(꽃잎, 눈, 반딧불, 불티).</summary>
    public sealed class Ambience : MonoBehaviour
    {
        const float Range = 15f;
        ParticleSystem bits;
        Theme theme;
        float due;

        public void Init()
        {
            bits = gameObject.AddComponent<ParticleSystem>();
            bits.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = bits.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 260;
            var emission = bits.emission; emission.enabled = false;
            var shape = bits.shape; shape.enabled = false;
            var noise = bits.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.35f;
            var fade = bits.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            GetComponent<ParticleSystemRenderer>().sharedMaterial = Materials.Create("Mote");
        }

        public void SetTheme(Theme t) { theme = t; bits.Clear(); due = 0f; }

        public void Follow(Vector3 hero, float dt)
        {
            if (theme == null) return;
            if (due == 0f) for (int i = 0; i < 90; i++) Emit(hero, Random.value);
            due += dt * theme.DustRate;
            for (; due >= 1f; due -= 1f) Emit(hero, 1f);
            due = Mathf.Max(due, 0.001f);
        }

        void Emit(Vector3 hero, float left)
        {
            Vector3 wind = theme.DustWind;
            // 떨어지는 것은 위에서, 오르는 것은 아래에서 시작한다
            float y = wind.y < -0.2f ? Random.Range(3f, 8f) : wind.y > 0.2f ? Random.Range(0f, 1.5f) : Random.Range(0.3f, 4f);
            bits.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(hero.x + Random.Range(-Range, Range), y, hero.z + Random.Range(-Range, Range)),
                velocity = wind * Random.Range(0.7f, 1.3f),
                startSize = theme.DustSize * Random.Range(0.6f, 1.4f),
                startLifetime = 6f * Mathf.Max(0.2f, left),
                rotation = Random.Range(0f, 360f),
                startColor = Color.Lerp(theme.DustA, theme.DustB, Random.value)
            }, 1);
        }
    }
}
