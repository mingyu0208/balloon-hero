using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BalloonHero
{
    /// <summary>길에 놓인 상자와 거기서 나온 자석, 폭탄, 하트.</summary>
    public sealed class Crates : MonoBehaviour
    {
        const float Radius = 0.62f, Reach = 1.35f, Forget = 34f;
        const int Limit = 3;

        sealed class Thing { public Transform T; public ItemKind Kind; public float Age; public Vector3 At; }

        readonly List<Thing> boxes = new List<Thing>(), items = new List<Thing>();
        readonly Mesh[] meshes = new Mesh[4];       // 0은 상자, 나머지는 ItemKind 순서
        World world;
        float next;

        /// <summary>상자가 터졌다. 무엇이 나올지는 규칙이 정한다.</summary>
        public event Action<Vector3> Opened;
        public event Action<ItemKind, Vector3> Taken;

        public void Init(World ground) => world = ground;

        public void Clear()
        {
            foreach (Transform t in transform) Destroy(t.gameObject);
            boxes.Clear();
            items.Clear();
            next = 5f;
        }

        public int Count => boxes.Count;

        /// <summary>range 안에서 가장 가까운 상자.</summary>
        public bool Near(Vector3 from, float range, out Vector3 at) => Nearest(boxes, from, range, out at);
        public bool NearItem(Vector3 from, float range, out Vector3 at) => Nearest(items, from, range, out at);

        static bool Nearest(List<Thing> list, Vector3 from, float range, out Vector3 at)
        {
            at = default;
            float min = range * range;
            foreach (var b in list) { float d = (b.At - from).sqrMagnitude; if (d < min) { min = d; at = b.At; } }
            return min < range * range;
        }

        public bool Touches(Vector3 p, float radius)
        {
            foreach (var b in boxes) if ((b.At - p).sqrMagnitude < (Radius + radius) * (Radius + radius)) return true;
            return false;
        }

        /// <summary>물이 튄 자리의 상자를 터뜨린다.</summary>
        public void Splash(Vector3 p, float radius)
        {
            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                var b = boxes[i];
                if ((b.At - p).magnitude > Radius + radius) continue;
                boxes.RemoveAt(i);
                Destroy(b.T.gameObject);
                Opened?.Invoke(b.At);
            }
        }

        public void Drop(ItemKind kind, Vector3 at)
        {
            var t = Parts.Solid(transform, MeshOf((int)kind), Color.white, at, Vector3.zero, default, 0.25f).transform;
            items.Add(new Thing { T = t, Kind = kind, At = at });
        }

        public void Step(Vector3 hero, Vector3 going, float dt)
        {
            next -= dt;
            if (next <= 0f && boxes.Count < Limit)
            {
                next = Random.Range(9f, 15f);
                // 가는 쪽에 놓아서 지나가다 만나게 한다
                float a = going.sqrMagnitude > 1f ? Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg + Random.Range(-50f, 50f) : Random.Range(0f, 360f);
                Vector3 p = world.PushOut(hero + Quaternion.Euler(0f, a, 0f) * Vector3.forward * Random.Range(11f, 16f), 1f);
                p.y = 0.5f;
                var t = Parts.Solid(transform, MeshOf(0), Color.white, p, Vector3.zero, new Vector3(0f, Random.Range(0f, 90f), 0f), 0.08f).transform;
                boxes.Add(new Thing { T = t, At = p });
            }
            for (int i = boxes.Count - 1; i >= 0; i--)
            {
                var b = boxes[i];
                b.Age += dt;
                b.T.localScale = Vector3.one * Mathf.Clamp01(b.Age * 4f) * (1f + 0.04f * Mathf.Sin(b.Age * 5f));
                if ((b.At - hero).sqrMagnitude < Forget * Forget) continue;
                Destroy(b.T.gameObject);
                boxes.RemoveAt(i);
            }
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var b = items[i];
                b.Age += dt;
                b.T.localScale = Vector3.one * 0.62f * Ease.OutBack(Mathf.Clamp01(b.Age * 3f));
                b.T.SetPositionAndRotation(b.At + Vector3.up * (0.35f + 0.12f * Mathf.Sin(b.Age * 3.5f)), Quaternion.Euler(0f, b.Age * 110f, 0f));
                Vector3 d = b.At - hero;
                d.y = 0f;
                bool taken = b.Age > 0.35f && d.magnitude < Reach;
                if (!taken && d.magnitude < Forget) continue;
                Destroy(b.T.gameObject);
                items.RemoveAt(i);
                if (taken) Taken?.Invoke(b.Kind, b.At);
            }
        }

        Mesh MeshOf(int i)
        {
            if (meshes[i] != null) return meshes[i];
            var k = new Kit();
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Color steel = new Color(0.85f, 0.88f, 0.95f, 3f), gold = new Color(1f, 0.74f, 0.16f, 3f), red = new Color(0.95f, 0.16f, 0.24f, 2.5f);
            switch (i)
            {
                case 0:
                    Color wood = new Color(0.72f, 0.45f, 0.22f), dark = new Color(0.46f, 0.26f, 0.12f), blue = new Color(0.16f, 0.62f, 1f, 2f);
                    for (int j = 0; j < 4; j++) k.Box(V(0f, -0.36f + j * 0.24f, 0f), V(0.92f, 0.225f, 0.92f), wood * (0.92f + 0.05f * (j % 3)));
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2) { k.Box(V(x * 0.45f, 0f, z * 0.45f), V(0.15f, 1.02f, 0.15f), dark); k.Ball(V(x * 0.5f, 0.5f, z * 0.5f), 0.06f, gold, Kit.Still, 0f, 6); }
                    for (int s = 0; s < 4; s++)
                    {
                        // 네 면의 빛나는 물방울 무늬
                        var q = Quaternion.Euler(0f, s * 90f, 0f);
                        k.Box(q * V(0f, 0f, 0.47f), s % 2 == 0 ? V(0.98f, 0.10f, 0.06f) : V(0.06f, 0.10f, 0.98f), dark);
                        k.Add(MeshFactory.Drop, Matrix4x4.TRS(q * V(0f, -0.04f, 0.50f), q, V(0.20f, 0.20f, 0.05f)), blue, Kit.Still, 0.7f);
                    }
                    k.Add(MeshFactory.Drop, V(0f, 0.54f, 0f), V(0.14f, 0.10f, 0.14f), blue, default, Kit.Still, 0.7f);
                    break;
                case (int)ItemKind.Magnet:
                    k.Tube(new[] { V(-0.52f, 0.30f, 0f), V(-0.52f, -0.10f, 0f), V(-0.36f, -0.46f, 0f), V(0f, -0.62f, 0f), V(0.36f, -0.46f, 0f), V(0.52f, -0.10f, 0f), V(0.52f, 0.30f, 0f) }, 0.24f, 0.24f, red, red, 12, 5, 1f, Kit.Still, 0.2f);
                    for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * 0.52f, 0.34f, 0f), V(s * 0.52f, 0.66f, 0f) }, 0.245f, 0.245f, steel, steel, 12, 1, 1f, Kit.Still, 0.2f);
                    break;
                case (int)ItemKind.Bomb:
                    k.Ball(V(0f, -0.10f, 0f), 0.62f, new Color(0.10f, 0.11f, 0.20f, 3.5f), Kit.Still, 0f, 14);
                    k.Post(V(0f, 0.46f, 0f), 0.22f, 0.20f, 0.18f, steel, 12);
                    k.Tube(new[] { V(0f, 0.62f, 0f), V(0.06f, 0.82f, 0f), V(0.26f, 0.92f, 0f) }, 0.05f, 0.04f, new Color(0.9f, 0.8f, 0.6f), new Color(0.9f, 0.8f, 0.6f), 6, 4);
                    k.Ball(V(0.30f, 0.94f, 0f), 0.13f, new Color(1f, 0.62f, 0.12f), Kit.Still, 1f, 8);
                    for (int j = 0; j < 6; j++) { float a = j * 1.047f; k.Tube(new[] { V(0.30f, 0.94f, 0f), V(0.30f + Mathf.Cos(a) * 0.28f, 0.94f + Mathf.Sin(a) * 0.28f, 0f) }, 0.05f, 0.005f, new Color(1f, 0.85f, 0.3f), new Color(1f, 0.5f, 0.1f), 5, 1, 1f, Kit.Still, 1f); }
                    k.Ball(V(-0.24f, 0.16f, -0.44f), V(0.12f, 0.15f, 0.08f), Color.white, Kit.Still, 0.8f, 7).Ball(V(0.24f, 0.16f, 0.44f), V(0.12f, 0.15f, 0.08f), Color.white, Kit.Still, 0.8f, 7);
                    break;
                default:
                    for (int s = -1; s <= 1; s += 2) k.Add(MeshFactory.Ball(14), Matrix4x4.TRS(V(s * 0.24f, 0.02f, 0f), Quaternion.Euler(0f, 0f, s * 40f), V(0.38f, 0.66f, 0.30f)), new Color(1f, 0.20f, 0.36f, 3f), Kit.Still, 0.3f);
                    k.Ball(V(-0.30f, 0.34f, -0.25f), V(0.09f, 0.12f, 0.05f), Color.white, Kit.Still, 0.9f, 7).Ball(V(0.30f, 0.34f, 0.25f), V(0.09f, 0.12f, 0.05f), Color.white, Kit.Still, 0.9f, 7);
                    break;
            }
            return meshes[i] = k.Bake("Item " + i);
        }
    }
}
