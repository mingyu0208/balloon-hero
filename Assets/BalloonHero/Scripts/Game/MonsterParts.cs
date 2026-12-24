using UnityEngine;

namespace BalloonHero
{
    /// <summary>챕터 몬스터에 붙이는 부품: 귀, 더듬이, 날개, 집게, 모자, 갑옷. 모두 얼굴이 -z를 본다.</summary>
    public static partial class VillainShape
    {
        static Color Rgb(int hex, float gloss = 1f) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, gloss);
        static float WingOf(int s) => s < 0 ? Kit.WingR : Kit.WingL;

        /// <summary>from에서 to로 뻗은 납작하고 둥근 잎. 깃털, 꽃잎, 곤충 날개, 지느러미에 쓴다.</summary>
        static void Leaf(Kit k, Vector3 from, Vector3 to, float width, float thick, Vector3 normal, Color root, Color tip, float part = Kit.Still, float glow = 0f, int rings = 7)
        {
            Vector3 d = to - from;
            var at = Matrix4x4.TRS((from + to) * 0.5f, Quaternion.LookRotation(d, normal), V(width, thick, d.magnitude * 0.5f));
            k.Paint(MeshFactory.Ball(k.Lite ? 5 : rings), at, p => Mix(root, tip, p.z * 0.5f + 0.5f), part, glow);
        }

        /// <summary>좌우 대칭인 귀. 안쪽 색이 앞을 본다.</summary>
        static void Ears(Kit k, Vector3 root, Vector3 mid, Vector3 tip, float width, float end, Color outer, Color inner, float flat = 0.45f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 M(Vector3 p, float z = 0f) => V(p.x * s, p.y, p.z + z);
                k.Tube(new[] { M(root), M(mid), M(tip) }, width, end, outer, outer, 9, 4, flat);
                Vector3 a = Vector3.Lerp(root, mid, 0.35f), b = Vector3.Lerp(mid, tip, 0.65f);
                k.Tube(new[] { M(a, -width * 0.42f), M(mid, -width * 0.42f), M(b, -width * 0.36f) }, width * 0.58f, end * 0.6f, inner, inner, 7, 3, flat);
            }
        }

        static void Antennae(Kit k, Color stem, Color ball, float glow = 0f, float spread = 0.42f, float size = 0.10f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { V(s * 0.24f, 0.85f, -0.15f), V(s * spread * 0.85f, 1.18f, -0.12f), V(s * spread * 1.25f, 1.42f, -0.34f) }, 0.05f, 0.035f, stem, stem, 6, 4);
                k.Ball(V(s * spread * 1.25f, 1.44f, -0.36f), size, ball, Kit.Still, glow, 8);
            }
        }

        static void FeatherWings(Kit k, Color root, Color tip, float span = 1f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float part = WingOf(s);
                Vector3 a = V(s * 0.72f, 0.18f, 0.12f);
                for (int i = 0; i < 6; i++)
                {
                    float turn = (52f - i * 21f) * Mathf.Deg2Rad, len = (1.28f - 0.10f * i) * span;
                    Vector3 d = V(s * Mathf.Cos(turn), Mathf.Sin(turn), 0.05f * i);
                    Leaf(k, a, a + d * len, 0.16f, 0.04f, Vector3.forward, root, tip, part, 0f, 6);
                    if (i < 5) Leaf(k, a - Vector3.forward * 0.05f, a + d * len * 0.55f - Vector3.forward * 0.06f, 0.15f, 0.045f, Vector3.forward, root, Mix(root, Color.white, 0.25f), part, 0f, 5);
                }
                k.Tube(new[] { a, a + V(s * 0.35f, 0.36f, -0.05f), a + V(s * 0.72f, 0.78f, 0f) }, 0.13f, 0.05f, root, root, 7, 3, 1f, part);
            }
        }

        /// <summary>곤충 날개 두 쌍. 나비처럼 넓게도, 벌처럼 좁게도 만든다.</summary>
        static void InsectWings(Kit k, Color root, Color tip, float wide, float glow, Color? spot = null)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float part = WingOf(s);
                Vector3 a = V(s * 0.66f, 0.25f, 0.22f), up = V(s * 1.75f, 1.15f, 0.30f), low = V(s * 1.45f, -0.55f, 0.34f);
                Leaf(k, a, up, wide, 0.03f, Vector3.forward, root, tip, part, glow, 9);
                Leaf(k, a, low, wide * 0.8f, 0.03f, Vector3.forward, root, tip, part, glow, 9);
                if (!spot.HasValue) continue;
                k.Ball(Vector3.Lerp(a, up, 0.70f) - Vector3.forward * 0.03f, V(wide * 0.42f, wide * 0.42f, 0.03f), spot.Value, part, 0.6f, 8);
                k.Ball(Vector3.Lerp(a, low, 0.66f) - Vector3.forward * 0.03f, V(wide * 0.32f, wide * 0.32f, 0.03f), spot.Value, part, 0.6f, 8);
            }
        }

        static void BatWings(Kit k, Color membrane, Color edge, Color bone, float scale = 1f, float glow = 0f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float part = WingOf(s);
                var root = Matrix4x4.TRS(V(s * 0.78f, 0.2f, 0.18f), Quaternion.identity, V(s * 1.15f, 1.25f, 1f) * scale);
                k.Paint(MeshFactory.Wing, root, p => Kit.Shine(Mix(membrane, edge, p.x * 0.7f), 0.8f), part, glow);
                Vector3 At(float x, float y) => root.MultiplyPoint3x4(V(x, y, 0f));
                Vector3 wrist = At(0.55f, 0.55f);
                k.Tube(new[] { At(-0.1f, 0.05f), At(0.25f, 0.42f), wrist }, 0.085f * scale, 0.06f * scale, bone, bone, 6, 3, 1f, part);
                foreach (var e in new[] { At(1.3f, 0.35f), At(1.05f, -0.3f), At(0.6f, -0.4f), At(0.15f, -0.3f) }) k.Tube(new[] { wrist, Vector3.Lerp(wrist, e, 0.5f) + Vector3.up * 0.04f, e }, 0.055f * scale, 0.02f, bone, bone, 5, 3, 1f, part);
            }
        }

        static void Dangle(Kit k, Color leg, Color claw)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { V(s * 0.28f, -0.82f, 0f), V(s * 0.30f, -1.04f, -0.04f) }, 0.08f, 0.07f, leg, leg, 6, 2);
                for (int i = -1; i <= 1; i++) k.Tube(new[] { V(s * 0.30f, -1.05f, -0.04f), V(s * 0.30f + i * 0.09f, -1.13f, -0.16f), V(s * 0.30f + i * 0.11f, -1.24f, -0.18f) }, 0.055f, 0.01f, leg, claw, 5, 2);
            }
        }

        static void Beak(Kit k, float y, float width, float length, Color upper, Color lower, bool hook = false)
        {
            Vector3 a = k.On(0f, y, 0.94f), b = V(0f, a.y - 0.02f, a.z - length * 0.6f), c = V(0f, a.y - (hook ? 0.26f : 0.08f), a.z - length);
            k.Tube(new[] { a, b, c }, width, 0.02f, upper, upper, 10, 5, 1.25f);
            k.Tube(new[] { a + V(0f, -width * 0.65f, 0.02f), b + V(0f, -width * 0.75f, length * 0.22f) }, width * 0.65f, 0.03f, lower, lower, 8, 3, 1.3f);
            for (int s = -1; s <= 1; s += 2) k.Ball(Vector3.Lerp(a, b, 0.55f) + V(s * width * 0.75f, width * 0.35f, 0f), 0.028f, Ink, Kit.Still, 0f, 5);
        }

        /// <summary>앞으로 나온 주둥이와 콧구멍, 이빨.</summary>
        static void Snout(Kit k, float y, Vector3 size, Color c, int teeth)
        {
            Vector3 at = k.On(0f, y, 0.92f) + Vector3.back * size.z * 0.5f;
            k.Ball(at, size, c, Kit.Still, 0f, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(at + V(s * size.x * 0.38f, size.y * 0.72f, -size.z * 0.62f), size.x * 0.13f, Mix(c, Ink, 0.7f), Kit.Still, 0f, 6);
                for (int i = 0; i < teeth; i++)
                {
                    float a = (20f + i * 80f / teeth) * Mathf.Deg2Rad;
                    Vector3 p = at + V(s * Mathf.Sin(a) * size.x * 0.96f, -size.y * 0.10f, -Mathf.Cos(a) * size.z * 0.96f);
                    k.Tube(new[] { p, p + Vector3.down * 0.13f }, 0.045f, 0.008f, Tooth, Tooth, 6, 1, 1f, Kit.Still, 0.2f);
                }
            }
            for (int i = 0; i < 9; i++)
            {
                // 다문 입선
                float a = (i - 4) * 0.33f;
                k.Ball(at + V(Mathf.Sin(a) * size.x * 0.985f, -size.y * 0.10f, -Mathf.Cos(a) * size.z * 0.985f), V(0.07f, 0.02f, 0.05f), Mix(c, Ink, 0.75f), Kit.Still, 0f, 5);
            }
        }

        static void Whiskers(Kit k, Color c)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = -1; i <= 1; i++) k.Tube(new[] { k.On(s * 0.30f, -0.12f + i * 0.05f, 1.02f), k.On(s * 0.62f, -0.12f + i * 0.13f, 1.22f) }, 0.016f, 0.006f, c, c, 4, 1);
        }

        static void Stripes(Kit k, Color c, params float[] at) { foreach (float a in at) k.Band(a - 6f, a + 6f, 0.012f, c); }

        static void Spots(Kit k, Color c, float size, float glow, params float[] xy)
        { for (int i = 0; i < xy.Length; i += 2) k.Decal(Kit.Oval(xy[i], xy[i + 1], size, size, 12), 1.014f, c, c, glow); }

        /// <summary>등과 머리에 돋은 가시나 돌기.</summary>
        static void Spines(Kit k, int count, float width, float length, Color root, Color tip, float glow = 0f, bool front = false)
        {
            if (k.Lite) count = count * 2 / 3;
            for (int i = 0; i < count; i++)
            {
                float y = 0.95f - 1.35f * (i + 0.5f) / count, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
                var d = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                if (!front && d.z < 0.05f && y < 0.72f) d.z = Mathf.Abs(d.z) + 0.12f;
                d.Normalize();
                Vector3 p = d * k.Shape(Mathf.Acos(d.y)) * 0.95f;
                k.Tube(new[] { p, p + (d + V(0f, 0.15f, 0.25f)).normalized * length }, width, width * 0.08f, root, tip, 6, 1, 1f, Kit.Still, glow);
            }
        }

        /// <summary>갓 모양 버섯. 점박이.</summary>
        static void MushroomCap(Kit k, Vector3 at, float wide, float high, Color cap, Color spot, Color gill, float glow = 0f)
        {
            var m = Matrix4x4.TRS(at, Quaternion.Euler(-7f, 0f, 4f), V(wide, high, wide));
            k.Paint(MeshFactory.Cap(100f), m, p => Kit.Shine(Mix(Mix(cap, Ink, 0.3f), Mix(cap, Color.white, 0.12f), p.y), 2f));
            k.Add(MeshFactory.Ball(k.Lite ? 6 : 10), m * Matrix4x4.TRS(V(0f, -0.10f, 0f), Quaternion.identity, V(0.96f, 0.14f, 0.96f)), gill);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, e = i == 0 ? 0.1f : 0.45f + 0.10f * (i % 4) + 0.2f * (i % 2);
                var d = V(Mathf.Sin(e) * Mathf.Cos(a), Mathf.Cos(e), Mathf.Sin(e) * Mathf.Sin(a));
                float s = 0.10f + 0.05f * (i % 3);
                k.Add(MeshFactory.Ball(k.Lite ? 4 : 7), m * Matrix4x4.TRS(d * 0.985f, Quaternion.FromToRotation(Vector3.up, d), V(s, 0.045f, s)), spot, Kit.Still, glow);
            }
        }

        /// <summary>뾰족하고 끝이 휜 모자(마녀, 마법사).</summary>
        static void PointHat(Kit k, Color felt, Color band, Color buckle, bool brim, float glow = 0f)
        {
            var old = k.Root;
            k.Root = old * Matrix4x4.TRS(V(0f, 0.66f, 0.02f), Quaternion.Euler(4f, 0f, -6f), Vector3.one);
            if (brim) k.Ball(Vector3.zero, V(1.02f, 0.07f, 1.02f), felt, Kit.Still, 0f, 10);
            k.Tube(new[] { V(0f, 0f, 0f), V(0f, 0.55f, 0.02f), V(0.12f, 1.0f, 0.10f), V(0.44f, 1.22f, 0.18f) }, 0.64f, 0.03f, felt, Mix(felt, Color.white, 0.12f), 14, 5);
            k.Add(MeshFactory.Ring, V(0f, 0.12f, 0f), V(0.60f, 1.1f, 0.60f), band);
            k.Ball(V(0f, 0.14f, -0.64f), V(0.13f, 0.12f, 0.05f), buckle, Kit.Still, glow, 7);
            k.Root = old;
        }

        static void Scarf(Kit k, Color a, Color b)
        {
            k.Band(100f, 114f, 0.10f, a);
            k.Tube(new[] { k.On(0.42f, -0.36f, 1.08f), k.On(0.50f, -0.62f, 1.18f), k.On(0.46f, -0.86f, 1.22f) }, 0.13f, 0.12f, a, b, 7, 3, 0.4f);
        }

        /// <summary>집게발. 팔 부위라서 걸을 때 함께 흔들린다.</summary>
        static void Pincers(Kit k, Color c, Color tip, float size)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float part = s < 0 ? Kit.ArmR : Kit.ArmL;
                Vector3 e = V(s * 1.22f, -0.22f, -0.10f), h = V(s * 1.26f, 0.10f, -0.42f);
                k.Tube(new[] { V(s * 0.84f, -0.10f, -0.05f), e, h }, 0.14f, 0.12f, c, c, 8, 3, 1f, part);
                k.Ball(h + V(0f, 0.12f * size, -0.08f), V(0.25f, 0.26f, 0.20f) * size, c, part, 0f, 9);
                k.Tube(new[] { h + V(-s * 0.12f, 0.24f, -0.10f) * size, h + V(-s * 0.26f, 0.48f, -0.18f) * size, h + V(-s * 0.06f, 0.72f, -0.26f) * size }, 0.14f * size, 0.02f, c, tip, 8, 4, 1f, part);
                k.Tube(new[] { h + V(s * 0.12f, 0.24f, -0.10f) * size, h + V(s * 0.25f, 0.42f, -0.18f) * size, h + V(s * 0.08f, 0.62f, -0.28f) * size }, 0.10f * size, 0.02f, c, tip, 8, 4, 1f, part);
            }
        }

        /// <summary>좌우 세 쌍의 가는 다리(게, 거미, 전갈).</summary>
        static void SideLegs(Kit k, Color c, Color tip)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                {
                    float z = -0.30f + i * 0.34f, part = (i % 2 == 0) == s < 0 ? Kit.FootL : Kit.FootR;
                    k.Tube(new[] { V(s * 0.62f, -0.55f, z), V(s * 1.08f, -0.50f, z * 1.3f), V(s * 1.18f, -1.12f, z * 1.5f) }, 0.11f, 0.02f, c, tip, 7, 4, 1f, part);
                }
        }

        static void Tentacles(Kit k, Color c, Color sucker)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f, part = i % 2 == 0 ? Kit.FootL : Kit.FootR;
                Vector3 d = V(Mathf.Sin(a), 0f, -Mathf.Cos(a)), side = V(d.z, 0f, -d.x) * (i % 2 == 0 ? 0.18f : -0.18f);
                k.Tube(new[] { d * 0.55f + V(0f, -0.62f, 0f), d * 0.92f + V(0f, -0.98f, 0f), d * 1.28f + V(0f, -1.10f, 0f) + side, d * 1.42f + V(0f, -0.88f, 0f) + side * 2f }, 0.20f, 0.03f, c, Mix(c, sucker, 0.35f), 8, 4, 1f, part);
                for (int j = 0; j < 3; j++) k.Ball(d * (0.86f + j * 0.17f) + V(0f, -0.84f - j * 0.07f, 0f) + side * j * 0.4f, 0.055f, sucker, part, 0f, 5);
            }
        }

        /// <summary>등딱지. 뒤쪽을 덮는다.</summary>
        static void Shell(Kit k, Color c, Color rim, Color plate)
        {
            var m = Matrix4x4.TRS(V(0f, -0.02f, 0.18f), Quaternion.Euler(90f, 0f, 0f), V(1.08f, 1.05f, 1.12f));
            k.Paint(MeshFactory.Cap(84f), m, p => Mix(Mix(c, Ink, 0.35f), c, p.y));
            k.Add(MeshFactory.Ring, m * Matrix4x4.TRS(V(0f, 0.08f, 0f), Quaternion.identity, V(1f, 1.2f, 1f)), rim);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI / 3f, e = i == 6 ? 0f : 0.62f;
                var d = V(Mathf.Sin(e) * Mathf.Cos(a), Mathf.Cos(e), Mathf.Sin(e) * Mathf.Sin(a));
                k.Add(MeshFactory.Ball(k.Lite ? 4 : 6), m * Matrix4x4.TRS(d * 0.98f, Quaternion.FromToRotation(Vector3.up, d), V(0.27f, 0.06f, 0.27f)), plate);
            }
        }

        // ---- 대장 부품 ----
        static void BigHorns(Kit k, Color root, Color tip, Color? ring, float glow = 0f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                k.Tube(new[] { V(s * 0.66f, 0.52f, 0.02f), V(s * 1.05f, 0.76f, 0.04f), V(s * 1.20f, 1.16f, 0f), V(s * 1.04f, 1.58f, -0.12f) }, 0.23f, 0.02f, root, tip, 12, 7, 1f, Kit.Still, glow, 0.05f);
                if (ring.HasValue) k.Add(MeshFactory.Ring, Matrix4x4.TRS(V(s * 0.74f, 0.57f, 0.02f), Quaternion.Euler(0f, 0f, -s * 58f), V(0.24f, 0.42f, 0.24f)), ring.Value);
            }
        }

        static void Pads(Kit k, Color armor, Color trim, float glow = 0f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = Matrix4x4.TRS(V(s * 0.90f, 0.16f, 0.04f), Quaternion.Euler(0f, 0f, -s * 62f), V(0.42f, 0.32f, 0.44f));
                k.Add(MeshFactory.Cap(88f), pad, armor);
                k.Add(MeshFactory.Ring, pad * Matrix4x4.Scale(V(0.98f, 1.1f, 0.98f)), trim);
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 a = pad.MultiplyPoint3x4(V(0f, 0.85f - 0.1f * Mathf.Abs(i), i * 0.5f)), d = pad.MultiplyVector(V(0f, 1.4f, i * 0.6f));
                    k.Tube(new[] { a, a + d * 0.35f, a + d * 0.62f }, 0.085f, 0.01f, trim, trim, 8, 2, 1f, Kit.Still, glow);
                }
            }
        }

        static void Crown(Kit k, Color metal, Color inner, Color[] gems, float y = 0.80f, float size = 1f)
        {
            var old = k.Root;
            k.Root = old * Matrix4x4.TRS(V(0f, y - 0.80f * size, 0f), Quaternion.identity, Vector3.one * size);
            k.Add(MeshFactory.Crown, V(0f, 0.80f, 0f), V(0.52f, 0.42f, 0.52f), metal);
            k.Add(MeshFactory.Ring, V(0f, 0.83f, 0f), V(0.50f, 0.5f, 0.50f), metal);
            k.Ball(V(0f, 0.98f, 0f), V(0.40f, 0.26f, 0.40f), inner, Kit.Still, 0f, 10);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                Vector3 o = V(Mathf.Sin(a), 0f, -Mathf.Cos(a)), p = o * 0.48f + Vector3.up * 1.02f;
                k.Tube(new[] { p, p + o * 0.04f + Vector3.up * 0.16f, p + o * 0.07f + Vector3.up * 0.30f }, 0.12f, 0.025f, metal, metal, 8, 2, 0.6f);
                k.Ball(p + o * 0.08f + Vector3.up * 0.33f, 0.052f, metal, Kit.Still, 0f, 6);
                k.Ball(o * 0.51f + Vector3.up * 0.94f, V(0.065f, 0.075f, 0.065f), gems[i % gems.Length], Kit.Still, 0.45f, 7);
            }
            k.Root = old;
        }

        static void Mantle(Kit k, Color cloth, Color hem, Color? fur)
        {
            k.Sheet(k.Lite ? 14 : 30, k.Lite ? 5 : 10, (x, y) =>
            {
                float a = (x - 0.5f) * 2.5f, r = 1.0f + 0.50f * y + 0.07f * y * Mathf.Cos(a * 11f);
                return V(Mathf.Sin(a) * r, 0.44f - y * (1.50f + 0.05f * Mathf.Cos(a * 11f)), Mathf.Cos(a) * r);
            }, y => y > 0.86f ? hem : Mix(cloth, Ink, 0.35f * y), Kit.Leaf);
            if (fur.HasValue) for (int i = 0; i < 13; i++) { float a = (i - 6) * 0.22f; k.Ball(V(Mathf.Sin(a), 0.44f, Mathf.Cos(a)), 0.155f, fur.Value, Kit.Still, 0f, 6); }
        }

        static void BossFace(Kit k, Color rim, Color iris, Color lid, bool slit = true)
        {
            Eyes(k, 0.31f, 0.24f, V(0.23f, 0.22f, 0.15f), rim, iris, lid, -2f, 22f, slit, 0.55f);
            Brows(k, 0.31f, 0.52f, 0.30f, 0.11f, Ink);
        }

        static void BossMouth(Kit k, bool tusks)
        {
            k.Decal(Kit.Mouth(-0.20f, 0.52f, 0.33f, 0.09f), 1.010f, Mix(Gum, new Color(0.9f, 0.15f, 0.1f), 0.25f), Ink);
            k.Decal(Kit.Oval(0f, -0.41f, 0.20f, 0.07f), 1.016f, Tongue, Mix(Tongue, Gum, 0.6f));
            for (int i = -3; i <= 3; i++) if (i != 0) Fang(k, i * 0.115f, -0.19f + 0.10f * Sq(i * 0.22f), 0.050f, 0.11f, -1f);
            if (tusks) for (int s = -1; s <= 1; s += 2) k.Tube(new[] { k.On(s * 0.36f, -0.42f, 1.0f), k.On(s * 0.42f, -0.32f, 1.16f), k.On(s * 0.40f, -0.12f, 1.20f) }, 0.10f, 0.012f, Tooth, Tooth, 9, 3, 1f, Kit.Still, 0.2f);
        }

        static void Belt(Kit k, Color strap, Color buckle, bool skull)
        {
            k.Band(118f, 129f, 0.045f, strap, 40);
            Vector3 b = k.On(0f, -0.56f, 1.05f);
            k.Ball(b, V(0.19f, 0.17f, 0.09f), buckle, Kit.Still, 0f, 9);
            if (!skull) return;
            k.Ball(b + V(0f, 0.01f, -0.05f), V(0.115f, 0.105f, 0.07f), Bone, Kit.Still, 0f, 8);
            for (int s = -1; s <= 1; s += 2) k.Ball(b + V(s * 0.045f, 0.01f, -0.11f), V(0.028f, 0.035f, 0.03f), Ink, Kit.Still, 0f, 5);
        }

        /// <summary>삐죽삐죽한 수정이나 얼음, 불꽃을 머리에 왕관처럼 두른다.</summary>
        static void SpikeCrown(Kit k, int count, float length, Color root, Color tip, float glow)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count, h = length * (i % 2 == 0 ? 1f : 0.65f);
                Vector3 d = V(Mathf.Sin(a), 0f, -Mathf.Cos(a)), p = d * 0.44f + Vector3.up * 0.80f;
                k.Tube(new[] { p, p + d * 0.10f + Vector3.up * h * 0.5f, p + d * 0.22f + Vector3.up * h }, 0.15f, 0.01f, root, tip, 6, 2, 1f, Kit.Still, glow);
            }
        }
    }
}
