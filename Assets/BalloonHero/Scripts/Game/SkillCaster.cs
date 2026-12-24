using System;
using Random = UnityEngine.Random;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>고른 스킬을 시간에 맞춰 저절로 쓴다. 수치는 Skills에서 가져온다.</summary>
    public sealed partial class SkillCaster : MonoBehaviour
    {
        const float OrbitRange = 2.3f, OrbitSize = 0.3f, OrbitAgain = 0.5f, WaveSpeed = 8f, WaveFall = 0.5f, Sight = 13f;

        sealed class Wave { public Transform T; public Renderer Water, Foam; public float Size, Tall, Radius, Fall, Seed; public int Id, Power; }

        readonly float[] left = new float[Skills.All.Length];
        readonly List<Transform> orbs = new List<Transform>();
        readonly List<Wave> waves = new List<Wave>();
        readonly List<Villain> seen = new List<Villain>();
        RunModel model;
        Arena arena;
        Hero hero;
        CameraRig rig;
        SplashFx fx;
        Transform bubble, spikes;
        MeshRenderer frost, aura;
        float angle, ringAge = 9f;
        Vector3 frostAt;
        int waveId, moreWaves;
        float nextWave, nextStep;

        /// <summary>스킬이 발동했다(소리와 아이콘 연출용).</summary>
        public event Action<SkillId> Cast;

        public void Init(RunModel m, Arena a, Hero h, CameraRig camera, SplashFx splash)
        {
            model = m; arena = a; hero = h; rig = camera; fx = splash;
            bubble = Parts.Add(transform, MeshFactory.Sphere, Surf.Bubble, Vector3.zero, Vector3.one).transform;
            frost = Surf.Puddle(transform, 1f);
            aura = Surf.Puddle(transform, 1f);
            spikes = Parts.Solid(transform, IceSpikes(), Color.white, Vector3.zero, Vector3.one, default, 0.25f).transform;
            Hide();
        }

        /// <summary>새로 시작할 때 남아 있던 것을 치우고 곧 다시 쓰게 준비한다.</summary>
        public void ResetAll()
        {
            foreach (var w in waves) Destroy(w.T.gameObject);
            waves.Clear();
            for (int i = 0; i < left.Length; i++) left[i] = 0.5f + 0.2f * i;
            ringAge = 9f;
            moreWaves = 0;
            ClearZones();
            Hide();
        }

        public void Hide()
        {
            foreach (var o in orbs) o.gameObject.SetActive(false);
            bubble.gameObject.SetActive(false);
            aura.gameObject.SetActive(false);
            frost.gameObject.SetActive(false);
            spikes.gameObject.SetActive(false);
        }

        /// <summary>쿨타임이 돌았고 가까이에 악당이 있으면 true.</summary>
        bool Ready(SkillId id, float every, float range, float dt)
        {
            int i = (int)id;
            left[i] -= dt;
            if (model.LevelOf(id) == 0 || left[i] > 0f || arena.Nearest(hero.Position, range) == null) return false;
            left[i] = every;
            Cast?.Invoke(id);
            return true;
        }

        public void Step(float dt)
        {
            int damage = model.Damage;
            float splash = Skills.SplashRadius(model.LevelOf(SkillId.Big));

            int lv = model.LevelOf(SkillId.Homing);
            if (Ready(SkillId.Homing, Skills.HomingEvery(lv), Sight, dt))
            {
                arena.Collect(hero.Position, Sight, seen);
                int n = Skills.HomingCount(lv);
                for (int i = 0; i < n; i++)
                {
                    Vector3 v = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * new Vector3(0f, 6f, 5f);
                    var b = arena.ThrowHoming(hero.Position + Vector3.up * 0.9f, v, seen[i % seen.Count], damage, splash);
                    if (Skills.Awake(lv)) b.ToDragon(Skills.DragonHits);
                }
            }

            lv = model.LevelOf(SkillId.Meteor);
            if (Ready(SkillId.Meteor, Skills.MeteorEvery(lv), Sight, dt))
            {
                arena.Collect(hero.Position, Sight, seen);
                for (int i = 0; i < Skills.MeteorCount(lv); i++)
                {
                    // 떨어지는 동안 악당이 움직일 곳을 조금 앞질러 노린다
                    var v = seen[i * 3 % seen.Count];
                    Vector3 p = v.Position + v.Velocity * 0.6f;
                    float height = 10f + i;
                    bool star = Skills.Awake(lv);
                    var b = arena.Drop(new Vector3(p.x + 2f, p.y + height, p.z), new Vector3(-2f / height, -1f, 0f) * 12f, damage * (star ? 3 : 2), splash + (star ? 1.6f : 0.9f), star ? 3.6f : 2.2f);
                    if (star) b.Gild();
                }
            }

            lv = model.LevelOf(SkillId.Freeze);
            if (Ready(SkillId.Freeze, Skills.FreezeEvery(lv), 8f, dt)) 
            {
                arena.Freeze(Skills.FreezeSeconds(lv));
                ringAge = 0f;
                frostAt = new Vector3(hero.Position.x, 0f, hero.Position.z);
                fx.Burst(hero.Position, 2.5f, new Color(0.85f, 0.96f, 1f), 40, 5f);
                if (Skills.Awake(lv)) arena.HitCircle(hero.Position, 9f, damage * 3, false);
            }
            lv = model.LevelOf(SkillId.Wave);
            if (Ready(SkillId.Wave, Skills.WaveEvery(lv), Mathf.Min(8.6f, Skills.WaveSize(lv)), dt)) { moreWaves = Skills.Awake(lv) ? 3 : 1; nextWave = 0f; }
            nextWave -= dt;
            if (moreWaves > 0 && nextWave <= 0f)
            {
                moreWaves--;
                nextWave = 0.42f;
                StartWave(hero.Position, Skills.WaveSize(lv), Skills.Awake(lv) ? 2.5f : 1.45f);
            }
            // 물길 질주: 달린 자리에서 물이 솟는다
            nextStep -= dt;
            if (Skills.Awake(model.LevelOf(SkillId.Boots)) && nextStep <= 0f && hero.Velocity.sqrMagnitude > 4f) { nextStep = 0.28f; StartWave(hero.Position - hero.Velocity * 0.12f, 1.7f, 0.9f); }


            StepOrbit(model.LevelOf(SkillId.Orbit), damage, dt);
            CastChapterSkills(damage, dt);
            if (model.State == RunState.Playing) StepZones(dt);
            if (model.State == RunState.Playing) StepWaves(damage, dt);
            if (model.State != RunState.Playing) { Hide(); return; }

            bubble.gameObject.SetActive(model.ShieldUp && !rig.FirstPerson);
            bubble.position = hero.Position + Vector3.up * 0.05f;
            bubble.localScale = Vector3.one * (1.18f + 0.03f * Mathf.Sin(Time.time * 4f));
            ringAge += dt;
            StepFrost();
            StepAura();
        }

        /// <summary>땅에서 솟는 얼음 가시 고리.</summary>
        static Mesh IceSpikes()
        {
            var k = new Kit();
            var r = new System.Random(7);
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 12 + ring * 8; i++)
                {
                    float a = (i + (float)r.NextDouble() * 0.6f) * Mathf.PI * 2f / (12 + ring * 8), far = 1.7f + ring * 1.55f + (float)r.NextDouble() * 0.5f, h = 0.55f + 0.75f * (float)r.NextDouble();
                    var foot = new Vector3(Mathf.Cos(a) * far, -0.1f, Mathf.Sin(a) * far);
                    var lean = new Vector3(Mathf.Sin(a) * 24f, 0f, -Mathf.Cos(a) * 24f);
                    Color c = Color.Lerp(new Color(0.42f, 0.80f, 1f), new Color(0.85f, 0.97f, 1f), (float)r.NextDouble());
                    k.Post(foot, h * 0.16f, h * 0.19f, h * 0.45f, c, 5, lean);
                    k.Post(foot + Quaternion.Euler(lean) * Vector3.up * h * 0.45f, h * 0.19f, 0f, h * 0.75f, Color.Lerp(c, Color.white, 0.4f), 5, lean);
                }
            return k.Bake("Ice Spikes");
        }

        /// <summary>각성한 스킬이 있으면 발밑에 물의 기운이 돈다. 많을수록 넓고 진하다.</summary>
        void StepAura()
        {
            int n = 0;
            foreach (var id in model.Owned) if (Skills.Awake(model.LevelOf(id))) n++;
            aura.gameObject.SetActive(n > 0);
            if (n == 0) return;
            aura.transform.SetPositionAndRotation(new Vector3(hero.Position.x, 0.045f, hero.Position.z), Quaternion.Euler(90f, Time.time * 40f, 0f));
            aura.transform.localScale = Vector3.one * (3f + 0.5f * n);
            Surf.SetPuddle(aura, Color.Lerp(new Color(0.25f, 0.80f, 1f, 0.75f), new Color(1f, 0.78f, 0.25f, 0.85f), 0.5f + 0.5f * Mathf.Sin(Time.time * 2f)), 0.35f + 0.2f * Mathf.Repeat(Time.time * 0.8f, 1f), 3f);
        }

        void StepFrost()
        {
            const float seconds = 0.9f;
            bool on = ringAge < seconds;
            frost.gameObject.SetActive(on);
            spikes.gameObject.SetActive(on && !rig.FirstPerson);
            if (!on) return;
            float t = ringAge / seconds;
            frost.transform.SetPositionAndRotation(frostAt + Vector3.up * 0.05f, Quaternion.Euler(90f, 0f, 0f));
            frost.transform.localScale = Vector3.one * 22f;
            Surf.SetPuddle(frost, new Color(0.66f, 0.90f, 1f, 0.95f), t, waveId, 1f);
            spikes.position = frostAt;
            float grow = Mathf.Clamp01(ringAge / 0.12f) * Mathf.Clamp01((seconds - ringAge) / 0.25f);
            float big = Skills.Awake(model.LevelOf(SkillId.Freeze)) ? 1.6f : 1f;
            spikes.localScale = new Vector3(big, Mathf.Max(0.01f, grow * big * 1.15f), big);
        }

        void StepOrbit(int lv, int damage, float dt)
        {
            int n = lv == 0 ? 0 : Skills.OrbitCount(lv);
            while (orbs.Count < n)
            {
                var t = Parts.Pivot("Orb", transform, Vector3.zero);
                Parts.Add(t, MeshFactory.Sphere, Surf.Orb, Vector3.zero, Vector3.one * OrbitSize * 1.1f);
                Surf.Trail(t, OrbitSize * 1.7f, 0.42f, new Color(0.16f, 0.66f, 1f, 0.9f));
                orbs.Add(t);
            }
            angle += 3.4f * dt;
            for (int i = 0; i < orbs.Count; i++)
            {
                if (i < n && !orbs[i].gameObject.activeSelf) orbs[i].GetComponentInChildren<TrailRenderer>(true).Clear();
                orbs[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                // 각성하면 바깥에 반대로 도는 고리가 하나 더 생긴다
                bool twin = n > 6, outer = twin && i >= 6;
                int count = twin ? 6 : n;
                float a = (outer ? -angle * 0.8f : angle) + i % count * Mathf.PI * 2f / count, range = outer ? OrbitRange * 1.65f : OrbitRange;
                Vector3 p = hero.Position + new Vector3(Mathf.Cos(a) * range, 0.05f + (twin ? 0.3f : 0.12f) * Mathf.Sin(a * 2f), Mathf.Sin(a) * range);
                orbs[i].position = p;
                orbs[i].localScale = Vector3.one * ((rig.FirstPerson ? 0.6f : 1f) * (outer ? 1.35f : 1f));     // 1인칭에서 앞을 가리지 않게
                arena.HitCircle(p, OrbitSize, damage, false, v =>
                {
                    if (Time.time < v.OrbitLock) return false;
                    v.OrbitLock = Time.time + OrbitAgain;
                    return true;
                });
            }
        }

        public void StartWave(Vector3 at, float size, float tall, int power = 0)
        {
            var t = Parts.Pivot("Wave", transform, new Vector3(at.x, 0.03f, at.z));
            var w = new Wave { T = t, Size = size, Tall = tall, Radius = 0.6f, Id = waveId++, Power = power, Seed = Random.Range(0f, 30f), Water = Surf.Wave(t, Vector3.zero, size < 4f), Foam = Surf.Puddle(t, 1f) };
            waves.Add(w);
            Draw(w);
        }

        void Draw(Wave w)
        {
            float grow = Mathf.Clamp01((w.Radius - 0.4f) / 1.6f), left = 1f - w.Fall / WaveFall;
            Surf.SetWave(w.Water, w.Radius, (rig.FirstPerson ? 0.6f : 1f) * w.Tall * Mathf.Sqrt(grow) * (0.25f + 0.75f * left), (0.55f + 0.45f * grow) * Mathf.Sqrt(w.Tall / 1.45f), left, w.Seed, 0.12f);
            w.Foam.transform.localScale = Vector3.one * (w.Radius + 0.4f) * 2.1f;
            Surf.SetPuddle(w.Foam, new Color(0.20f, 0.66f, 0.95f, 1f), 0.55f + 0.45f * (1f - left), w.Seed);
        }

        void StepWaves(int damage, float dt)
        {
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                if (i >= waves.Count) continue;
                var w = waves[i];
                // 다 퍼지면 무너져 거품으로 흩어진다
                if (w.Radius >= w.Size)
                {
                    w.Fall += dt;
                    w.Radius += WaveSpeed * 0.35f * dt * (1f - w.Fall / WaveFall);
                    if (w.Fall < WaveFall) { Draw(w); continue; }
                    Destroy(w.T.gameObject);
                    waves.RemoveAt(i);
                    continue;
                }
                w.Radius += WaveSpeed * dt;
                Vector3 c = w.T.position;
                Draw(w);
                if (w.Size > 4f) fx.Spray(c, w.Radius + 0.5f, w.Tall * 0.75f, Mathf.RoundToInt(Mathf.Min(7f, w.Radius) * 90f * dt));
                arena.HitCircle(c, w.Radius, w.Power > 0 ? w.Power : damage, false, v =>
                {
                    if (v.LastWave == w.Id) return false;
                    v.LastWave = w.Id;
                    Vector3 d = v.Position - c;
                    d.y = 0f;
                    v.Knock(d.normalized * 10f);
                    return true;
                });
            }
        }
    }
}
