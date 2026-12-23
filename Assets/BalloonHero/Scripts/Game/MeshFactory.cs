using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>외부 모델 없이 풍선, 물, 캐릭터 부품 메시를 코드로 만든다(단면을 y축으로 회전).</summary>
    public static class MeshFactory
    {
        /// <summary>풍선 단면 반지름. angle은 위쪽 축에서 잰 각도(라디안).</summary>
        static float BodyRadius(float angle)
        {
            float c = Mathf.Max(0f, Mathf.Cos(angle));
            float neck = angle / 0.26f;
            return 0.97f + 0.06f * c * c + 0.2f * Mathf.Exp(-neck * neck);
        }

        static List<Vector2> BodyProfile(int from)
        {
            const int rings = 72;
            var list = new List<Vector2>();
            for (int i = from; i <= rings; i++)
            {
                float a = Mathf.PI * i / rings;
                list.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * BodyRadius(a));
            }
            return list;
        }

        static Mesh balloon, water;
        public static Mesh Balloon() => balloon != null ? balloon : balloon = BuildBalloon();
        public static Mesh Water() => water != null ? water : water = Lathe("Water", BodyProfile(0), 64);

        static Mesh BuildBalloon()
        {
            var p = new List<Vector2>   // 묶은 매듭 부분
            {
                new Vector2(.04f, 1.35f), new Vector2(.13f, 1.42f), new Vector2(.15f, 1.41f), new Vector2(.09f, 1.36f),
                new Vector2(.055f, 1.32f), new Vector2(.05f, 1.30f), new Vector2(.085f, 1.27f), new Vector2(.105f, 1.24f),
                new Vector2(.085f, 1.21f), new Vector2(.055f, 1.18f)
            };
            p.AddRange(BodyProfile(4));
            return Lathe("Balloon", p, 48);
        }

        // ---- 캐릭터 부품(반지름 1, 위쪽이 +y) ----
        static Mesh sphere, cone, ring, hat, crown, quad, wing;

        public static Mesh Sphere => sphere != null ? sphere : sphere = Lathe("Sphere", Arc(0f, 1f, 0f, Mathf.PI, 20), 32);
        /// <summary>몸통에 두르는 띠.</summary>
        static readonly Dictionary<int, Mesh> balls = new Dictionary<int, Mesh>();
        /// <summary>많이 그리는 곳에 쓰는 가벼운 구.</summary>
        public static Mesh Ball(int rings)
        {
            if (!balls.TryGetValue(rings, out var m)) balls[rings] = m = Lathe("Ball" + rings, Arc(0f, 1f, 0f, Mathf.PI, rings), rings * 3 / 2);
            return m;
        }
        static Mesh drop;
        /// <summary>바닥에 깔린 물방울.</summary>
        public static Mesh Drop => drop != null ? drop : drop = Lathe("Drop", new List<Vector2>
        {
            new Vector2(0f, 1.7f), new Vector2(.16f, 1.38f), new Vector2(.44f, .92f), new Vector2(.80f, .42f), new Vector2(.98f, -.06f),
            new Vector2(.86f, -.52f), new Vector2(.5f, -.86f), new Vector2(0f, -1f)
        }, 12);
        static Mesh smallBalloon, tube;
        /// <summary>던지는 물풍선용으로 정점을 줄인 풍선.</summary>
        public static Mesh SmallBalloon
        {
            get
            {
                if (smallBalloon != null) return smallBalloon;
                var p = new List<Vector2> { new Vector2(.04f, 1.38f), new Vector2(.14f, 1.4f), new Vector2(.055f, 1.31f), new Vector2(.10f, 1.24f), new Vector2(.06f, 1.18f) };
                for (int i = 1; i <= 16; i++) { float a = Mathf.PI * i / 16; p.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * BodyRadius(a)); }
                return smallBalloon = Lathe("Small Balloon", p, 22);
            }
        }
        /// <summary>납작한 물결 고리(파도).</summary>
        public static Mesh Tube => tube != null ? tube : tube = Lathe("Tube", Arc(1f, 0.16f, 0f, 2f * Mathf.PI, 12), 56);
        public static Mesh Ring => ring != null ? ring : ring = Lathe("Ring", Arc(1f, 0.1f, 0f, 2f * Mathf.PI, 14), 40);
        public static Mesh Cone => cone != null ? cone : cone = Lathe("Cone", new List<Vector2>
        {
            new Vector2(0f, 1f), new Vector2(.5f, .5f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f)
        }, 20);
        public static Mesh Hat => hat != null ? hat : hat = Lathe("Hat", new List<Vector2>
        {
            new Vector2(0f, 1f), new Vector2(.62f, 1f), new Vector2(.62f, 1f), new Vector2(.56f, .1f), new Vector2(.56f, .1f),
            new Vector2(1f, .1f), new Vector2(1f, .1f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f)
        }, 32);
        public static Mesh Crown => crown != null ? crown : crown = Lathe("Crown", new List<Vector2>
        {
            new Vector2(.86f, .6f), new Vector2(1f, .6f), new Vector2(1f, .6f), new Vector2(.9f, 0f), new Vector2(.9f, 0f), new Vector2(0f, 0f)
        }, 32);

        public static Mesh Quad => quad != null ? quad : quad = Flat("Quad",
            new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, new[] { 0, 2, 1, 0, 3, 2 });

        /// <summary>박쥐 날개 한 짝. 어깨가 원점이고 +x로 뻗는다.</summary>
        public static Mesh Wing => wing != null ? wing : wing = Flat("Wing",
            new[]
            {
                new Vector3(0f, .1f), new Vector3(.55f, .55f), new Vector3(1.3f, .35f), new Vector3(1.05f, -.3f),
                new Vector3(.8f, -.02f), new Vector3(.6f, -.4f), new Vector3(.38f, -.08f), new Vector3(.15f, -.3f)
            },
            new[] { 0, 1, 6, 0, 6, 7, 1, 4, 6, 4, 5, 6, 1, 2, 4, 2, 3, 4 });

        static Mesh Flat(string name, Vector3[] v, int[] t)
        {
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x + .5f, v[i].y + .5f);
            var m = new Mesh { name = name, vertices = v, uv = uv, triangles = t };
            var white = new Color[v.Length];
            for (int i = 0; i < v.Length; i++) white[i] = Color.white;
            m.colors = white;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static List<Vector2> Arc(float center, float radius, float from, float to, int steps)
        {
            var list = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / steps);
                list.Add(new Vector2(center + Mathf.Sin(a) * radius, Mathf.Cos(a) * radius));
            }
            return list;
        }

        internal static Mesh Lathe(string name, List<Vector2> profile, int segments)
        {
            int rings = profile.Count, stride = segments + 1;
            var v = new Vector3[rings * stride];
            var n = new Vector3[v.Length];
            var white = new Color[v.Length];
            var t = new int[(rings - 1) * segments * 6];
            for (int i = 0; i < rings; i++)
            {
                Vector2 d = profile[Mathf.Min(rings - 1, i + 1)] - profile[Mathf.Max(0, i - 1)];
                Vector2 side = new Vector2(-d.y, d.x).normalized;
                for (int j = 0; j <= segments; j++)
                {
                    float a = 2f * Mathf.PI * j / segments, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    v[i * stride + j] = new Vector3(profile[i].x * c, profile[i].y, profile[i].x * s);
                    n[i * stride + j] = new Vector3(side.x * c, side.y, side.x * s);
                    white[i * stride + j] = Color.white;
                }
            }
            int k = 0;
            for (int i = 0; i < rings - 1; i++)
                for (int j = 0; j < segments; j++)
                {
                    int a = i * stride + j, b = a + stride;
                    t[k++] = a; t[k++] = a + 1; t[k++] = b;
                    t[k++] = a + 1; t[k++] = b + 1; t[k++] = b;
                }
            var m = new Mesh { name = name, vertices = v, normals = n, colors = white, triangles = t };
            // 셰이더가 정점을 원래보다 멀리 보내므로 화면 밖 판정 범위를 넉넉히 잡는다
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
            return m;
        }
    }
}
