using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>끝없는 땅. 주인공 둘레의 칸만 두고, 멀어진 칸을 앞쪽으로 옮겨 다시 쓴다.</summary>
    public sealed class World : MonoBehaviour
    {
        const int Kinds = 6, Reach = 2;     // 준비해 두는 칸 모양 수, 앞뒤로 두는 칸 수

        sealed class Tile { public Vector2Int Cell; public int Kind, Turn; public MeshFilter Filter; }

        readonly Mesh[] meshes = new Mesh[Kinds];
        readonly List<Scenery.Block>[] blocks = new List<Scenery.Block>[Kinds];
        readonly Dictionary<Vector2Int, Tile> tiles = new Dictionary<Vector2Int, Tile>();
        readonly List<Tile> spare = new List<Tile>();
        Transform ground, sky;
        Material groundMat, skyMat, props;
        Light sun;
        Ambience ambience;
        Vector2Int center = new Vector2Int(int.MinValue, 0);
        int chapter;

        public void Init()
        {
            groundMat = Materials.Create("Ground");
            skyMat = Materials.Create("Sky");
            props = Materials.Create("Solid");
            props.SetFloat("_Gloss", 0.06f);
            ground = Parts.Add(transform, MeshFactory.Quad, groundMat, Vector3.zero, new Vector3(150f, 150f, 1f), new Vector3(90f, 0f, 0f)).transform;
            ground.GetComponent<MeshRenderer>().receiveShadows = true;
            sky = Parts.Add(transform, MeshFactory.Sphere, skyMat, Vector3.zero, Vector3.one * 100f).transform;
            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = GameQuality.Phone ? LightShadows.Hard : LightShadows.Soft;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.3f;
            ambience = Parts.Pivot("Ambience", transform, Vector3.zero).gameObject.AddComponent<Ambience>();
            ambience.Init();
            for (int i = 0; i < (2 * Reach + 1) * (2 * Reach + 1); i++)
            {
                var r = Parts.Add(transform, MeshFactory.Quad, props, Vector3.zero, Vector3.one);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                spare.Add(new Tile { Filter = r.GetComponent<MeshFilter>() });
            }
        }

        public void SetChapter(int number)
        {
            if (chapter == number) return;
            chapter = number;
            var t = Theme.Of(number);
            for (int i = 0; i < Kinds; i++)
            {
                if (meshes[i] != null) Destroy(meshes[i]);
                meshes[i] = Scenery.Make(t, number * 100 + i, out blocks[i]);
            }
            Vector3 dir = t.SunDirection;
            sun.transform.rotation = Quaternion.LookRotation(-dir);
            Shader.SetGlobalVector("_SunDir", dir);
            Shader.SetGlobalVector("_SunCol", t.Sun);
            Shader.SetGlobalVector("_SkyCol", t.Sky);
            Shader.SetGlobalVector("_GndCol", t.Shade);
            Shader.SetGlobalVector("_FogCol", t.Fog);
            Shader.SetGlobalFloat("_CloudShade", 0.42f * t.Clouds);
            ambience.SetTheme(t);
            Shader.SetGlobalVector("_FogRange", new Vector4(t.FogEnd * 0.35f, t.FogEnd, 0f, 0f));
            groundMat.SetColor("_A", t.GroundA); groundMat.SetColor("_B", t.GroundB); groundMat.SetColor("_Line", t.Line);
            groundMat.SetFloat("_Tile", t.Tile); groundMat.SetFloat("_Crack", t.Crack); groundMat.SetFloat("_Ripple", t.Ripple); groundMat.SetFloat("_Sparkle", t.Sparkle);
            skyMat.SetColor("_Top", t.Top); skyMat.SetColor("_Hill", t.Hill);
            skyMat.SetFloat("_Stars", t.Stars); skyMat.SetFloat("_Clouds", t.Clouds); skyMat.SetFloat("_Disc", t.SunSize); skyMat.SetFloat("_Planet", t.Planets);
            foreach (var tile in tiles.Values) spare.Add(tile);
            tiles.Clear();
            center = new Vector2Int(int.MinValue, 0);
        }

        static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / Scenery.Size), Mathf.RoundToInt(p.z / Scenery.Size));
        static int Hash(Vector2Int c) { unchecked { int h = c.x * 73856093 ^ c.y * 19349663; h ^= h >> 13; h *= 1274126177; return (h ^ h >> 16) & 0x7fffffff; } }

        public void Follow(Vector3 hero, Vector3 camera)
        {
            ground.position = new Vector3(hero.x, 0f, hero.z);
            sky.position = camera;
            ambience.Follow(hero, Time.deltaTime);
            var at = CellOf(hero);
            if (at == center) return;
            center = at;
            var far = new List<Vector2Int>();
            foreach (var k in tiles.Keys) if (Mathf.Abs(k.x - at.x) > Reach || Mathf.Abs(k.y - at.y) > Reach) far.Add(k);
            foreach (var k in far) { spare.Add(tiles[k]); tiles.Remove(k); }
            for (int x = -Reach; x <= Reach; x++)
                for (int y = -Reach; y <= Reach; y++)
                {
                    var c = at + new Vector2Int(x, y);
                    if (tiles.ContainsKey(c)) continue;
                    var t = spare[spare.Count - 1];
                    spare.RemoveAt(spare.Count - 1);
                    int h = Hash(c);
                    t.Cell = c; t.Kind = h % Kinds; t.Turn = h / Kinds % 4;
                    t.Filter.sharedMesh = meshes[t.Kind];
                    t.Filter.transform.SetPositionAndRotation(new Vector3(c.x, 0f, c.y) * Scenery.Size, Quaternion.Euler(0f, t.Turn * 90f, 0f));
                    tiles[c] = t;
                }
        }

        /// <summary>카메라에서 이만큼 가까운 나무와 건물은 비쳐 보인다.</summary>
        public void SeeThrough(float distance) => props.SetFloat("_Near", distance);

        /// <summary>나무나 건물 속으로 들어가지 않게 밀어낸다.</summary>
        public Vector3 PushOut(Vector3 p, float radius, bool wideOnly = false)
        {
            if (!tiles.TryGetValue(CellOf(p), out var t)) return p;
            var q = Quaternion.Euler(0f, t.Turn * 90f, 0f);
            Vector3 origin = new Vector3(t.Cell.x, 0f, t.Cell.y) * Scenery.Size;
            foreach (var b in blocks[t.Kind])
            {
                if (wideOnly && !b.Wide) continue;
                Vector3 at = origin + q * new Vector3(b.At.x, 0f, b.At.y);
                float dx = p.x - at.x, dz = p.z - at.z, need = b.Radius + radius, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d >= need || p.y - radius > b.Height) continue;
                if (d < 0.01f) { dx = 1f; dz = 0f; d = 1f; }
                p.x = at.x + dx / d * need;
                p.z = at.z + dz / d * need;
            }
            return p;
        }

        /// <summary>from에서 to 사이에 건물이 있으면 그 앞까지의 비율(0~1). 카메라가 벽 속에 들어가지 않게 한다.</summary>
        public float Clear(Vector3 from, Vector3 to)
        {
            for (int i = 2; i <= 12; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / 12f);
                Vector3 q = PushOut(p, 0.25f, true);
                if ((q - p).sqrMagnitude > 0.0001f) return (i - 1) / 12f;
            }
            return 1f;
        }
    }
}
