using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>날아다니는 물풍선, 악당, 가시공을 움직이고 충돌을 알린다. 점수나 목숨은 모른다.</summary>
    public sealed class Arena : MonoBehaviour
    {
        const float SpawnNear = 16f, SpawnFar = 20f, Lost = 27f;

        readonly List<Villain> villains = new List<Villain>();
        readonly List<WaterBalloon> balloons = new List<WaterBalloon>();
        readonly List<Spike> spikes = new List<Spike>();
        Hero hero;
        World world;
        int thrown;
        float freezeLeft;

        public event Action<Villain, int, bool> VillainHit;   // 악당, 피해, 직접 던졌는지
        /// <summary>물풍선이 상자에 닿았는지 알려 주는 곳.</summary>
        public Func<WaterBalloon, bool> HitsBox;
        public event Action<WaterBalloon, int> Splashed;      // 두 번째 값: 맞힌 개수
        public event Action<Spike> SpikeDown;
        public event Action<Spike> SpikeThrown;
        public event Action<Villain, Spike> HeroTouched;      // 둘 중 하나는 null

        public IReadOnlyList<Villain> Villains => villains;
        public IReadOnlyList<Spike> Spikes => spikes;

        public void Init(Hero player, World ground) { hero = player; world = ground; }

        public Villain Boss
        {
            get
            {
                Villain boss = null;
                foreach (var v in villains) if (v.Kind == VillainKind.Boss && (boss == null || v.Final)) boss = v;
                return boss;
            }
        }

        /// <summary>range 안의 악당을 가까운 순서로 담는다.</summary>
        public void Collect(Vector3 from, float range, List<Villain> into)
        {
            into.Clear();
            foreach (var v in villains) if ((v.Position - from).sqrMagnitude < range * range) into.Add(v);
            into.Sort((a, b) => (a.Position - from).sqrMagnitude.CompareTo((b.Position - from).sqrMagnitude));
        }

        public Villain Nearest(Vector3 from, float range)
        {
            Villain best = null;
            float min = range * range;
            foreach (var v in villains) { float d = (v.Position - from).sqrMagnitude; if (d < min) { min = d; best = v; } }
            return best;
        }

        /// <summary>안개 너머 자리. 주인공이 가는 쪽에서 더 자주 나온다.</summary>
        Vector3 Edge()
        {
            float a = UnityEngine.Random.Range(0f, 360f);
            Vector3 go = hero.Velocity;
            if (go.sqrMagnitude > 4f && UnityEngine.Random.value < 0.5f) a = Mathf.Atan2(go.x, go.z) * Mathf.Rad2Deg + UnityEngine.Random.Range(-55f, 55f);
            Vector3 p = hero.Position + Quaternion.Euler(0f, a, 0f) * Vector3.forward * UnityEngine.Random.Range(SpawnNear, SpawnFar);
            p.y = 0.6f;
            return world.PushOut(p, 1f);
        }

        public Villain Spawn(VillainKind kind, float speed, int hp)
        {
            var v = Villain.Create(transform, kind, Edge(), speed, hp);
            v.Frozen = freezeLeft > 0f;
            villains.Add(v);
            return v;
        }

        public WaterBalloon Throw(Vector3 from, Vector3 target, int damage, float splash, float size) =>
            Add(WaterBalloon.Create(transform, from, WaterBalloon.Aim(from, target), thrown++, damage, splash, size, true));

        public WaterBalloon ThrowHoming(Vector3 from, Vector3 velocity, Villain target, int damage, float splash) =>
            Add(WaterBalloon.Create(transform, from, velocity, thrown++, damage, splash, 1f, false).Chase(target));

        /// <summary>하늘에서 떨어지는 큰 물풍선.</summary>
        public WaterBalloon Drop(Vector3 from, Vector3 velocity, int damage, float splash, float size) =>
            Add(WaterBalloon.Create(transform, from, velocity, thrown++, damage, splash, size, false));

        WaterBalloon Add(WaterBalloon b) { balloons.Add(b); return b; }

        public void Freeze(float seconds) => freezeLeft = Mathf.Max(freezeLeft, seconds);

        /// <summary>주인공 둘레의 악당을 밀어낸다.</summary>
        public void Blast(Vector3 from, float range, float force)
        {
            foreach (var v in villains)
            {
                Vector3 d = v.Position - from;
                d.y = 0f;
                if (d.magnitude < range + v.Radius) v.Knock(d.normalized * force);
            }
        }

        public void Remove(Villain v, Vector3 push) { if (villains.Remove(v)) v.Die(push); }

        public void ClearSpikes() { foreach (var s in spikes) Destroy(s.gameObject); spikes.Clear(); }

        public void Clear()
        {
            foreach (Transform t in transform) Destroy(t.gameObject);
            villains.Clear(); balloons.Clear(); spikes.Clear();
            freezeLeft = 0f;
        }

        /// <summary>원 안의 악당을 맞힌다. 도중에 악당이 사라져도 안전하다.</summary>
        public int HitCircle(Vector3 center, float radius, int damage, bool direct, Func<Villain, bool> accept = null)
        {
            int hits = 0;
            for (int i = villains.Count - 1; i >= 0; i--)
            {
                if (i >= villains.Count) continue;
                var v = villains[i];
                if ((v.Position - center).magnitude > radius + v.Radius || accept != null && !accept(v)) continue;
                hits++;
                VillainHit?.Invoke(v, damage, direct);
            }
            return hits;
        }

        public void Step(float dt)
        {
            freezeLeft -= dt;
            bool frozen = freezeLeft > 0f;
            Vector3 h = hero.Position;
            for (int i = villains.Count - 1; i >= 0; i--)
            {
                if (i >= villains.Count) continue;
                var v = villains[i];
                v.Frozen = frozen;
                if (frozen) continue;
                v.Step(h, world, dt);
                Vector3 d = v.Position - h;
                // 멀리 떨어진 악당은 앞쪽으로 옮겨 다시 쫓아오게 한다
                if (d.x * d.x + d.z * d.z > Lost * Lost) { v.MoveTo(Edge()); continue; }
                if (v.WantsThrow) ThrowSpikes(v, h);
                if (d.magnitude < v.Radius * 0.92f + Hero.Radius * 0.85f) HeroTouched?.Invoke(v, null);
            }
            Separate();
            StepSpikes(h, dt);
            StepBalloons(dt);
        }

        void ThrowSpikes(Villain v, Vector3 target)
        {
            int n = v.Kind == VillainKind.Boss ? v.Final ? 5 : 3 : 1;
            Vector3 from = v.ThrowPoint, to = target - from;
            for (int i = 0; i < n; i++)
            {
                var s = Spike.Create(transform, from, from + Quaternion.Euler(0f, (i - (n - 1) * 0.5f) * 17f, 0f) * to, 8f);
                spikes.Add(s);
                if (i == 0) SpikeThrown?.Invoke(s);
            }
        }

        void Separate()
        {
            for (int i = 0; i < villains.Count; i++)
                for (int j = i + 1; j < villains.Count; j++)
                {
                    Villain a = villains[i], b = villains[j];
                    Vector3 d = b.Position - a.Position;
                    float need = (a.Radius + b.Radius) * 0.95f;
                    if (d.sqrMagnitude >= need * need) continue;
                    d.y = 0f;
                    float len = d.magnitude;
                    d = len > 0.01f ? d / len : Vector3.right;
                    float push = Mathf.Max(0f, need - len) * 0.3f, share = a.Radius * a.Radius / (a.Radius * a.Radius + b.Radius * b.Radius);
                    a.Shift(-d * push * (1f - share));
                    b.Shift(d * push * share);
                }
        }

        void StepSpikes(Vector3 h, float dt)
        {
            for (int i = spikes.Count - 1; i >= 0; i--)
            {
                if (i >= spikes.Count) continue;
                var s = spikes[i];
                s.Fly(dt);
                bool touch = (s.Position - h).magnitude < Spike.Radius + Hero.Radius * 0.8f;
                if (!touch && s.Position.y > 0.12f) continue;
                spikes.RemoveAt(i);
                if (touch) HeroTouched?.Invoke(null, s); else SpikeDown?.Invoke(s);
                Destroy(s.gameObject);
            }
        }

        void StepBalloons(float dt)
        {
            for (int i = balloons.Count - 1; i >= 0; i--)
            {
                if (i >= balloons.Count) continue;
                var b = balloons[i];
                if (b.Homing && (b.Target == null || !b.Target.Alive)) b.Target = Nearest(b.Position, 14f);
                b.Fly(dt);
                Vector3 p = b.Position;
                bool pop = p.y < 0.12f || HitsBox != null && HitsBox(b);
                Villain hit = null;
                if (!b.Passing) foreach (var v in villains) if ((v.Position - p).magnitude < v.Radius + b.HitRadius + (b.IsDragon ? 0.35f : 0f)) { pop = true; hit = v; break; }
                for (int j = spikes.Count - 1; j >= 0; j--)
                {
                    if ((spikes[j].Position - p).magnitude > Spike.Radius + b.HitRadius + 0.1f) continue;
                    pop = true;
                    SpikeDown?.Invoke(spikes[j]);
                    Destroy(spikes[j].gameObject);
                    spikes.RemoveAt(j);
                }
                if (!pop && (p - hero.Position).sqrMagnitude < 40f * 40f) continue;
                if (hit != null && b.Pierce > 0)
                {
                    Splashed?.Invoke(b, HitCircle(p, b.Splash, b.Damage, b.Thrown));
                    // 방금 맞은 악당 말고 다른 악당을 먼저 쫓는다
                    Villain next = null;
                    float min = 14f * 14f;
                    foreach (var v in villains) { float d = (v.Position - p).sqrMagnitude; if (v != hit && d < min) { min = d; next = v; } }
                    b.Pass(next != null ? next : hit.Alive ? hit : null);
                    continue;
                }
                balloons.RemoveAt(i);
                b.Pop();
                Splashed?.Invoke(b, HitCircle(p, b.Splash, b.Damage, b.Thrown));
            }
        }
    }
}
