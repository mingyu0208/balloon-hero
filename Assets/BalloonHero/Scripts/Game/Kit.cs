using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>도형을 색칠해 이어 붙여 메시 하나로 굽는다. 하나로 합쳐야 휴대폰에서도 빠르다.</summary>
    public sealed partial class Kit
    {
        /// <summary>Solid 셰이더가 움직이는 부위 번호.</summary>
        public const float Still = 0f, FootL = 1f, FootR = 2f, WingR = 3f, WingL = 4f, Ammo = 5f, Leaf = 6f, ArmR = 7f, ArmL = 8f;

        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();

        /// <summary>멀리서 볼 가벼운 판을 구울 때 켠다.</summary>
        public bool Lite;

        /// <summary>이후에 붙이는 도형 전체에 적용되는 위치와 방향.</summary>
        public Matrix4x4 Root = Matrix4x4.identity;

        public Kit Add(Mesh m, Vector3 pos, Vector3 size, Color color, Vector3 euler = default, float part = Still, float glow = 0f)
            => Add(m, Matrix4x4.TRS(pos, Quaternion.Euler(euler), size), color, part, glow);

        public Kit Add(Mesh m, Matrix4x4 at, Color color, float part = Still, float glow = 0f) => Paint(m, at, _ => color, part, glow);

        /// <summary>메시의 자리마다 다른 색을 칠해 붙인다. 색의 알파는 광택 배율(1이 보통, 천은 0.2, 금속은 3쯤).</summary>
        public Kit Paint(Mesh m, Matrix4x4 at, System.Func<Vector3, Color> color, float part = Still, float glow = 0f)
        {
            var mat = Root * at;
            var normalMat = mat.inverse.transpose;
            int start = v.Count;
            foreach (var p in m.vertices) { v.Add(mat.MultiplyPoint3x4(p)); c.Add(color(p)); uv.Add(new Vector2(part, glow)); }
            foreach (var q in m.normals) n.Add(normalMat.MultiplyVector(q).normalized);
            foreach (int i in m.triangles) t.Add(start + i);
            return this;
        }

        public Kit Ball(Vector3 pos, Vector3 size, Color color, float part = Still, float glow = 0f, int rings = 7) => Add(MeshFactory.Ball(Lite ? Mathf.Max(4, rings * 3 / 5) : rings), pos, size, color, default, part, glow);
        public Kit Ball(Vector3 pos, float r, Color color, float part = Still, float glow = 0f, int rings = 7) => Ball(pos, Vector3.one * r, color, part, glow, rings);

        /// <summary>위아래 반지름이 다른 기둥. sides가 적으면 각진 모양이 된다.</summary>
        public Kit Post(Vector3 foot, float bottom, float top, float height, Color color, int sides = 8, Vector3 euler = default, float part = Still, float glow = 0f)
        {
            var q = Quaternion.Euler(euler);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Quad(foot + q * (da * bottom), foot + q * (db * bottom), foot + q * (db * top + Vector3.up * height), foot + q * (da * top + Vector3.up * height), color, part, glow);
                if (top > 0.01f) Tri(foot + q * (Vector3.up * height), foot + q * (da * top + Vector3.up * height), foot + q * (db * top + Vector3.up * height), color, part, glow);
            }
            return this;
        }

        public Kit Box(Vector3 center, Vector3 size, Color color, Vector3 euler = default, float glow = 0f)
        {
            var q = Quaternion.Euler(euler);
            Vector3 x = q * Vector3.right * size.x * 0.5f, y = q * Vector3.up * size.y * 0.5f, z = q * Vector3.forward * size.z * 0.5f;
            Quad(center - x - y - z, center + x - y - z, center + x + y - z, center - x + y - z, color, Still, glow);
            Quad(center - x - y + z, center + x - y + z, center + x + y + z, center - x + y + z, color, Still, glow);
            Quad(center - x - y - z, center - x - y + z, center - x + y + z, center - x + y - z, color, Still, glow);
            Quad(center + x - y - z, center + x - y + z, center + x + y + z, center + x + y - z, color, Still, glow);
            Quad(center - x + y - z, center + x + y - z, center + x + y + z, center - x + y + z, color, Still, glow);
            return this;
        }

        /// <summary>울퉁불퉁한 돌이나 수정. 면이 각져 보인다.</summary>
        public Kit Rock(Vector3 pos, Vector3 size, Color color, System.Random r, int rings = 4, float rough = 0.25f, float glow = 0f, float part = Still)
        {
            int seg = rings + 3;
            var p = new Vector3[rings + 1, seg];
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    float a = Mathf.PI * i / rings, b = Mathf.PI * 2f * (j + 0.5f * (i % 2)) / seg, k = 1f - rough * (float)r.NextDouble();
                    if (i == 0 || i == rings) k = 0.95f;
                    p[i, j] = pos + Vector3.Scale(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * k, size);
                }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    int k = (j + 1) % seg;
                    float shade = 0.92f + 0.16f * (float)r.NextDouble();
                    if (i > 0) Tri(p[i, j], p[i, k], p[i + 1, j], color * shade, part, glow);
                    if (i < rings - 1) Tri(p[i, k], p[i + 1, k], p[i + 1, j], color * shade, part, glow);
                }
            return this;
        }

        public Kit Tri(Vector3 a, Vector3 b, Vector3 d, Color color, float part = Still, float glow = 0f)
        {
            Vector3 A = Root.MultiplyPoint3x4(a), B = Root.MultiplyPoint3x4(b), D = Root.MultiplyPoint3x4(d);
            Push(Vector3.Cross(B - A, D - A).normalized, color, part, glow, A, B, D);
            return this;
        }

        public Kit Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color color, float part = Still, float glow = 0f)
        {
            Vector3 A = Root.MultiplyPoint3x4(a), B = Root.MultiplyPoint3x4(b), D = Root.MultiplyPoint3x4(d), E = Root.MultiplyPoint3x4(e);
            Push(Vector3.Cross(B - A, D - A).normalized, color, part, glow, A, B, D, E);
            return this;
        }

        void Push(Vector3 normal, Color color, float part, float glow, params Vector3[] p)
        {
            int s = v.Count;
            foreach (var q in p) { v.Add(q); n.Add(normal); c.Add(color); uv.Add(new Vector2(part, glow)); }
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            if (p.Length == 4) { t.Add(s); t.Add(s + 2); t.Add(s + 3); }
        }

        public Mesh Bake(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
