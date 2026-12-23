using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>고른 스킬을 시간에 맞춰 저절로 쓴다. 수치는 Skills에서 가져온다.</summary>
    public sealed class SkillCaster : MonoBehaviour
    {
        const float OrbitRange = 2.3f, OrbitSize = 0.3f, OrbitAgain = 0.5f, WaveSpeed = 9f, Sight = 13f;

        sealed class Wave { public Transform T; public float Size, Radius; public int Id; }

        readonly float[] left = new float[Skills.All.Length];
        readonly List<Transform> orbs = new List<Transform>();
        readonly List<Wave> waves = new List<Wave>();
        readonly List<Villain> seen = new List<Villain>();
        RunModel model;
        Arena arena;
        Hero hero;
        CameraRig rig;
        Transform bubble, ring;
        float angle, ringAge = 9f;
        int waveId;

        /// <summary>스킬이 발동했다(소리와 아이콘 연출용).</summary>
        public event Action<SkillId> Cast;

        public void Init(RunModel m, Arena a, Hero h, CameraRig camera)
        {
            model = m; arena = a; hero = h; rig = camera;
            bubble = Parts.Dot(transform, new Color(0.45f, 0.88f, 1f, 0.26f), 1f, 0.12f).transform;
            ring = Parts.Dot(transform, new Color(0.75f, 0.95f, 1f, 0.5f), 1f, 0.9f).transform;
            Hide();
        }

        /// <summary>새로 시작할 때 남아 있던 것을 치우고 곧 다시 쓰게 준비한다.</summary>
        public void ResetAll()
        {
            foreach (var w in waves) Destroy(w.T.gameObject);
            waves.Clear();
            for (int i = 0; i < left.Length; i++) left[i] = 0.5f + 0.2f * i;
            ringAge = 9f;
            Hide();
        }

        public void Hide()
        {
            foreach (var o in orbs) o.gameObject.SetActive(false);
            bubble.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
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
                    Vector3 v = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * new Vector3(0f, 6f, 5f);
                    arena.ThrowHoming(hero.Position + Vector3.up * 0.9f, v, seen[i % seen.Count], damage, splash);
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
                    arena.Drop(new Vector3(p.x + 2f, p.y + height, p.z), new Vector3(-2f / height, -1f, 0f) * 12f, damage * 2, splash + 0.9f, 2.2f);
                }
            }

            lv = model.LevelOf(SkillId.Freeze);
            if (Ready(SkillId.Freeze, Skills.FreezeEvery(lv), 8f, dt)) { arena.Freeze(Skills.FreezeSeconds(lv)); ringAge = 0f; }
            lv = model.LevelOf(SkillId.Wave);
            if (Ready(SkillId.Wave, Skills.WaveEvery(lv), Skills.WaveSize(lv), dt)) StartWave(Skills.WaveSize(lv));

            StepOrbit(model.LevelOf(SkillId.Orbit), damage, dt);
            StepWaves(damage, dt);
            if (model.State != RunState.Playing) { Hide(); return; }

            bubble.gameObject.SetActive(model.ShieldUp && !rig.FirstPerson);
            bubble.SetPositionAndRotation(hero.Position, rig.Rotation);
            bubble.localScale = Vector3.one * (2.2f + 0.05f * Mathf.Sin(Time.time * 4f));
            ringAge += dt;
            ring.gameObject.SetActive(ringAge < 0.5f);
            ring.SetPositionAndRotation(new Vector3(hero.Position.x, 0.06f, hero.Position.z), Quaternion.Euler(90f, 0f, 0f));
            ring.localScale = Vector3.one * ringAge * 60f;
        }

        void StepOrbit(int lv, int damage, float dt)
        {
            int n = lv == 0 ? 0 : Skills.OrbitCount(lv);
            while (orbs.Count < n)
            {
                var t = Parts.Pivot("Orb", transform, Vector3.zero);
                var r = Parts.Add(t, MeshFactory.Sphere, Materials.Latex, Vector3.zero, Vector3.one * OrbitSize);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                Hero.Paint(r, new Color(0.15f, 0.75f, 1f));
                orbs.Add(t);
            }
            angle += 3.4f * dt;
            for (int i = 0; i < orbs.Count; i++)
            {
                orbs[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                float a = angle + i * Mathf.PI * 2f / n;
                Vector3 p = hero.Position + new Vector3(Mathf.Cos(a) * OrbitRange, 0.05f + 0.12f * Mathf.Sin(a * 2f), Mathf.Sin(a) * OrbitRange);
                orbs[i].position = p;
                orbs[i].localScale = Vector3.one * (rig.FirstPerson ? 0.6f : 1f);     // 1인칭에서 앞을 가리지 않게
                arena.HitCircle(p, OrbitSize, damage, false, v =>
                {
                    if (Time.time < v.OrbitLock) return false;
                    v.OrbitLock = Time.time + OrbitAgain;
                    return true;
                });
            }
        }

        void StartWave(float size)
        {
            var t = Parts.Pivot("Wave", transform, new Vector3(hero.Position.x, 0.1f, hero.Position.z));
            for (int i = 0; i < 2; i++)
                Hero.Paint(Parts.Add(t, MeshFactory.Tube, Materials.Latex, Vector3.zero, new Vector3(1f - 0.12f * i, 3.4f - 1.4f * i, 1f - 0.12f * i)), new Color(0.05f + 0.2f * i, 0.5f + 0.2f * i, 1f));
            t.localScale = Vector3.zero;
            waves.Add(new Wave { T = t, Size = size, Radius = 0.5f, Id = waveId++ });
        }

        void StepWaves(int damage, float dt)
        {
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var w = waves[i];
                w.Radius += WaveSpeed * dt;
                Vector3 c = w.T.position;
                float fade = Mathf.Clamp01((w.Size - w.Radius) / 1.2f + 0.05f);
                w.T.localScale = new Vector3(w.Radius, 1.1f * fade, w.Radius);
                arena.HitCircle(c, w.Radius, damage, false, v =>
                {
                    if (v.LastWave == w.Id) return false;
                    v.LastWave = w.Id;
                    Vector3 d = v.Position - c;
                    d.y = 0f;
                    v.Knock(d.normalized * 10f);
                    return true;
                });
                if (w.Radius < w.Size) continue;
                Destroy(w.T.gameObject);
                waves.RemoveAt(i);
            }
        }
    }
}
