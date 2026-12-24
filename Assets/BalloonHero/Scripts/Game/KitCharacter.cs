using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>캐릭터를 빚는 도구: 둥근 몸통 겉면에 맞춘 무늬와 띠, 휘어지는 관, 눈. 얼굴 앞쪽은 -z.</summary>
    public sealed partial class Kit
    {
        /// <summary>몸통 모양. 위쪽 축에서 잰 각도(라디안)마다의 반지름.</summary>
        public Func<float, float> Shape = _ => 1f;

        public static Color Shine(Color c, float gloss) { c.a = gloss; return c; }

        /// <summary>몸통 앞면 위의 점.</summary>
        public Vector3 On(float x, float y, float lift = 1f)
        {
            var d = new Vector3(x, y, -Mathf.Sqrt(Mathf.Max(0.02f, 1f - x * x - y * y))).normalized;
            return d * Shape(Mathf.Acos(Mathf.Clamp(d.y, -1f, 1f))) * lift;
        }

        public Vector3 NormalOn(float x, float y)
        {
            const float e = 0.02f;
            var p = On(x, y);
            var n = Vector3.Cross(On(x + e, y) - p, On(x, y + e) - p).normalized;
            return Vector3.Dot(n, p) < 0f ? -n : n;
        }

        /// <summary>몸통. 아래로 갈수록 어두워지는 색을 입힌다.</summary>
        public Kit Body(Color top, Color bottom, int rings, int segments)
        {
            if (Lite) { rings = rings * 5 / 8; segments = segments * 5 / 8; }
            var profile = new List<Vector2>();
            for (int i = 0; i <= rings; i++) { float a = Mathf.PI * i / rings; profile.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Shape(a)); }
            return Paint(MeshFactory.Lathe("Body", profile, segments), Matrix4x4.identity, p => Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, p.y * 0.62f + 0.55f)));
        }

        /// <summary>몸통을 두르는 띠. from, to는 위쪽 축에서 잰 각도(도).</summary>
        public Kit Band(float from, float to, float thick, Color color, int segments = 32, Vector3 tilt = default)
        {
            if (Lite) segments = segments * 5 / 8;
            var profile = new List<Vector2>();
            float a0 = from * Mathf.Deg2Rad, a1 = to * Mathf.Deg2Rad;
            for (int i = 0; i <= 8; i++)
            {
                float k = i / 8f, a = Mathf.Lerp(a0, a1, k), bulge = Mathf.Pow(Mathf.Sin(k * Mathf.PI), 0.45f);
                profile.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (Shape(a) * (i == 0 || i == 8 ? 0.95f : 1.004f + thick * bulge)));
            }
            return Add(MeshFactory.Lathe("Band", profile, segments), Matrix4x4.Rotate(Quaternion.Euler(tilt)), color);
        }

        /// <summary>몸통 앞면에 딱 붙는 무늬. 가운데 색에서 가장자리 색으로 번진다.</summary>
        public Kit Decal(Vector2[] outline, float lift, Color center, Color edge, float glow = 0f, float hard = 0f)
        {
            int rings = Lite ? 2 : 5;
            Vector2 mid = Vector2.zero;
            foreach (var p in outline) mid += p / outline.Length;
            int start = v.Count, count = outline.Length;
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j < count; j++)
                {
                    float k = (float)i / rings;
                    var p = Vector2.Lerp(mid, outline[j], k);
                    v.Add(Root.MultiplyPoint3x4(On(p.x, p.y, lift)));
                    n.Add(Root.MultiplyVector(NormalOn(p.x, p.y)).normalized);
                    c.Add(Color.Lerp(center, edge, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hard, 1f, k))));
                    uv.Add(new Vector2(Still, glow));
                }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < count; j++)
                {
                    int a = start + i * count + j, b = start + i * count + (j + 1) % count;
                    t.Add(a); t.Add(b); t.Add(a + count); t.Add(b); t.Add(b + count); t.Add(a + count);
                }
            return this;
        }
        public Kit Decal(Vector2[] outline, float lift, Color color, float glow = 0f) => Decal(outline, lift, color, color, glow);

        public static Vector2[] Oval(float x, float y, float w, float h, int count = 20)
        {
            var p = new Vector2[count];
            for (int i = 0; i < count; i++) { float a = i * Mathf.PI * 2f / count; p[i] = new Vector2(x + Mathf.Cos(a) * w, y + Mathf.Sin(a) * h); }
            return p;
        }

        /// <summary>벌린 입. curve는 윗입술이 휘는 정도(+면 웃는 입).</summary>
        public static Vector2[] Mouth(float y, float w, float h, float curve, int half = 12)
        {
            var p = new Vector2[half * 2];
            for (int i = 0; i < half; i++)
            {
                float k = Mathf.Lerp(-1f, 1f, i / (half - 1f)), lip = y + curve * k * k;
                p[i] = new Vector2(k * w, lip);
                p[half * 2 - 1 - i] = new Vector2(k * w * 0.985f, lip - h * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)) - 0.004f);
            }
            return p;
        }

        /// <summary>점들을 부드럽게 잇는 관. 뿔, 팔, 손가락, 눈썹, 꼬리에 쓴다.</summary>
        /// <param name="flat">두께를 납작하게 누르는 정도(1이면 둥근 관)</param>
        public Kit Tube(Vector3[] p, float r0, float r1, Color from, Color to, int sides = 7, int steps = 4, float flat = 1f, float part = Still, float glow = 0f, float ridges = 0f)
        {
            if (Lite) { sides = Mathf.Max(4, sides * 3 / 5); steps = Mathf.Max(1, steps / 2); }
            int caps = Lite ? 1 : 3;
            var at = new List<Vector3>(); var size = new List<float>(); var mix = new List<float>();
            int count = (p.Length - 1) * steps;
            Vector3 Point(float s)
            {
                int i = Mathf.Min((int)s, p.Length - 2);
                float k = s - i;
                Vector3 a = i > 0 ? p[i - 1] : 2f * p[0] - p[1], b = p[i], d = p[i + 1], e = i + 2 < p.Length ? p[i + 2] : 2f * p[i + 1] - p[i];
                return 0.5f * (2f * b + (d - a) * k + (2f * a - 5f * b + 4f * d - e) * k * k + (3f * b - a - 3f * d + e) * k * k * k);
            }
            Vector3 first = (Point(0.02f) - p[0]).normalized, last = (p[p.Length - 1] - Point(p.Length - 1.02f)).normalized;
            for (int i = 0; i < caps; i++) { float a = i * 30f * Mathf.Deg2Rad; at.Add(p[0] - first * r0 * Mathf.Cos(a)); size.Add(r0 * Mathf.Sin(a)); mix.Add(0f); }
            for (int i = 0; i <= count; i++)
            {
                float k = (float)i / count;
                at.Add(Point(k * (p.Length - 1)));
                size.Add(Mathf.Lerp(r0, r1, k) * (1f + ridges * (i % 2 == 0 ? 1f : -1f))); mix.Add(k);
            }
            for (int i = caps - 1; i >= 0; i--) { float a = i * 30f * Mathf.Deg2Rad; at.Add(p[p.Length - 1] + last * r1 * Mathf.Cos(a)); size.Add(r1 * Mathf.Sin(a)); mix.Add(1f); }

            int start = v.Count, rows = at.Count;
            Vector3 side = Vector3.Cross(first, Mathf.Abs(first.y) > 0.8f ? Vector3.forward : Vector3.up).normalized;
            for (int i = 0; i < rows; i++)
            {
                Vector3 tan = (at[Mathf.Min(rows - 1, i + 1)] - at[Mathf.Max(0, i - 1)]).normalized;
                side = (side - tan * Vector3.Dot(side, tan)).normalized;
                Vector3 up = Vector3.Cross(tan, side);
                float slope = (size[Mathf.Min(rows - 1, i + 1)] - size[Mathf.Max(0, i - 1)]) / Mathf.Max(1e-4f, (at[Mathf.Min(rows - 1, i + 1)] - at[Mathf.Max(0, i - 1)]).magnitude);
                for (int j = 0; j <= sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides;
                    Vector3 around = side * Mathf.Cos(a) * flat + up * Mathf.Sin(a), normal = side * Mathf.Cos(a) / flat + up * Mathf.Sin(a);
                    v.Add(Root.MultiplyPoint3x4(at[i] + around * size[i]));
                    n.Add(Root.MultiplyVector(normal.normalized - tan * Mathf.Clamp(slope, -3f, 3f)).normalized);
                    c.Add(Color.Lerp(from, to, mix[i])); uv.Add(new Vector2(part, glow));
                }
            }
            for (int i = 0; i < rows - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = start + i * (sides + 1) + j, b = a + sides + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
            return this;
        }
        public Kit Tube(float r0, float r1, Color color, params Vector3[] p) => Tube(p, r0, r1, color, color);

        /// <summary>매끈한 천. at(u, v)는 0~1 자리의 위치를 돌려준다.</summary>
        public Kit Sheet(int columns, int rows, Func<float, float, Vector3> at, Func<float, Color> color, float part = Still)
        {
            int start = v.Count;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= columns; i++)
                {
                    float x = (float)i / columns, y = (float)j / rows;
                    v.Add(Root.MultiplyPoint3x4(at(x, y)));
                    n.Add(Root.MultiplyVector(Vector3.Cross(at(x + 0.01f, y) - at(x - 0.01f, y), at(x, y + 0.01f) - at(x, y - 0.01f))).normalized);
                    c.Add(color(y)); uv.Add(new Vector2(part, 0f));
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < columns; i++)
                {
                    int a = start + j * (columns + 1) + i, b = a + columns + 1;
                    t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
            return this;
        }

        /// <summary>눈이 놓이는 자리와 방향. 이 안에서는 눈알이 반지름 1인 구이고 -z를 본다.</summary>
        public Matrix4x4 Socket(float x, float y, Vector3 size, float sink = 0.05f)
        {
            Vector3 n = (NormalOn(x, y) + Vector3.back * 0.6f).normalized;
            return Matrix4x4.TRS(On(x, y) - n * sink, Quaternion.LookRotation(-n), size);
        }

        /// <summary>흰자, 홍채, 눈동자, 반짝임이 있는 눈.</summary>
        /// <param name="look">눈동자가 향하는 쪽(도)</param>
        public Kit Eye(Matrix4x4 socket, Color rim, Color iris, Vector2 look, float irisSize = 40f, bool slit = false, float glow = 0f)
        {
            Matrix4x4 Turn(float pitch, float yaw, float size) => socket * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-look.y - pitch, look.x + yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f), Vector3.one * size);
            Matrix4x4 Fixed(float pitch, float yaw, float size) => socket * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-pitch, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f), Vector3.one * size);
            Color dark = Shine(Color.Lerp(iris, new Color(0.02f, 0.02f, 0.06f), 0.75f), 2f), light = Shine(Color.Lerp(iris, Color.white, 0.45f), 2f), black = new Color(0.02f, 0.02f, 0.05f, 2.5f);
            Add(MeshFactory.Ball(Lite ? 6 : 12), socket * Matrix4x4.TRS(new Vector3(0f, 0f, 0.22f), Quaternion.identity, new Vector3(1.12f, 1.1f, 1f)), rim);
            Add(MeshFactory.Ball(Lite ? 7 : 14), socket, new Color(1f, 1f, 1f, 2f), Still, 0.45f);
            Add(MeshFactory.Cap(irisSize + 5f), Turn(0f, 0f, 1.03f), dark, Still, glow);
            // 홍채는 위가 어둡고 아래가 밝아야 촉촉해 보인다
            Paint(MeshFactory.Cap(irisSize), Turn(0f, 0f, 1.06f), p => Color.Lerp(light, Shine(iris, 2f), Mathf.InverseLerp(-0.55f, 0.45f, p.z)), Still, Mathf.Max(0.25f, glow));
            if (slit) Add(MeshFactory.Cap(irisSize * 0.8f), Turn(0f, 0f, 1.09f) * Matrix4x4.Scale(new Vector3(0.32f, 1f, 1f)), black);
            else Add(MeshFactory.Cap(irisSize * 0.56f), Turn(0f, 0f, 1.09f), black);
            Add(MeshFactory.Cap(irisSize * 0.28f), Fixed(look.y + irisSize * 0.42f, look.x - irisSize * 0.38f, 1.13f), Color.white, Still, 1f);
            Add(MeshFactory.Cap(irisSize * 0.13f), Fixed(look.y - irisSize * 0.42f, look.x + irisSize * 0.36f, 1.13f), Color.white, Still, 0.9f);
            return this;
        }

        /// <summary>눈꺼풀. roll로 화난 눈매를 만든다. open이 클수록 눈을 크게 뜬다.</summary>
        public Kit Lid(Matrix4x4 socket, float open, float roll, Color color)
            => Add(MeshFactory.Cap(88f), socket * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, roll) * Quaternion.Euler(open, 0f, 0f), Vector3.one * 1.16f), color);

        /// <summary>손가락이 있는 손. 원점이 손바닥, +y가 손가락 쪽, +x가 엄지 쪽.</summary>
        public Kit Hand(Matrix4x4 at, Color glove, Color tip, float claw, float part = Still)
        {
            var old = Root;
            Root = Root * at;
            Ball(Vector3.zero, new Vector3(1f, 0.95f, 0.72f), glove, part, 0f, 8);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.62f;
                Vector3 a = new Vector3(x, 0.55f, 0f), b = new Vector3(x * 1.25f, 1.15f, -0.12f), d = new Vector3(x * 1.3f, 1.55f, -0.4f);
                Tube(new[] { a, b, d }, 0.36f, claw > 0f ? 0.26f : 0.32f, glove, glove, 6, 2, 1f, part);
                if (claw > 0f) Tube(new[] { d, d + new Vector3(0f, claw * 0.6f, -claw * 0.35f), d + new Vector3(0f, claw, -claw) }, 0.2f, 0.02f, tip, tip, 5, 2, 1f, part);
            }
            Tube(new[] { new Vector3(0.7f, -0.1f, 0f), new Vector3(1.2f, 0.35f, -0.15f), new Vector3(1.25f, 0.75f, -0.3f) }, 0.34f, 0.28f, glove, glove, 6, 2, 1f, part);
            Root = old;
            return this;
        }
    }
}
