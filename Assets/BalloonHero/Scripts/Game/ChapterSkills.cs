using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>2~10단계에서 하나씩 열리는 스킬. 땅 위에 잠시 머무는 것(Zone)으로 다룬다.</summary>
    public sealed partial class SkillCaster
    {
        sealed class Zone
        {
            public SkillId Id; public Transform T; public Vector3 Velocity;
            public float Age, Life, Size, Tick, Seed; public int Power;
            public bool Fired;
            public readonly List<Renderer> Water = new List<Renderer>();
            public LineRenderer Line;
            public HashSet<Villain> Hit;
        }

        static readonly Color SeaBlue = new Color(0.20f, 0.70f, 1f), Lightning = new Color(0.55f, 0.85f, 1f);
        readonly List<Zone> zones = new List<Zone>();
        static Material bolt, rainbow, galaxy;
        static Mesh icicle, mine;
        Zone swamp, steam;

        static Material Bolt => bolt != null ? bolt : bolt = Materials.Create("Beam");
        static Material RainbowMat { get { if (rainbow == null) { rainbow = Materials.Create("Beam"); rainbow.SetFloat("_Rainbow", 1f); } return rainbow; } }
        static Material Galaxy { get { if (galaxy == null) { galaxy = Materials.Create("Liquid"); galaxy.SetColor("_Color", new Color(0.16f, 0.05f, 0.42f)); galaxy.SetFloat("_Body", 0.95f); } return galaxy; } }

        void ClearZones()
        {
            foreach (var z in zones) if (z.T != null) Destroy(z.T.gameObject);
            zones.Clear();
            swamp = steam = null;
        }

        Zone Make(SkillId id, Vector3 at, float life, float size, int power)
        {
            var z = new Zone { Id = id, T = Parts.Pivot(id.ToString(), transform, new Vector3(at.x, id == SkillId.Icicle ? 0.7f : 0.04f, at.z)), Life = life, Size = size, Power = power, Seed = Random.Range(0f, 30f) };
            zones.Add(z);
            return z;
        }

        Vector3 Around(int i, int count, float range) => hero.Position + Quaternion.Euler(0f, 360f * i / count + Random.Range(-25f, 25f), 0f) * Vector3.forward * range;

        void CastChapterSkills(int damage, float dt)
        {
            int lv = model.LevelOf(SkillId.Tornado);
            if (Ready(SkillId.Tornado, Skills.TornadoEvery(lv), Sight, dt))
                for (int i = 0; i < Skills.TornadoCount(lv); i++)
                {
                    var z = Make(SkillId.Tornado, Around(i, Skills.TornadoCount(lv), 1.6f), 4.2f, Skills.TornadoSize(lv), damage);
                    z.Water.Add(Column(z.T));
                    z.Water.Add(Surf.Puddle(z.T, z.Size * 1.3f));
                }

            lv = model.LevelOf(SkillId.Thunder);
            if (Ready(SkillId.Thunder, Skills.ThunderEvery(lv), Sight, dt))
            {
                arena.Collect(hero.Position, Sight, seen);
                var struck = new List<Villain>(seen);
                for (int i = 0; i < Skills.ThunderCount(lv) && struck.Count > 0; i++)
                {
                    int pick = Random.Range(0, struck.Count);
                    var z = Make(SkillId.Thunder, struck[pick].Position, 0.32f, 1.3f, damage * 2);
                    struck.RemoveAt(pick);
                    z.Line = Line(z.T, Bolt, 0.55f, 9);
                    z.Water.Add(Surf.Puddle(z.T, 1.5f));
                }
            }

            lv = model.LevelOf(SkillId.Mine);
            if (Ready(SkillId.Mine, Skills.MineEvery(lv), Sight, dt))
                for (int i = 0; i < Skills.MineCount(lv); i++)
                {
                    var z = Make(SkillId.Mine, Skills.MineCount(lv) == 1 ? hero.Position : Around(i, Skills.MineCount(lv), Random.Range(1.2f, 3.4f)), 12f, 1.9f, damage * 2);
                    if (mine == null) mine = BakeMine();
                    Parts.Solid(z.T, mine, Color.white, new Vector3(0f, 0.24f, 0f), Vector3.one * 0.34f, default, 0.2f);
                    Parts.Add(z.T, MeshFactory.Sphere, Surf.Orb, new Vector3(0f, 0.26f, 0f), Vector3.one * 0.26f);
                }

            lv = model.LevelOf(SkillId.Icicle);
            if (Ready(SkillId.Icicle, Skills.IcicleEvery(lv), Sight, dt))
            {
                arena.Collect(hero.Position, Sight, seen);
                int n = Skills.IcicleCount(lv);
                for (int i = 0; i < n; i++)
                {
                    Vector3 d = Skills.Awake(lv) ? Quaternion.Euler(0f, 360f * i / n, 0f) * Vector3.forward : seen[i % seen.Count].Position - hero.Position;
                    d.y = 0f;
                    var z = Make(SkillId.Icicle, hero.Position, 0.85f, 0.45f, damage * 2);
                    z.Velocity = d.normalized * 18f;
                    z.Hit = new HashSet<Villain>();
                    if (icicle == null) icicle = BakeIcicle();
                    Parts.Solid(z.T, icicle, Color.white, Vector3.zero, Vector3.one, default, 0.3f);
                    z.T.rotation = Quaternion.LookRotation(z.Velocity);
                    Surf.Trail(z.T, 0.34f, 0.16f, new Color(0.75f, 0.95f, 1f, 0.8f));
                }
            }

            lv = model.LevelOf(SkillId.Geyser);
            if (Ready(SkillId.Geyser, Skills.GeyserEvery(lv), Sight, dt))
            {
                arena.Collect(hero.Position, Sight, seen);
                for (int i = 0; i < Skills.GeyserCount(lv); i++)
                {
                    var v = seen[i * 2 % seen.Count];
                    var z = Make(SkillId.Geyser, i < seen.Count ? v.Position + v.Velocity * 0.35f : Around(i, 8, Random.Range(2f, 6f)), 1.15f, Skills.Awake(lv) ? 2.3f : 1.6f, damage * 2);
                    z.Water.Add(Column(z.T));
                    z.Water.Add(Column(z.T));
                    z.Water.Add(Surf.Puddle(z.T, z.Size));
                }
            }

            lv = model.LevelOf(SkillId.Swamp);
            if (lv > 0 && Skills.Awake(lv) && swamp == null) { swamp = Make(SkillId.Swamp, hero.Position, float.MaxValue, Skills.SwampSize(lv), damage); AddSwamp(swamp); }
            else if (lv > 0 && !Skills.Awake(lv) && Ready(SkillId.Swamp, 4.5f, 9f, dt)) AddSwamp(Make(SkillId.Swamp, arena.Nearest(hero.Position, 9f).Position, 4.2f, Skills.SwampSize(lv), damage));

            lv = model.LevelOf(SkillId.Steam);
            if (lv > 0 && steam == null) { steam = Make(SkillId.Steam, hero.Position, float.MaxValue, 1f, damage); steam.Water.Add(Surf.Puddle(steam.T, 1f)); }
            if (steam != null) steam.Size = Skills.SteamSize(lv);

            lv = model.LevelOf(SkillId.Vortex);
            if (Ready(SkillId.Vortex, Skills.VortexEvery(lv), 11f, dt))
            {
                arena.Collect(hero.Position, 11f, seen);
                var z = Make(SkillId.Vortex, seen[seen.Count / 2].Position, 2.3f, Skills.VortexSize(lv), damage * (Skills.Awake(lv) ? 5 : 3));
                z.Water.Add(Parts.Add(z.T, MeshFactory.Sphere, Galaxy, new Vector3(0f, 1.1f, 0f), Vector3.one * 0.1f));
                z.Water.Add(Surf.Puddle(z.T, z.Size));
            }

            lv = model.LevelOf(SkillId.Rainbow);
            if (Ready(SkillId.Rainbow, Skills.RainbowEvery(lv), 9f, dt))
                for (int i = 0; i < Skills.RainbowCount(lv); i++)
                {
                    var z = Make(SkillId.Rainbow, hero.Position, 2.6f, 9.5f, damage);
                    z.Seed = 360f * i / Skills.RainbowCount(lv);
                    z.Line = Line(z.T, RainbowMat, 2.3f, 20);
                    // 띠를 하늘 쪽으로 눕혀 두어 어느 쪽에서 봐도 접히지 않는다
                    z.Line.alignment = LineAlignment.TransformZ;
                    z.Line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    z.Line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.35f, 0.9f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.7f));
                    z.Water.Add(Surf.Puddle(z.T, 1.5f));
                }
        }

        static Material twister;
        static Mesh column;
        static MaterialPropertyBlock block;

        static Renderer Column(Transform parent)
        {
            if (twister == null) twister = Materials.Create("Twister");
            if (column == null) column = BakeColumn(36, 22);
            return Parts.Add(parent, column, twister, Vector3.zero, Vector3.one);
        }

        static void SetColumn(Renderer r, float bottom, float top, float height, float flare, float twist, float spin, float rise, float sway, float fade, float seed)
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetFloat("_R0", bottom); block.SetFloat("_R1", top); block.SetFloat("_H", height); block.SetFloat("_Flare", flare); block.SetFloat("_Twist", twist);
            block.SetFloat("_Spin", spin); block.SetFloat("_Rise", rise); block.SetFloat("_Sway", sway); block.SetFloat("_Fade", fade); block.SetFloat("_Seed", seed);
            r.SetPropertyBlock(block);
        }

        /// <summary>셰이더가 휘감을 격자. x는 각도, y는 높이.</summary>
        static Mesh BakeColumn(int around, int floors)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int y = 0; y <= floors; y++)
                for (int x = 0; x <= around; x++)
                {
                    v.Add(new Vector3(x * Mathf.PI * 2f / around, (float)y / floors, 0f));
                    if (x == around || y == floors) continue;
                    int a = y * (around + 1) + x, b = a + around + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var m = new Mesh { name = "Column" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            // 셰이더가 옮긴 뒤의 크기로 넉넉히 잡아야 화면 밖으로 잘못 판정되지 않는다
            m.bounds = new Bounds(Vector3.up * 3f, new Vector3(8f, 9f, 8f));
            return m;
        }

        static void AddSwamp(Zone z) => z.Water.Add(Surf.Puddle(z.T, z.Size));

        static LineRenderer Line(Transform parent, Material m, float width, int points)
        {
            var l = Parts.Pivot("Line", parent, Vector3.zero).gameObject.AddComponent<LineRenderer>();
            l.sharedMaterial = m;
            l.positionCount = points;
            l.widthMultiplier = width;
            l.numCornerVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            return l;
        }

        void StepZones(float dt)
        {
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                // 마지막 대장이 쓰러지면 도중에 모두 치워진다
                if (i >= zones.Count) continue;
                var z = zones[i];
                z.Age += dt;
                z.Tick -= dt;
                bool done = z.Age >= z.Life;
                Vector3 at = z.T.position;
                switch (z.Id)
                {
                    case SkillId.Tornado: StepTornado(z, dt); break;
                    case SkillId.Thunder:
                        z.Line.startColor = z.Line.endColor = new Color(Lightning.r, Lightning.g, Lightning.b, 1f - z.Age / z.Life);
                        if (z.Tick <= 0f)
                        {
                            z.Tick = 0.06f;
                            for (int j = 0; j < z.Line.positionCount; j++)
                            {
                                float k = (float)j / (z.Line.positionCount - 1), shake = k < 1f ? 0.55f : 0f;
                                z.Line.SetPosition(j, at + new Vector3(Random.Range(-shake, shake) + (1f - k) * 1.2f, 9f * (1f - k), Random.Range(-shake, shake)));
                            }
                        }
                        Surf.SetPuddle(z.Water[0], new Color(0.7f, 0.9f, 1f, 1f), z.Age / z.Life, z.Seed);
                        if (!z.Fired) { z.Fired = true; fx.Burst(at + Vector3.up * 0.4f, 0.3f, Lightning, 14, 7f); arena.HitCircle(at + Vector3.up * 0.6f, z.Size, z.Power, false); }
                        break;
                    case SkillId.Mine:
                        z.T.localScale = Vector3.one * Mathf.Clamp01(z.Age * 5f) * (1f + 0.07f * Mathf.Sin(z.Age * 7f));
                        if (z.Age > 0.4f && (done || arena.Nearest(at, 1.25f) != null)) { done = true; StartWave(at, z.Size, 1.1f, z.Power); fx.Splash(at + Vector3.up * 0.3f, 0.5f, SeaBlue, 0.6f); }
                        break;
                    case SkillId.Icicle:
                        z.T.position += z.Velocity * dt;
                        arena.HitCircle(z.T.position, z.Size, z.Power, false, v => z.Hit.Add(v));
                        break;
                    case SkillId.Geyser: StepGeyser(z); break;
                    case SkillId.Swamp:
                    {
                        if (z == swamp) z.T.position = new Vector3(hero.Position.x, 0.04f, hero.Position.z);
                        float fade = Mathf.Clamp01(z.Age * 3f) * Mathf.Clamp01((z.Life - z.Age) * 2f);
                        z.Water[0].transform.localRotation = Quaternion.Euler(90f, z.Age * 14f, 0f);
                        Surf.SetPuddle(z.Water[0], new Color(0.45f, 0.95f, 0.55f, 0.95f * fade), 0.45f + 0.08f * Mathf.Sin(z.Age * 2f), z.Seed);
                        if (z.Tick <= 0f)
                        {
                            z.Tick = 0.5f;
                            fx.Bubbles(at, z.Size * 0.8f, Mathf.RoundToInt(z.Size * 3f), new Color(0.80f, 1f, 0.85f));
                            arena.HitCircle(at, z.Size, z.Power, false, v => { v.Slow = 0.7f; return true; });
                        }
                        break;
                    }
                    case SkillId.Steam:
                        z.T.position = new Vector3(hero.Position.x, 0.05f, hero.Position.z);
                        z.Water[0].transform.localScale = Vector3.one * z.Size * 2f;
                        Surf.SetPuddle(z.Water[0], new Color(1f, 0.52f, 0.25f, 0.5f), 0.4f + 0.3f * Mathf.Repeat(z.Age * 0.9f, 1f), z.Seed);
                        if (z.Tick <= 0f)
                        {
                            bool storm = Skills.Awake(model.LevelOf(SkillId.Steam));
                            z.Tick = storm ? 0.4f : 0.8f;
                            fx.Bubbles(at, z.Size, storm ? 16 : 9, new Color(1f, 0.93f, 0.86f));
                            arena.HitCircle(at, z.Size, model.Damage, false);
                        }
                        break;
                    case SkillId.Vortex: StepVortex(z, dt, done); break;
                    case SkillId.Rainbow:
                        StepRainbow(z);
                        break;
                }
                if (model.State != RunState.Playing) return;
                if (!done || i >= zones.Count) continue;
                Destroy(z.T.gameObject);
                zones.RemoveAt(i);
            }
        }

        void StepTornado(Zone z, float dt)
        {
            // 가까운 악당 쪽으로 흔들리며 떠돈다
            var v = arena.Nearest(z.T.position, 10f);
            Vector3 goal = v != null ? (v.Position - z.T.position).normalized * 4.2f : Vector3.zero;
            goal.y = 0f;
            z.Velocity = Vector3.MoveTowards(z.Velocity, goal + new Vector3(Mathf.Sin(z.Age * 3f + z.Seed), 0f, Mathf.Cos(z.Age * 2.6f + z.Seed)) * 1.5f, 9f * dt);
            z.T.position += z.Velocity * dt;
            float show = Mathf.Clamp01(z.Age * 3f) * Mathf.Clamp01((z.Life - z.Age) * 2.5f);
            SetColumn(z.Water[0], z.Size * 0.24f, z.Size * 0.95f * show, z.Size * 2.3f * show, 1.7f, 4.5f, 7f, 0.9f, 0.28f * z.Size, show, z.Seed);
            Surf.SetPuddle(z.Water[1], new Color(0.2f, 0.7f, 1f, show), 0.5f, z.Seed + z.Age);
            Vector3 c = z.T.position;
            foreach (var w in arena.Villains) { Vector3 d = c - w.Position; d.y = 0f; if (w.Kind != VillainKind.Boss && d.magnitude < z.Size * 2f) w.Shift(d.normalized * 3.4f * dt); }
            if (z.Tick > 0f) return;
            z.Tick = 0.35f;
            fx.Spray(c, z.Size * 0.6f, z.Size * 1.6f, 6);
            arena.HitCircle(c + Vector3.up * 0.6f, z.Size, z.Power, false);
        }

        void StepGeyser(Zone z)
        {
            // 잠깐 보글거려 예고한 뒤 솟구친다
            const float warn = 0.32f;
            float t = Mathf.Clamp01((z.Age - warn) / (z.Life - warn)), up = z.Age < warn ? 0f : Mathf.Sin(Mathf.Pow(t, 0.45f) * Mathf.PI);
            z.Water[0].enabled = z.Water[1].enabled = up > 0f;
            SetColumn(z.Water[0], z.Size * 0.30f, z.Size * (0.7f + 0.5f * t), z.Size * 2.5f * up, 5f, 1.2f, 0.6f, 5f, 0.06f, 1f - t * t, z.Seed);
            SetColumn(z.Water[1], z.Size * 0.48f, z.Size * (0.8f + 0.5f * t), z.Size * 1.1f * up, 3f, 0.8f, -0.8f, 3.5f, 0.05f, 0.9f - 0.9f * t * t, z.Seed + 9f);
            Surf.SetPuddle(z.Water[2], new Color(0.25f, 0.75f, 1f, 1f), z.Age < warn ? z.Age / warn * 0.4f : 0.4f + 0.6f * t, z.Seed);
            if (z.Fired || z.Age < warn) return;
            z.Fired = true;
            Vector3 at = z.T.position;
            fx.Fountain(at, z.Size * 0.35f, 34);
            arena.HitCircle(at + Vector3.up * 0.6f, z.Size, z.Power, false, v => { v.Knock((v.Position - at).normalized * 7f); return true; });
        }

        /// <summary>몸에서 솟아 휘어지며 땅에 떨어지는 무지개. 빙글 돌며 아래에 있는 악당을 쓸어버린다.</summary>
        void StepRainbow(Zone z)
        {
            const float bend = 48f;     // 끝으로 갈수록 뒤로 처지는 각도
            float turn = z.Seed + z.Age * 150f, reach = z.Size * Mathf.Clamp01(z.Age * 3f), show = Mathf.Clamp01(z.Age * 4f) * Mathf.Clamp01((z.Life - z.Age) * 3f);
            Vector3 from = hero.Position;
            from.y = 0f;
            Vector3 At(float k) => from + Quaternion.Euler(0f, turn - bend * k, 0f) * Vector3.forward * (0.5f + (reach - 0.5f) * k) + Vector3.up * (0.5f * (1f - k) + 2.1f * Mathf.Sin(k * Mathf.PI) + 0.08f);
            z.T.position = from;
            int n = z.Line.positionCount;
            for (int j = 0; j < n; j++) z.Line.SetPosition(j, At((float)j / (n - 1)));
            z.Line.startColor = z.Line.endColor = new Color(1f, 1f, 1f, rig.FirstPerson ? show * 0.6f : show);
            Vector3 tip = At(1f);
            z.Water[0].transform.position = new Vector3(tip.x, 0.05f, tip.z);
            Surf.SetPuddle(z.Water[0], new Color(0.75f, 0.92f, 1f, show), 0.45f + 0.1f * Mathf.Sin(z.Age * 9f), z.Seed);
            if (z.Tick > 0f) return;
            z.Tick = 0.16f;
            fx.Spray(tip, 0.6f, 0.4f, 4);
            fx.Burst(tip + Vector3.up * 0.2f, 0.4f, Color.HSVToRGB(Mathf.Repeat(z.Age * 0.9f + z.Seed / 360f, 1f), 0.55f, 1f), 4, 4f);
            arena.HitCircle(from, reach + 0.6f, z.Power, false, v =>
            {
                Vector3 to = v.Position - from;
                to.y = 0f;
                float far = to.magnitude, off = Mathf.DeltaAngle(turn - bend * Mathf.Clamp01(far / Mathf.Max(reach, 0.1f)), Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                return Mathf.Abs(off) * Mathf.Deg2Rad * far < 0.75f + v.Radius;
            });
        }

        void StepVortex(Zone z, float dt, bool done)
        {
            float show = Mathf.Clamp01(z.Age * 2.5f);
            Vector3 at = z.T.position;
            z.Water[0].transform.localScale = Vector3.one * (0.75f + 0.05f * z.Size) * show * (1f + 0.08f * Mathf.Sin(z.Age * 12f));
            z.Water[1].transform.localRotation = Quaternion.Euler(90f, -z.Age * 320f, 0f);
            z.Water[1].transform.localScale = Vector3.one * z.Size * 2f * (1.15f - 0.4f * z.Age / z.Life);
            Surf.SetPuddle(z.Water[1], new Color(0.55f, 0.25f, 1f, 0.95f * show), 0.42f, z.Seed);
            foreach (var v in arena.Villains)
            {
                Vector3 d = at - v.Position;
                d.y = 0f;
                if (d.magnitude < z.Size && d.magnitude > 0.5f) v.Shift(d.normalized * (v.Kind == VillainKind.Boss ? 1f : 6.5f) * dt);
            }
            if (z.Tick <= 0f) { z.Tick = 0.09f; fx.Implode(at + Vector3.up * 1.1f, z.Size * 0.7f, 5, new Color(0.80f, 0.60f, 1f)); }
            if (!done) return;
            rig.Shake(0.3f);
            fx.Burst(at + Vector3.up, 0.6f, new Color(0.75f, 0.55f, 1f), 60, 11f);
            StartWave(at, z.Size * 0.7f, 1.7f, z.Power);
        }

        static Mesh BakeIcicle()
        {
            var k = new Kit();
            Color ice = new Color(0.55f, 0.88f, 1f, 4f), tip = new Color(0.95f, 1f, 1f, 4f);
            k.Post(new Vector3(0f, 0f, -0.45f), 0.02f, 0.17f, 0.30f, ice, 6, new Vector3(90f, 0f, 0f)).Post(new Vector3(0f, 0f, -0.15f), 0.17f, 0f, 1.05f, tip, 6, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 3; i++) k.Post(Quaternion.Euler(0f, 0f, i * 120f) * new Vector3(0f, 0.12f, -0.30f), 0.08f, 0f, 0.42f, ice, 5, new Vector3(62f, 0f, 0f));
            return k.Bake("Icicle");
        }

        static Mesh BakeMine()
        {
            var k = new Kit();
            Color shell = new Color(0.95f, 0.36f, 0.60f, 2f), dot = new Color(1f, 0.96f, 0.85f);
            k.Add(MeshFactory.Ring, Vector3.zero, new Vector3(0.80f, 0.9f, 0.80f), shell);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); k.Tube(new[] { d * 0.82f, d * 1.18f }, 0.12f, 0.02f, dot, shell, 6, 1, 1f, Kit.Still, 0.4f); }
            return k.Bake("Mine");
        }
    }
}
