using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>바닥에 깔린 물방울. 가까이 가면 빨려 들어오고, 먹으면 레벨이 오른다.</summary>
    public sealed class Droplets : MonoBehaviour
    {
        const int Scattered = 34, Limit = 420;
        const float Near = 6f, Far = 24f, Forget = 34f;

        struct Drop { public Vector3 At, Velocity; public int Value; public bool Wild, Pulled; public float Age; }

        readonly List<Drop> drops = new List<Drop>();
        readonly Matrix4x4[] small = new Matrix4x4[Limit], big = new Matrix4x4[Limit];
        Material blue, gold;
        int wild;

        public int Count => drops.Count;
        public event Action<int> Drunk;

        public void Init()
        {
            blue = Materials.Create("Gem");
            blue.SetColor("_Color", new Color(0.16f, 0.66f, 1f));
            gold = Materials.Create("Gem");
            gold.SetColor("_Color", new Color(1f, 0.70f, 0.18f));
        }

        public void Clear() { drops.Clear(); wild = 0; }

        /// <summary>쓰러진 악당 자리에서 튀어나온다.</summary>
        public void Burst(Vector3 from, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 d = UnityEngine.Random.insideUnitCircle * (count > 4 ? 5f : 2f);
                Add(new Drop { At = from, Velocity = new Vector3(d.x, 5f, d.y), Value = 1 });
            }
        }

        void Add(Drop d)
        {
            if (drops.Count < Limit) { drops.Add(d); return; }
            // 너무 많으면 마지막 물방울에 합쳐 큰 물방울로 만든다
            int last = drops.Count - 1;
            var e = drops[last];
            e.Value += d.Value;
            drops[last] = e;
        }

        // 자석: 깔려 있는 물방울을 모두 끌어온다
        public void PullAll()
        {
            for (int i = 0; i < drops.Count; i++) { var d = drops[i]; d.Pulled = true; drops[i] = d; }
        }

        /// <summary>가장 가까운 물방울 위치. 없으면 from을 그대로 준다.</summary>
        public Vector3 Nearest(Vector3 from)
        {
            Vector3 best = from;
            float min = float.MaxValue;
            foreach (var d in drops) { float q = (d.At - from).sqrMagnitude; if (q < min) { min = q; best = d.At; } }
            return best;
        }

        public void Step(Vector3 hero, float range, World world, float dt)
        {
            while (wild < Scattered)
            {
                // 처음에는 둘레에 고루, 나중에는 멀리서부터 채운다
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f), r = UnityEngine.Random.Range(drops.Count < Scattered / 2 ? Near * 0.5f : Near * 2f, Far);
                Vector3 p = world.PushOut(new Vector3(hero.x + Mathf.Cos(a) * r, 0.3f, hero.z + Mathf.Sin(a) * r), 0.6f);
                Add(new Drop { At = p, Value = 1, Wild = true });
                wild++;
            }
            int drunk = 0;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.Age += dt;
                Vector3 to = hero - d.At;
                float flat = new Vector2(to.x, to.z).magnitude;
                if (!d.Pulled && flat < range && d.Age > 0.35f) { d.Pulled = true; d.Velocity = -to.normalized * 3f + Vector3.up * 2f; }
                bool gone = flat > Forget;
                if (d.Pulled)
                {
                    d.Velocity = Vector3.MoveTowards(d.Velocity, to.normalized * Mathf.Max(17f, flat * 2.2f), 90f * dt);
                    d.At += d.Velocity * dt;
                    if (to.magnitude < Mathf.Max(0.75f, d.Velocity.magnitude * dt) || d.Age > 30f && flat < 1f) { drunk += d.Value; gone = true; }
                }
                else if (!d.Wild && d.At.y + d.Velocity.y * dt > 0.3f || d.Velocity.y > 0f)
                {
                    d.Velocity += Vector3.down * 16f * dt;
                    d.At += d.Velocity * dt;
                }
                else { d.At.y = 0.3f; d.Velocity = Vector3.zero; }
                if (!gone) { drops[i] = d; continue; }
                if (d.Wild) wild--;
                drops[i] = drops[drops.Count - 1];
                drops.RemoveAt(drops.Count - 1);
            }
            if (drunk > 0) Drunk?.Invoke(drunk);
        }

        void LateUpdate()
        {
            int s = 0, b = 0;
            float t = Time.time;
            foreach (var d in drops)
            {
                float size = (d.Value > 1 ? 0.24f : d.Wild ? 0.15f : 0.18f) * Mathf.Clamp01(d.Age * 5f);
                var m = Matrix4x4.TRS(d.At, Quaternion.Euler(0f, t * 90f, 0f), Vector3.one * size);
                if (d.Value > 1) big[b++] = m; else small[s++] = m;
            }
            Draw(blue, small, s);
            Draw(gold, big, b);
        }

        static void Draw(Material m, Matrix4x4[] at, int count)
        {
            if (count == 0) return;
            if (SystemInfo.supportsInstancing) Graphics.DrawMeshInstanced(MeshFactory.Drop, 0, m, at, count, null, UnityEngine.Rendering.ShadowCastingMode.Off, false);
            else for (int i = 0; i < count; i++) Graphics.DrawMesh(MeshFactory.Drop, at[i], m, 0);
        }
    }
}
