using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>파도, 물 왕관, 물줄기, 땅에 퍼지는 거품을 만든다.</summary>
    public static class Surf
    {
        static readonly int RId = Shader.PropertyToID("_R"), HId = Shader.PropertyToID("_H"), WId = Shader.PropertyToID("_W"), FadeId = Shader.PropertyToID("_Fade"),
            SeedId = Shader.PropertyToID("_Seed"), SpikeId = Shader.PropertyToID("_Spike"), TId = Shader.PropertyToID("_T"), ColorId = Shader.PropertyToID("_Color"), IceId = Shader.PropertyToID("_Ice");
        static MaterialPropertyBlock block;
        static Material surge, ripple, stream, orb, bubble;
        static Mesh wave, crown;

        static Material Surge => surge != null ? surge : surge = Materials.Create("Surge");
        static Material Ripple => ripple != null ? ripple : ripple = Materials.Create("Ripple");
        static Material Stream => stream != null ? stream : stream = Materials.Create("Stream");
        public static Material Orb => orb != null ? orb : orb = Materials.Create("Liquid");
        public static Material Bubble
        {
            get
            {
                if (bubble != null) return bubble;
                bubble = Materials.Create("Liquid");
                bubble.SetFloat("_Body", 0f);
                bubble.SetFloat("_Wobble", 0.02f);
                return bubble;
            }
        }

        /// <summary>앞으로 말리는 파도의 단면을 한 바퀴 돌린 메시. 크기는 셰이더가 정한다.</summary>
        static Mesh Build(int around, int smooth)
        {
            Vector2[] p =
            {
                new Vector2(-2.3f, 0f), new Vector2(-1.5f, 0.10f), new Vector2(-0.85f, 0.38f), new Vector2(-0.35f, 0.78f), new Vector2(0.06f, 1f), new Vector2(0.42f, 0.95f),
                new Vector2(0.66f, 0.72f), new Vector2(0.62f, 0.52f), new Vector2(0.42f, 0.60f), new Vector2(0.18f, 0.52f), new Vector2(0.10f, 0.28f), new Vector2(0.32f, 0f)
            };
            var line = new List<Vector2>();
            for (int i = 0; i < p.Length - 1; i++)
                for (int j = 0; j < smooth; j++)
                {
                    float k = (float)j / smooth;
                    Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
                    line.Add(0.5f * (2f * b + (c - a) * k + (2f * a - 5f * b + 4f * c - d) * k * k + (3f * b - a - 3f * c + d) * k * k * k));
                }
            line.Add(p[p.Length - 1]);
            int rows = line.Count, stride = around + 1;
            var v = new Vector3[rows * stride]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length];
            var t = new int[(rows - 1) * around * 6];
            for (int i = 0; i < rows; i++)
            {
                Vector2 d = (line[Mathf.Min(rows - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
                for (int j = 0; j <= around; j++)
                {
                    int q = i * stride + j;
                    v[q] = new Vector3(line[i].x, Mathf.Max(0f, line[i].y), (float)i / (rows - 1));
                    n[q] = new Vector3(-d.y, d.x, 0f);
                    uv[q] = new Vector2(j * Mathf.PI * 2f / around, 0f);
                }
            }
            for (int i = 0, k = 0; i < rows - 1; i++)
                for (int j = 0; j < around; j++)
                {
                    int a = i * stride + j, b = a + stride;
                    t[k++] = a; t[k++] = a + 1; t[k++] = b; t[k++] = a + 1; t[k++] = b + 1; t[k++] = b;
                }
            return new Mesh { name = "Wave", vertices = v, normals = n, uv = uv, triangles = t, bounds = new Bounds(Vector3.zero, new Vector3(24f, 12f, 24f)) };
        }

        public static MeshRenderer Wave(Transform parent, Vector3 at, bool small)
            => Parts.Add(parent, small ? crown != null ? crown : crown = Build(44, 1) : wave != null ? wave : wave = Build(120, 2), Surge, at, Vector3.one);

        public static void SetWave(Renderer r, float radius, float height, float width, float fade, float seed, float spike)
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetFloat(RId, radius); block.SetFloat(HId, height); block.SetFloat(WId, width);
            block.SetFloat(FadeId, fade); block.SetFloat(SeedId, seed); block.SetFloat(SpikeId, spike);
            r.SetPropertyBlock(block);
        }

        /// <summary>땅에 깔린 거품 고리.</summary>
        public static MeshRenderer Puddle(Transform parent, float radius)
            => Parts.Add(parent, MeshFactory.Quad, Ripple, Vector3.zero, Vector3.one * radius * 2f, new Vector3(90f, 0f, 0f));

        public static void SetPuddle(Renderer r, Color c, float t, float seed, float ice = 0f)
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetColor(ColorId, c); block.SetFloat(TId, t); block.SetFloat(SeedId, seed); block.SetFloat(IceId, ice);
            r.SetPropertyBlock(block);
        }

        /// <summary>움직이는 것 뒤에 물줄기를 남긴다.</summary>
        public static TrailRenderer Trail(Transform on, float width, float seconds, Color c)
        {
            var t = Parts.Pivot("Trail", on, Vector3.zero).gameObject.AddComponent<TrailRenderer>();
            t.sharedMaterial = Stream;
            t.time = seconds;
            t.minVertexDistance = 0.12f;
            t.widthMultiplier = width;
            t.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0.8f), new Keyframe(1f, 0.1f));
            t.startColor = t.endColor = c;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.receiveShadows = false;
            return t;
        }
    }
}
