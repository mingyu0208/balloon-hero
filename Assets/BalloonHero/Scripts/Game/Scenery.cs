using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>땅 한 칸(가로세로 Size)에 놓을 나무, 돌, 건물을 만들어 메시 하나로 합친다.</summary>
    public sealed class Scenery
    {
        public const float Size = 20f;

        /// <summary>지나갈 수 없는 둥근 자리.</summary>
        public struct Block { public Vector2 At; public float Radius, Height; public bool Wide => Radius > 1f; }

        public readonly List<Block> Blocks = new List<Block>();
        readonly List<Block> ponds = new List<Block>();     // 지나갈 수는 있지만 물건을 놓지 않는 자리
        readonly Kit k = new Kit();
        readonly System.Random r;

        Scenery(int seed) => r = new System.Random(seed);

        public static Mesh Make(Theme theme, int seed, out List<Block> blocks)
        {
            var s = new Scenery(seed);
            theme.Build(s);
            blocks = s.Blocks;
            s.k.Grounding(0.8f, 0.62f);
            return s.k.Bake(theme.Name + seed);
        }

        // ---- 도구 ----
        float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
        static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        Color Vary(int hex, float amount = 0.12f) => C(hex) * R(1f - amount, 1f + amount);
        Vector3 Anywhere() => new Vector3(R(-Size, Size) * 0.49f, 0f, R(-Size, Size) * 0.49f);

        /// <summary>다른 큰 물건과 겹치지 않는 자리를 찾아 비켜 가야 할 곳으로 등록한다.</summary>
        bool Spot(float radius, float height, out Vector3 at, float gap = 1.6f)
        {
            for (int i = 0; i < 12; i++)
            {
                at = new Vector3(R(-1f, 1f), 0f, R(-1f, 1f)) * (Size * 0.5f - radius - 0.4f);
                bool ok = true;
                foreach (var b in Blocks) if ((b.At - new Vector2(at.x, at.z)).magnitude < b.Radius + radius + gap) { ok = false; break; }
                foreach (var b in ponds) if ((b.At - new Vector2(at.x, at.z)).magnitude < b.Radius * 1.25f + radius) { ok = false; break; }
                if (!ok) continue;
                Blocks.Add(new Block { At = new Vector2(at.x, at.z), Radius = radius, Height = height });
                return true;
            }
            at = default;
            return false;
        }

        void Grass(int count, int hexA, int hexB, float height)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = Anywhere();
                Color c = Color.Lerp(C(hexA), C(hexB), R(0f, 1f));
                if (InPond(p, 0.95f)) continue;
                for (int j = 0; j < 4; j++)
                {
                    float a = R(0f, 6.28f), h = height * R(0.6f, 1.2f);
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.05f, lean = new Vector3(R(-1f, 1f), 0f, R(-1f, 1f)) * h * 0.4f, q = p + new Vector3(R(-.14f, .14f), 0f, R(-.14f, .14f));
                    k.Blade(q, side, q + lean + Vector3.up * h, c * 0.55f, c * 1.18f);
                }
            }
        }

        void Flowers(int count, params int[] colors)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 p = Anywhere();
                float h = R(0.22f, 0.4f);
                k.Post(p, 0.018f, 0.014f, h, C(0x4E8E3A), 3, default, Kit.Leaf);
                Color c = C(colors[r.Next(colors.Length)]);
                Vector3 top = p + Vector3.up * h;
                for (int j = 0; j < 5; j++) { float a = j * 1.2566f; k.Ball(top + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.075f, new Vector3(0.06f, 0.03f, 0.06f), c, Kit.Leaf, 0.15f, 3); }
                k.Ball(top + Vector3.up * 0.02f, 0.045f, C(0xFFD84A), Kit.Leaf, 0.2f, 3);
            }
        }

        bool InPond(Vector3 p, float scale)
        {
            foreach (var b in ponds) if ((b.At - new Vector2(p.x, p.z)).magnitude < b.Radius * scale) return true;
            return false;
        }

        /// <summary>물가에 돌과 갈대가 있는 연못. chance는 이 칸에 생길 확률.</summary>
        void Pond(float chance, float size, int deep, int shallow, int bank, int stone, int reed, bool lily = false)
        {
            if (R(0f, 1f) > chance) return;
            float w = size * R(0.8f, 1.2f), room = Size * 0.5f - w * 1.4f;
            var p = new Vector3(R(-room, room), 0f, R(-room, room));
            ponds.Add(new Block { At = new Vector2(p.x, p.z), Radius = w });
            k.Pond(p, w, r, C(deep), C(shallow), C(bank));
            for (int i = 0; i < 11; i++)
            {
                float a = R(0f, 6.28f);
                k.Rock(p + new Vector3(Mathf.Cos(a), 0.02f, Mathf.Sin(a)) * w * R(1.05f, 1.22f), new Vector3(R(.7f, 1.4f), R(.5f, .9f), R(.7f, 1.4f)) * R(0.12f, 0.26f), Vary(stone), r, 4);
            }
            if (reed != 0)
                for (int i = 0; i < 26; i++)
                {
                    float a = R(0f, 1.6f) + (i % 2) * 3f, h = R(0.5f, 1.0f);
                    Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w * R(0.86f, 1.08f);
                    k.Blade(q, new Vector3(R(-1f, 1f), 0f, R(-1f, 1f)).normalized * 0.035f, q + new Vector3(R(-.2f, .2f), h, R(-.2f, .2f)), C(reed) * 0.55f, C(reed) * 1.2f);
                }
            if (lily)
                for (int i = 0; i < 5; i++)
                {
                    float a = R(0f, 6.28f), s = R(0.16f, 0.28f);
                    Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w * R(0.2f, 0.7f) + Vector3.up * 0.04f;
                    k.Post(q, s, s * 0.92f, 0.02f, Vary(0x3F9A46), 11);
                    if (i % 2 == 0) for (int j = 0; j < 6; j++) { float b = j * 1.047f; k.Ball(q + new Vector3(Mathf.Cos(b) * 0.06f, 0.07f, Mathf.Sin(b) * 0.06f), new Vector3(0.045f, 0.06f, 0.045f), C(0xFFB0D0), Kit.Still, 0.2f, 3); }
                }
        }

        void Pebbles(int count, int hex, float size)
        {
            for (int i = 0; i < count; i++) k.Rock(Anywhere(), new Vector3(R(.6f, 1.3f), R(.4f, .8f), R(.6f, 1.3f)) * size, Vary(hex), r, 3);
        }

        void Boulders(int count, int hex, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float s = size * R(0.7f, 1.3f);
                if (!Spot(s * 0.95f, s, out var p)) continue;
                k.Rock(p + Vector3.up * s * 0.3f, new Vector3(1.1f, 0.85f, 1f) * s, Vary(hex), r, 5);
                k.Rock(p + new Vector3(s * 0.8f, s * 0.08f, s * 0.3f), Vector3.one * s * 0.45f, Vary(hex), r, 4);
            }
        }

        void Tree(Vector3 p, float s, int trunk, int leafA, int leafB)
        {
            k.Post(p, 0.24f * s, 0.15f * s, 1.7f * s, Vary(trunk), 7);
            // 뿌리와 가지
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + R(-.4f, .4f); Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); k.Tube(new[] { p + d * 0.16f * s + Vector3.up * 0.34f * s, p + d * 0.32f * s + Vector3.up * 0.09f * s, p + d * 0.62f * s - Vector3.up * 0.04f }, 0.11f * s, 0.04f * s, C(trunk), C(trunk), 6, 2); }
            Color c = Color.Lerp(C(leafA), C(leafB), R(0f, 1f)), low = Color.Lerp(c, C(0x123A3A), 0.55f), high = Color.Lerp(c, C(0xF4F08A), 0.30f);
            Vector3 heart = p + Vector3.up * 2.2f * s;
            void Clump(Vector3 at, Vector3 size, int leaves) => k.Puff(p + at * s, size * s, r, heart, low, high, p.y + 1.3f * s, p.y + 3.7f * s, 7, leaves, 0.24f * s);
            Clump(new Vector3(0f, 2.4f, 0f), new Vector3(1.15f, 0.95f, 1.15f), 26);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.0472f + R(-.3f, .3f);
                Clump(new Vector3(Mathf.Cos(a) * 0.92f, 2.1f + R(-.15f, .45f), Mathf.Sin(a) * 0.92f), Vector3.one * R(0.52f, 0.74f), 18);
            }
            Clump(new Vector3(R(-.2f, .2f), 3.15f, R(-.2f, .2f)), Vector3.one * 0.78f, 24);
        }

        void Pine(Vector3 p, float s, int trunk, int leaf, int snow)
        {
            k.Post(p, 0.2f * s, 0.14f * s, 0.9f * s, C(trunk), 6);
            for (int i = 0; i < 4; i++)
            {
                float w = (1.35f - 0.29f * i) * s, y = (0.7f + 0.72f * i) * s;
                k.Post(p + Vector3.up * y, w, 0.02f, 1.25f * s, Vary(leaf, 0.06f), 9, default, Kit.Leaf);
                if (snow != 0) k.Post(p + Vector3.up * (y + 0.5f * s), w * 0.63f, 0.0f, 0.79f * s, C(snow), 9, default, Kit.Leaf);
            }
        }

        void Crystal(Vector3 p, float s, int hex, float glow)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.2566f, h = s * (i == 0 ? 2.3f : R(0.8f, 1.5f)), w = h * 0.17f;
                Vector3 tilt = i == 0 ? Vector3.zero : new Vector3(Mathf.Sin(a) * 26f, 0f, -Mathf.Cos(a) * 26f), foot = p + (i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * s * 0.35f);
                Color c = Vary(hex, 0.15f);
                k.Post(foot, w * 0.8f, w, h * 0.72f, c, 6, tilt, Kit.Still, glow);
                k.Post(foot + Quaternion.Euler(tilt) * Vector3.up * h * 0.72f, w, 0f, h * 0.28f, c * 1.15f, 6, tilt, Kit.Still, glow);
            }
        }

        // ---- 단계별 ----
        public void Meadow()
        {
            Pond(0.5f, 2.1f, 0x14688E, 0x4FB8B0, 0xA89A68, 0x9AA3A0, 0x6FAE48, true);
            for (int i = 0; i < 3; i++) if (Spot(0.45f, 4f, out var p, 3f)) Tree(p, R(0.95f, 1.35f), 0x8A5A34, 0x3F9A3A, 0x7CC244);
            Boulders(1, 0x9AA3A0, 0.6f);
            for (int i = 0; i < 4; i++) { Vector3 p = Anywhere(); Color c = Vary(0x4FA63E); for (int j = 0; j < 3; j++) k.Puff(p + new Vector3(R(-.4f, .4f), 0.2f, R(-.4f, .4f)), Vector3.one * R(0.32f, 0.48f), r, p, c * 0.5f, Color.Lerp(c, C(0xE8F080), 0.25f), 0f, 0.7f, 5, 16, 0.17f); }
            Grass(170, 0x4A8E34, 0x8CC64E, 0.3f);
            Flowers(16, 0xFF6F91, 0xFFFFFF, 0xFFC145, 0xB98CFF);
            Pebbles(5, 0xA8AFA8, 0.13f);
        }

        public void Beach()
        {
            Pond(0.7f, 2.7f, 0x0E7FA8, 0x6FE0D0, 0xD8B07C, 0xA88A7A, 0);
            for (int i = 0; i < 2; i++)
            {
                if (!Spot(0.35f, 5f, out var p, 4f)) continue;
                float lean = R(-9f, 9f), s = R(0.95f, 1.25f);
                Vector3 at = p;
                for (int j = 0; j < 6; j++) { var e = new Vector3(lean * j * 0.35f, 0f, lean * j * 0.35f); k.Post(at, (0.2f - 0.014f * j) * s, (0.165f - 0.014f * j) * s, 0.72f * s, Vary(0x9A6A42, 0.1f), 7, e); at += Quaternion.Euler(e) * Vector3.up * 0.7f * s; }
                for (int j = 0; j < 8; j++)
                {
                    float a = j * 0.785f + R(-.15f, .15f);
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), side = new Vector3(-d.z, 0f, d.x), b = at;
                    Color c = Vary(0x3E9A52, 0.15f);
                    for (int q = 0; q < 4; q++)
                    {
                        Vector3 e = at + d * (0.62f * (q + 1)) * s + Vector3.up * (0.34f * (q + 1) - 0.17f * (q + 1) * (q + 1)) * s;
                        float w0 = (0.12f + 0.18f * Mathf.Sin(q * 0.9f)) * s, w1 = q == 3 ? 0f : (0.12f + 0.18f * Mathf.Sin((q + 1) * 0.9f)) * s;
                        k.Quad(b - side * w0, b, e, e - side * w1 - Vector3.up * w1 * 0.4f, c, Kit.Leaf);
                        k.Quad(b, b + side * w0, e + side * w1 - Vector3.up * w1 * 0.4f, e, c * 0.92f, Kit.Leaf);
                        b = e;
                    }
                }
                for (int j = 0; j < 3; j++) k.Ball(at + new Vector3(Mathf.Cos(j * 2.1f) * 0.2f, -0.15f, Mathf.Sin(j * 2.1f) * 0.2f) * s, 0.15f * s, C(0x6E4426), Kit.Leaf, 0f, 5);
            }
            if (R(0f, 1f) < 0.55f && Spot(0.3f, 2.4f, out var u))
            {
                k.Post(u, 0.045f, 0.045f, 2.3f, Color.white, 6);
                int[] pick = { 0xFF5A6E, 0x38B6C8, 0xFFB52E };
                Color main = C(pick[r.Next(3)]);
                for (int j = 0; j < 10; j++)
                {
                    float a = j * 0.6283f, b = a + 0.6283f;
                    k.Tri(u + Vector3.up * 2.45f, u + new Vector3(Mathf.Cos(a) * 1.35f, 1.95f, Mathf.Sin(a) * 1.35f), u + new Vector3(Mathf.Cos(b) * 1.35f, 1.95f, Mathf.Sin(b) * 1.35f), j % 2 == 0 ? main : Color.white);
                }
                k.Box(u + new Vector3(1.5f, 0.03f, 0f), new Vector3(0.9f, 0.05f, 1.9f), main * 0.95f, new Vector3(0f, R(-20f, 20f), 0f));
            }
            Boulders(1, 0xA88A7A, 0.5f);
            Grass(14, 0x9AA84E, 0xC8C46A, 0.45f);
            for (int i = 0; i < 6; i++) { Vector3 p = Anywhere(); Color c = Vary(i % 2 == 0 ? 0xFF8A7A : 0xFFF0DC); for (int j = 0; j < 5; j++) { float a = j * 1.2566f; k.Ball(p + new Vector3(Mathf.Cos(a) * 0.1f, 0.03f, Mathf.Sin(a) * 0.1f), new Vector3(0.09f, 0.03f, 0.05f), c, Kit.Still, 0f, 3); } }
            Pebbles(6, 0xC8A890, 0.1f);
        }

        public void City()
        {
            Pond(0.35f, 1.6f, 0x182E70, 0x4668C0, 0x7A86B8, 0x5A6698, 0);
            int n = r.Next(1, 3);
            for (int i = 0; i < n; i++)
            {
                float w = R(1.6f, 2.3f), h = R(4f, 9f);
                if (!Spot(w * 1.12f, h, out var p, 3f)) continue;
                int[] walls = { 0x3E4C86, 0x54488C, 0x35608C, 0x6A4A7A };
                Color wall = C(walls[r.Next(4)]);
                k.Box(p + Vector3.up * h * 0.5f, new Vector3(w * 1.6f, h, w * 1.6f), wall);
                k.Box(p + Vector3.up * (h + 0.1f), new Vector3(w * 1.7f, 0.25f, w * 1.7f), wall * 1.25f);
                k.Box(p + new Vector3(w * 0.3f, h + 0.55f, 0.1f), new Vector3(0.7f, 0.8f, 0.7f), wall * 0.85f);
                for (int side = 0; side < 4; side++)
                    for (float y = 1.1f; y < h - 0.6f; y += 1.15f)
                        for (int x = -1; x <= 1; x++)
                        {
                            var q = Quaternion.Euler(0f, side * 90f, 0f);
                            bool on = R(0f, 1f) < 0.5f;
                            Vector3 c = p + q * new Vector3(x * w * 0.48f, y, w * 0.8f + 0.012f), rx = q * Vector3.right * w * 0.15f, uy = Vector3.up * 0.32f;
                            k.Quad(c - rx - uy, c + rx - uy, c + rx + uy, c - rx + uy, on ? C(0xFFD27A) : C(0x26305E), Kit.Still, on ? 0.9f : 0f);
                        }
            }
            for (int i = 0; i < 2; i++)
            {
                if (!Spot(0.22f, 3.4f, out var p)) continue;
                k.Post(p, 0.16f, 0.1f, 0.3f, C(0x2A3360), 8).Post(p, 0.055f, 0.045f, 3.1f, C(0x2A3360), 6);
                k.Ball(p + Vector3.up * 3.25f, 0.24f, C(0xFFE6A0), Kit.Still, 1f, 6);
                k.Post(p + Vector3.up * 3.42f, 0.28f, 0.04f, 0.16f, C(0x2A3360), 8);
            }
            if (Spot(0.5f, 1.5f, out var t)) { k.Box(t + Vector3.up * 0.25f, new Vector3(1.1f, 0.5f, 1.1f), C(0x7A86B8)); k.Ball(t + Vector3.up * 1f, new Vector3(0.62f, 0.7f, 0.62f), C(0x3E8E7A), Kit.Leaf, 0f, 7); }
            if (Spot(0.6f, 0.8f, out var b)) { k.Box(b + Vector3.up * 0.45f, new Vector3(1.4f, 0.1f, 0.45f), C(0xA0784E)); k.Box(b + new Vector3(-.55f, .2f, 0f), new Vector3(.1f, .4f, .4f), C(0x2A3360)); k.Box(b + new Vector3(.55f, .2f, 0f), new Vector3(.1f, .4f, .4f), C(0x2A3360)); }
        }

        public void Mushrooms()
        {
            Pond(0.6f, 2.0f, 0x2A2E8E, 0x4FD8C8, 0x5A6A6A, 0x5A6A8A, 0x5ADAA0, true);
            int[] caps = { 0xE8487A, 0x5A7CF0, 0xF09A3A, 0xA85AE0 };
            for (int i = 0; i < 4; i++)
            {
                float s = i < 2 ? R(1.1f, 1.7f) : R(0.5f, 0.8f);
                if (!Spot(0.32f * s, 2.4f * s, out var p, 2.2f)) continue;
                Color c = C(caps[r.Next(4)]);
                k.Post(p, 0.32f * s, 0.2f * s, 1.7f * s, C(0xF2E2D0), 9);
                k.Ball(p + Vector3.up * 1.7f * s, new Vector3(1.15f, 0.12f, 1.15f) * s, C(0xF6D8C8), Kit.Still, 0.25f, 7);
                k.Ball(p + Vector3.up * 1.78f * s, new Vector3(1.25f, 0.72f, 1.25f) * s, c, Kit.Still, 0.12f, 9);
                for (int j = 0; j < 7; j++)
                {
                    float a = j * 0.9f + R(0f, .3f), e = j == 0 ? 0.05f : R(0.45f, 0.95f);
                    Vector3 d = new Vector3(Mathf.Sin(e) * Mathf.Cos(a) * 1.25f, Mathf.Cos(e) * 0.72f, Mathf.Sin(e) * Mathf.Sin(a) * 1.25f) * s;
                    k.Ball(p + Vector3.up * 1.78f * s + d, new Vector3(0.17f, 0.1f, 0.17f) * s, C(0xFFF6E0), Kit.Still, 0.55f, 4);
                }
            }
            for (int i = 0; i < 9; i++) { Vector3 p = Anywhere(); float s = R(0.12f, 0.24f); k.Post(p, 0.05f, 0.04f, s * 1.4f, C(0xE8E0F0), 5); k.Ball(p + Vector3.up * s * 1.4f, new Vector3(s, s * 0.6f, s), C(0x7CFFD8), Kit.Still, 0.85f, 5); }
            Boulders(1, 0x5A6A8A, 0.5f);
            Grass(44, 0x3E8E78, 0x7ADAA0, 0.42f);
        }

        public void Ice()
        {
            Pond(0.65f, 2.6f, 0x3E8CC8, 0xA8E0F8, 0xF2F8FF, 0xC8DCF0, 0);
            for (int i = 0; i < 3; i++) if (Spot(0.45f, 4f, out var p, 2.6f)) Pine(p, R(0.9f, 1.35f), 0x7A5A4A, 0x3E8488, 0xF6FBFF);
            if (Spot(0.8f, 2.4f, out var q)) Crystal(q, R(0.9f, 1.4f), 0x7CD0F8, 0.3f);
            if (R(0f, 1f) < 0.4f && Spot(0.6f, 1.7f, out var m))
            {
                k.Ball(m + Vector3.up * 0.5f, 0.6f, C(0xF4F9FF), Kit.Still, 0f, 9).Ball(m + Vector3.up * 1.35f, 0.42f, C(0xF4F9FF), Kit.Still, 0f, 8);
                k.Post(m + new Vector3(0f, 1.36f, 0.4f), 0.07f, 0f, 0.36f, C(0xFF8A2E), 6, new Vector3(90f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2) k.Ball(m + new Vector3(s * 0.15f, 1.48f, 0.37f), 0.05f, C(0x20242E), Kit.Still, 0f, 4);
                k.Post(m + Vector3.up * 1.68f, 0.3f, 0.26f, 0.35f, C(0xE0485A), 9);
            }
            for (int i = 0; i < 6; i++) { Vector3 p = Anywhere(); float s = R(0.5f, 1.2f); k.Ball(p + Vector3.down * 0.12f * s, new Vector3(s, 0.34f * s, s * 0.8f), C(0xF2F8FF), Kit.Still, 0f, 6); }
            Pebbles(6, 0xA8C8E8, 0.16f);
        }

        public void Desert()
        {
            Pond(0.3f, 2.2f, 0x147E92, 0x62D0B0, 0xC89458, 0xC89460, 0x7AA850);
            for (int i = 0; i < 2; i++)
            {
                if (!Spot(0.4f, 2.6f, out var p, 2.4f)) continue;
                float s = R(0.9f, 1.3f);
                Color c = Vary(0x4E9A56);
                k.Post(p, 0.3f * s, 0.28f * s, 1.9f * s, c, 9).Ball(p + Vector3.up * 1.9f * s, 0.285f * s, c, Kit.Still, 0f, 7);
                for (int d = -1; d <= 1; d += 2)
                {
                    float y = R(0.7f, 1.1f) * s;
                    k.Post(p + Vector3.up * y, 0.17f * s, 0.17f * s, 0.62f * s, c, 7, new Vector3(0f, 0f, -90f * d));
                    k.Ball(p + new Vector3(d * 0.62f * s, y, 0f), 0.18f * s, c, Kit.Still, 0f, 6).Post(p + new Vector3(d * 0.62f * s, y, 0f), 0.17f * s, 0.15f * s, 0.6f * s, c, 7).Ball(p + new Vector3(d * 0.62f * s, y + 0.6f * s, 0f), 0.155f * s, c, Kit.Still, 0f, 6);
                }
                k.Ball(p + Vector3.up * 2.2f * s, 0.11f * s, C(0xFF6FA0), Kit.Still, 0.2f, 5);
            }
            for (int i = 0; i < 2; i++)
            {
                if (!Spot(0.55f, 3f, out var p, 2f)) continue;
                float h = R(1.2f, 3.4f);
                Color c = Vary(0xE0C08A, 0.08f);
                k.Box(p + Vector3.up * 0.15f, new Vector3(1.15f, 0.3f, 1.15f), c * 0.95f).Post(p + Vector3.up * 0.3f, 0.42f, 0.36f, h, c, 10);
                if (R(0f, 1f) < 0.6f) k.Box(p + Vector3.up * (h + 0.4f), new Vector3(1f, 0.24f, 1f), c * 1.04f); else k.Post(p + new Vector3(1.2f, 0.36f, 0.2f), 0.36f, 0.36f, 1.4f, c, 10, new Vector3(0f, R(0f, 90f), 90f));
            }
            Boulders(1, 0xC89460, 0.8f);
            Grass(10, 0xB89A4E, 0xD8C070, 0.35f);
            Pebbles(9, 0xD0A070, 0.13f);
        }

        public void Swamp()
        {
            Pond(1f, 1.9f, 0x23443C, 0x6E9470, 0x4E5238, 0x6A7468, 0x7A8A4A, true);
            Pond(0.6f, 1.2f, 0x23443C, 0x6E9470, 0x4E5238, 0x6A7468, 0x7A8A4A);
            for (int i = 0; i < 3; i++)
            {
                if (!Spot(0.4f, 4f, out var p, 2.6f)) continue;
                float s = R(0.9f, 1.3f);
                Color c = Vary(0x55483E);
                k.Post(p, 0.32f * s, 0.16f * s, 2.3f * s, c, 7, new Vector3(R(-8f, 8f), 0f, R(-8f, 8f)));
                for (int j = 0; j < 5; j++)
                {
                    var e = new Vector3(R(30f, 62f), j * 72f + R(-20f, 20f), 0f);
                    Vector3 b = p + Vector3.up * R(1.4f, 2.2f) * s;
                    k.Post(b, 0.09f * s, 0.05f * s, 1.05f * s, c, 5, e);
                    Vector3 tip = b + Quaternion.Euler(e) * Vector3.up * 1.05f * s;
                    k.Post(tip, 0.05f * s, 0f, 0.7f * s, c, 4, e + new Vector3(-30f, 25f, 0f));
                    k.Post(tip, 0.02f, 0.05f, 0.6f * s, C(0x7A8E5A), 4, new Vector3(180f, 0f, 0f), Kit.Leaf);
                }
            }
            if (Spot(0.5f, 1.3f, out var t)) { Color c = Vary(0x8A9490); var e = new Vector3(R(-6f, 6f), R(0f, 360f), R(-9f, 9f)); k.Box(t + Vector3.up * 0.55f, new Vector3(0.85f, 1.1f, 0.24f), c, e); k.Ball(t + Quaternion.Euler(e) * Vector3.up * 1.1f, new Vector3(0.42f, 0.3f, 0.13f), c, Kit.Still, 0f, 6); }
            for (int i = 0; i < 8; i++) { Vector3 p = Anywhere(); k.Post(p, 0.02f, 0.015f, 0.9f, C(0x7A8A4A), 3, default, Kit.Leaf).Post(p + Vector3.up * 0.8f, 0.055f, 0.05f, 0.3f, C(0x6A4428), 6, default, Kit.Leaf); }
            Grass(46, 0x4E6A3A, 0x8A9A58, 0.48f);
            for (int i = 0; i < 3; i++) k.Ball(Anywhere() + Vector3.up * R(0.8f, 1.8f), 0.05f, C(0xD8FF8A), Kit.Leaf, 1f, 4);
        }

        public void Lava()
        {
            for (int i = 0; i < 3; i++)
            {
                float s = R(0.6f, 1.2f);
                if (!Spot(s * 0.8f, 3f * s, out var p, 2.2f)) continue;
                for (int j = 0; j < 3; j++) k.Post(p + new Vector3(R(-.4f, .4f), 0f, R(-.4f, .4f)) * s, 0.62f * s, 0.03f, R(1.6f, 3.4f) * s, Vary(0x43303A, 0.15f), 6, new Vector3(R(-13f, 13f), R(0f, 60f), R(-13f, 13f)));
            }
            if (Spot(1.1f, 1.4f, out var v))
            {
                k.Post(v, 1.25f, 0.55f, 1.2f, Vary(0x4E3238), 10).Post(v + Vector3.up * 1.12f, 0.5f, 0.45f, 0.1f, C(0xFFA63A), 10, default, Kit.Still, 1f);
                for (int j = 0; j < 4; j++) { float a = j * 1.57f + 0.4f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), q = new Vector3(-d.z, 0f, d.x) * 0.09f; k.Quad(v + d * 0.57f + Vector3.up * 1.2f - q, v + d * 0.57f + Vector3.up * 1.2f + q, v + d * 1.27f + Vector3.up * 0.02f + q * 1.6f, v + d * 1.27f + Vector3.up * 0.02f - q * 1.6f, C(0xFF7A1E), Kit.Still, 1f); }
            }
            Boulders(1, 0x584048, 0.6f);
            Pebbles(12, 0x5E444A, 0.18f);
            for (int i = 0; i < 5; i++) k.Rock(Anywhere(), Vector3.one * R(0.09f, 0.18f), C(0xFF8A2E), r, 3, 0.25f, 0.95f);
        }

        public void Space()
        {
            Pond(0.4f, 1.8f, 0x3A1E90, 0x5AE0FF, 0x7A74B8, 0x6E6AAE, 0);
            int[] colors = { 0x5AE0FF, 0xFF7AD0, 0xA08AFF };
            for (int i = 0; i < 3; i++) if (Spot(0.7f, 2.4f, out var p, 2.4f)) Crystal(p, R(0.7f, 1.5f), colors[r.Next(3)], 0.55f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = Anywhere() * 0.9f + Vector3.up * R(4.5f, 8f);
                float s = R(0.4f, 0.9f);
                k.Rock(p, new Vector3(1.2f, 0.7f, 1f) * s, Vary(0x7A74B8), r, 5);
                k.Rock(p + new Vector3(s, 0.4f * s, 0f), Vector3.one * s * 0.3f, Vary(0x7A74B8), r, 3);
            }
            for (int i = 0; i < 4; i++) { Vector3 p = Anywhere(); float w = R(0.5f, 1.2f); k.Add(MeshFactory.Ring, p, new Vector3(w, w * 0.9f, w), Vary(0x6A66A8)); }
            if (R(0f, 1f) < 0.35f && Spot(0.6f, 3f, out var f))
            {
                k.Ball(f + Vector3.up * 1.5f, new Vector3(0.5f, 1.3f, 0.5f), C(0xF2F4FF), Kit.Still, 0f, 10).Post(f + Vector3.up * 2.45f, 0.35f, 0f, 0.7f, C(0xFF5A6E), 10).Ball(f + new Vector3(0f, 1.8f, 0.4f), new Vector3(0.2f, 0.2f, 0.12f), C(0x5AE0FF), Kit.Still, 0.8f, 7);
                for (int j = 0; j < 3; j++) k.Box(f + Quaternion.Euler(0f, j * 120f, 0f) * new Vector3(0f, 0.45f, 0.55f), new Vector3(0.1f, 0.9f, 0.5f), C(0xFF5A6E), new Vector3(0f, j * 120f, 0f));
            }
            Boulders(1, 0x6E6AAE, 0.6f);
            Pebbles(9, 0x8A86C8, 0.14f);
        }

        public void Castle()
        {
            Pond(0.35f, 1.8f, 0x4A0A2A, 0xC02850, 0x4A3450, 0x5A4260, 0);
            if (Spot(1.2f, 7f, out var t, 2.6f))
            {
                float h = R(4f, 7f);
                Color c = Vary(0x4A3450);
                k.Post(t, 1.15f, 0.95f, h, c, 10).Post(t + Vector3.up * h, 1.25f, 1.25f, 0.5f, c * 1.2f, 10).Post(t + Vector3.up * (h + 0.5f), 1.3f, 0f, 2f, C(0x8A1E3C), 10);
                for (int j = 0; j < 4; j++) { var q = Quaternion.Euler(0f, j * 90f, 0f); k.Box(t + q * new Vector3(0f, h * 0.62f, 1.0f), new Vector3(0.34f, 0.8f, 0.12f), C(0xFF5A4E), new Vector3(0f, j * 90f, 0f), 1f); }
            }
            for (int i = 0; i < 2; i++)
            {
                if (!Spot(0.35f, 2.2f, out var p)) continue;
                k.Post(p, 0.22f, 0.12f, 1.6f, C(0x3A2A40), 7).Post(p + Vector3.up * 1.55f, 0.12f, 0.34f, 0.3f, C(0x5A4460), 8);
                k.Ball(p + Vector3.up * 2.0f, new Vector3(0.22f, 0.36f, 0.22f), C(0xFF8A2E), Kit.Leaf, 1f, 6).Ball(p + Vector3.up * 1.95f, new Vector3(0.12f, 0.22f, 0.24f), C(0xFFE07A), Kit.Leaf, 1f, 5);
            }
            for (int i = 0; i < 2; i++)
            {
                if (!Spot(0.6f, 2f, out var p)) continue;
                float h = R(1f, 2.2f);
                k.Box(p + Vector3.up * h * 0.5f, new Vector3(1.1f, h, 0.7f), Vary(0x5A4260), new Vector3(0f, R(0f, 180f), 0f));
                for (int j = 0; j < 3; j++) k.Rock(p + new Vector3(R(-1f, 1f), 0.1f, R(-.9f, .9f)), Vector3.one * R(.16f, .32f), Vary(0x5A4260), r, 3);
            }
            for (int i = 0; i < 6; i++) k.Post(Anywhere(), 0.13f, 0f, R(0.4f, 0.9f), Vary(0x2E1C34), 5, new Vector3(R(-20f, 20f), 0f, R(-20f, 20f)));
            Pebbles(8, 0x6A5070, 0.14f);
        }
    }
}
