using System;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>나뭇잎 뭉치, 풀잎, 연못처럼 색이 부드럽게 변하는 자연물.</summary>
    public sealed partial class Kit
    {
        /// <summary>Solid 셰이더가 일렁이는 물로 그리는 면. uv.y는 물가에 가까운 정도.</summary>
        public const float Water = 9f;

        int Point(Vector3 p, Vector3 normal, Color color, float part, float glow = 0f)
        {
            v.Add(Root.MultiplyPoint3x4(p)); n.Add(Root.MultiplyVector(normal).normalized); c.Add(color); uv.Add(new Vector2(part, glow));
            return v.Count - 1;
        }
        void Face(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }

        /// <summary>몽글몽글한 잎 뭉치. heart는 나무 전체의 가운데로, 여러 뭉치가 한 덩어리처럼 빛을 받게 한다.</summary>
        public Kit Puff(Vector3 center, Vector3 size, System.Random r, Vector3 heart, Color low, Color high, float y0, float y1, int rings = 7, int leaves = 22, float leaf = 0.16f)
        {
            int seg = rings + 4, start = v.Count;
            Color At(float y) => Color.Lerp(low, high, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(y0, y1, y)));
            Vector3 Out(Vector3 p, Vector3 d) => (d + (p - heart).normalized * 1.2f).normalized;
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * i / rings, first = 0f;
                for (int j = 0; j <= seg; j++)
                {
                    float b = Mathf.PI * 2f * j / seg, k = 0.90f + 0.20f * (float)r.NextDouble();
                    if (j == 0) first = k;
                    if (j == seg) k = first;
                    if (i == 0 || i == rings) k = 1f;
                    var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    var p = center + Vector3.Scale(d, size) * k;
                    Point(p, Out(p, d), At(p.y) * (0.92f + 0.10f * k), Leaf);
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = start + i * (seg + 1) + j, b = a + seg + 1;
                    Face(a, a + 1, b); Face(a + 1, b + 1, b);
                }
            // 겉으로 삐죽 나온 잎이 윤곽을 부드럽게 흩뜨린다
            for (int i = 0; i < leaves; i++)
            {
                float y = 1f - 1.7f * (float)r.NextDouble(), q = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = 6.2832f * (float)r.NextDouble(), turn = 6.2832f * (float)r.NextDouble();
                var d = new Vector3(q * Mathf.Cos(a), y, q * Mathf.Sin(a));
                Vector3 p = center + Vector3.Scale(d, size) * 0.97f, x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.8f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(d, x), along = x * Mathf.Cos(turn) + z * Mathf.Sin(turn), wide = Vector3.Cross(d, along);
                float s = leaf * (0.7f + 0.6f * (float)r.NextDouble());
                Color shade = At(p.y) * (0.95f + 0.25f * (float)r.NextDouble());
                Vector3 nn = Out(p, d);
                int e = Point(p - along * s * 0.5f, nn, shade * 0.85f, Leaf), f = Point(p + d * s * 0.45f + wide * s * 0.42f, nn, shade, Leaf), g = Point(p + d * s * 0.45f - wide * s * 0.42f, nn, shade, Leaf), h = Point(p + d * s * 0.75f + along * s * 0.8f, nn, shade * 1.12f, Leaf);
                Face(e, f, h); Face(e, h, g);
            }
            return this;
        }

        /// <summary>뿌리는 어둡고 끝은 밝은 풀잎. 가운데가 휜다.</summary>
        public Kit Blade(Vector3 foot, Vector3 side, Vector3 tip, Color low, Color high)
        {
            Vector3 mid = Vector3.Lerp(foot, tip, 0.55f) + Vector3.up * (tip.y - foot.y) * 0.13f, up = new Vector3(side.z * 4f, 1f, -side.x * 4f);
            Color half = Color.Lerp(low, high, 0.5f);
            int a = Point(foot - side, up, low, Leaf), b = Point(foot + side, up, low, Leaf), d = Point(mid - side * 0.7f, up, half, Leaf), e = Point(mid + side * 0.7f, up, half, Leaf), f = Point(tip, up, high, Leaf);
            Face(a, b, d); Face(b, e, d); Face(d, e, f);
            return this;
        }

        /// <summary>구불구불한 물가를 가진 연못.</summary>
        public Kit Pond(Vector3 center, float radius, System.Random r, Color deep, Color shallow, Color bank)
        {
            const int seg = 30, rings = 5;
            float a1 = 6.28f * (float)r.NextDouble(), a2 = 6.28f * (float)r.NextDouble();
            float Edge(float a) => radius * (1f + 0.16f * Mathf.Sin(a * 2f + a1) + 0.09f * Mathf.Sin(a * 3f + a2));
            Vector3 On(float a, float k, float y) => center + new Vector3(Mathf.Cos(a) * Edge(a) * k, y, Mathf.Sin(a) * Edge(a) * k);
            int start = v.Count;
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j <= seg; j++)
                {
                    float k = (float)i / rings;
                    Point(On(j * Mathf.PI * 2f / seg, k, 0.035f), Vector3.up, Color.Lerp(deep, shallow, k * k), Water, k);
                }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++) { int a = start + i * (seg + 1) + j, b = a + seg + 1; Face(a, b, a + 1); Face(a + 1, b, b + 1); }
            start = v.Count;
            float[] at = { 0.97f, 1.05f, 1.22f }, high = { 0.03f, 0.075f, 0.004f };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j <= seg; j++) Point(On(j * Mathf.PI * 2f / seg, at[i], high[i]), Vector3.up, bank * (i == 0 ? 0.6f : 1f), Still);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < seg; j++) { int a = start + i * (seg + 1) + j, b = a + seg + 1; Face(a, b, a + 1); Face(a + 1, b, b + 1); }
            return this;
        }

        /// <summary>땅에 가까운 부분을 어둡게 해서 물건이 땅에 붙어 보이게 한다.</summary>
        public void Grounding(float height, float dark)
        {
            for (int i = 0; i < v.Count; i++)
            {
                if (uv[i].y > 0f || uv[i].x == Leaf || uv[i].x == Water || v[i].y > height) continue;
                float k = Mathf.Lerp(dark, 1f, Mathf.SmoothStep(0f, 1f, v[i].y / height)), a = c[i].a;
                Color q = c[i] * k;
                q.a = a;
                c[i] = q;
            }
        }
    }
}
