using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>첫 화면의 무대: 앞에는 히어로, 뒤에는 고른 단계의 대장과 부하들이 서서 노려본다.</summary>
    public sealed class TitleCast : MonoBehaviour
    {
        readonly List<Villain> cast = new List<Villain>();
        float act;

        public void Clear()
        {
            foreach (var v in cast) if (v != null) Destroy(v.gameObject);
            cast.Clear();
        }

        void Gather(Hero hero, CameraRig rig, World world)
        {
            // 나무나 건물에 가리지 않는 쪽을 골라 선다
            Vector3 at = hero.Position + Vector3.up;
            float best = -1f, face = 0f;
            for (int i = 0; i < 24; i++)
            {
                var q = Quaternion.Euler(0f, i * 15f, 0f);
                Vector3 view = at + q * Vector3.right * 2f;
                float open = 1.4f * world.Clear(view, view + q * new Vector3(0f, 0f, -7f)) + world.Clear(at, at + q * new Vector3(3.2f, 0f, 4.2f)) + 0.7f * world.Clear(at, at + q * new Vector3(-2.6f, 0f, 2.6f)) + 0.5f * world.Clear(view, view + q * new Vector3(-1.5f, 0f, -6f));
                if (open > best + 0.01f) { best = open; face = i * 15f; }
            }
            rig.Turn(new Vector2(Mathf.DeltaAngle(rig.Yaw, face), 0f));
            var turn = Quaternion.Euler(0f, face, 0f);
            void Put(VillainKind kind, float x, float z)
            {
                Vector3 p = world.PushOut(hero.Position + turn * new Vector3(x, 0f, z), Villain.SizeOf(kind) + 0.2f);
                cast.Add(Villain.Create(transform, kind, p, 0f, 5));
            }
            Put(VillainKind.Boss, 2.9f, 3.9f);
            Put(VillainKind.Walker, -2.5f, 1.5f);
            Put(VillainKind.Runner, -1.7f, 3.6f);
            Put(VillainKind.Thrower, -4.2f, 3.4f);
            Put(VillainKind.Flyer, 0.4f, 4.6f);
            hero.ThrowPose(rig.Eye);
            act = 2.2f;
        }

        public void Step(Hero hero, CameraRig rig, World world, float dt)
        {
            if (cast.Count == 0) Gather(hero, rig, world);
            Vector3 eye = hero.Position + Quaternion.Euler(0f, rig.Yaw, 0f) * new Vector3(1.2f, 0f, -6f);
            foreach (var v in cast) v.Step(eye, world, dt);
            act -= dt;
            if (act <= 0f) { act = Random.Range(2.4f, 3.8f); hero.ThrowPose(eye); if (Random.value < 0.6f) hero.Jump(); }
            hero.Step(Vector3.zero, 0f, world, dt);
        }
    }
}
