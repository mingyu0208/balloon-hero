using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>주인공의 망토. 달리면 뒤로 날리고, 서 있으면 살랑거린다. 뒤쪽은 -z.</summary>
    public sealed class Cape : MonoBehaviour
    {
        const int Columns = 14, Rows = 12;
        const float HalfWidth = 0.86f;       // 등을 감싸는 각도(라디안)

        readonly List<Vector3> grid = new List<Vector3>();      // x: 각도, y: 위에서 아래로 0~1, z: 겉으로 띄우는 정도
        Vector3[] points;
        Mesh mesh;
        float blow, lift;

        public void Build()
        {
            var colors = new List<Color>();
            var t = new List<int>();
            Color red = new Color(0.93f, 0.10f, 0.17f, 0.45f), deep = new Color(0.62f, 0.03f, 0.12f, 0.45f), gold = new Color(1f, 0.76f, 0.20f, 1.6f);
            void Sheet(int columns, float[] rows, System.Func<float, Color> color)
            {
                int start = grid.Count;
                foreach (float v in rows)
                    for (int i = 0; i <= columns; i++) { grid.Add(new Vector3(Mathf.Lerp(-HalfWidth, HalfWidth, (float)i / columns), v, 0f)); colors.Add(color(v)); }
                for (int j = 0; j < rows.Length - 1; j++)
                    for (int i = 0; i < columns; i++)
                    {
                        int a = start + j * (columns + 1) + i, b = a + columns + 1;
                        t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
                    }
            }
            var cloth = new float[Rows + 1];
            for (int i = 0; i <= Rows; i++) cloth[i] = 0.93f * i / Rows;
            Sheet(Columns, cloth, v => Color.Lerp(red, deep, v * 0.8f));
            Sheet(Columns, new[] { 0.93f, 1f }, _ => gold);
            // 등 한가운데의 물방울 문장
            void Emblem(float size, float z, Color c)
            {
                int start = grid.Count;
                const int n = 24;
                for (int r = 0; r <= 3; r++)
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n, k = r / 3f * size, tip = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a)), 6f);
                        grid.Add(new Vector3(Mathf.Sin(a) * k * 0.27f * (1f - 0.5f * tip), 0.60f - Mathf.Cos(a) * k * 0.20f * (1f + 0.75f * tip), z));
                        colors.Add(c);
                    }
                for (int r = 0; r < 3; r++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = start + r * n + i, b = start + r * n + (i + 1) % n;
                        t.Add(a); t.Add(b); t.Add(a + n); t.Add(b); t.Add(b + n); t.Add(a + n);
                    }
            }
            Emblem(1.15f, 0.012f, gold);
            Emblem(0.92f, 0.022f, new Color(0.20f, 0.72f, 1f, 1.8f));
            points = new Vector3[grid.Count];
            mesh = new Mesh { name = "Cape" };
            mesh.MarkDynamic();
            Shape();
            mesh.SetColors(colors);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
            var r2 = Parts.Solid(transform, mesh, Color.white, Vector3.zero, Vector3.one);
            r2.receiveShadows = false;      // 얇은 천이 제 그림자에 얼룩지지 않게 한다
        }

        void OnDestroy() => Destroy(mesh);

        /// <param name="speed">0~1, 달리는 정도</param>
        /// <param name="rise">위로 뛰면 음수, 떨어지면 양수</param>
        public void Step(float speed, float rise, float dt)
        {
            blow = Mathf.Lerp(blow, speed, 1f - Mathf.Exp(-5f * dt));
            lift = Mathf.Lerp(lift, Mathf.Clamp(rise, -0.3f, 0.8f), 1f - Mathf.Exp(-7f * dt));
            Shape();
            mesh.RecalculateNormals();
        }

        void Shape()
        {
            float time = Time.time * (3f + 5f * blow);
            for (int i = 0; i < grid.Count; i++)
            {
                float a = grid[i].x, v = grid[i].y, free = v * v;
                // 어깨에서 등 곡선을 따라 내려오다가 아래로 떨어진다
                float polar = Mathf.Lerp(1.02f, Mathf.PI * 0.5f, Mathf.Clamp01(v * 2.4f)), y = v < 0.417f ? Mathf.Cos(polar) : -(v - 0.417f) * 1.52f;
                float r = Mathf.Sin(polar) * 1.045f + 0.06f * Mathf.Clamp01(v * 5f) + 0.16f * free + grid[i].z;
                r += Mathf.Cos(a * 11f) * 0.065f * v + Mathf.Sin(time - v * 4.5f + a * 1.5f) * (0.03f + 0.07f * blow) * v;
                float spread = a * (1f + 0.10f * v);
                points[i] = new Vector3(Mathf.Sin(spread) * r, y + free * (0.62f * blow + 0.7f * lift) + 0.03f, -Mathf.Cos(spread) * r - free * (0.85f * blow + 0.25f * Mathf.Abs(lift))) * Hero.Radius;
            }
            mesh.vertices = points;
        }
    }
}
