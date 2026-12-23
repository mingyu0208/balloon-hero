using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BalloonHero
{
    public static class Materials
    {
        static Material solid, latex, water, blob;

        public static Material Solid => solid != null ? solid : solid = Create("Solid");
        public static Material Latex => latex != null ? latex : latex = Create("Latex");
        public static Material Water => water != null ? water : water = Create("Water");
        public static Material Blob => blob != null ? blob : blob = Create("Blob");

        public static Material Create(string shaderName)
        {
            var shader = Resources.Load<Shader>("Shaders/" + shaderName);
            if (shader == null) throw new InvalidOperationException("셰이더를 찾을 수 없습니다: Resources/Shaders/" + shaderName);
            return new Material(shader) { name = shaderName, enableInstancing = true };
        }
    }

    /// <summary>캐릭터를 이루는 도형 조각을 붙이고 색을 바꾼다.</summary>
    public static class Parts
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int SoftId = Shader.PropertyToID("_Soft");
        static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        public static Transform Pivot(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        public static MeshRenderer Add(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var t = Pivot(mesh.name, parent, pos);
            t.localScale = scale;
            t.localRotation = Quaternion.Euler(euler);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        public static MeshRenderer Solid(Transform parent, Mesh mesh, Color c, Vector3 pos, Vector3 scale, Vector3 euler = default, float glow = 0f)
        {
            var r = Add(parent, mesh, Materials.Solid, pos, scale, euler);
            Block.Clear();
            Block.SetColor(ColorId, c);
            Block.SetFloat(GlowId, glow);
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            r.SetPropertyBlock(Block);
            return r;
        }

        public static MeshRenderer Dot(Transform parent, Color c, float size, float soft)
        {
            var r = Add(parent, MeshFactory.Quad, Materials.Blob, Vector3.zero, Vector3.one * size);
            Tint(r, c, soft);
            return r;
        }

        public static void Tint(Renderer r, Color c, float soft)
        {
            Block.Clear();
            Block.SetColor(ColorId, c);
            Block.SetFloat(SoftId, soft);
            r.SetPropertyBlock(Block);
        }

        /// <summary>흰자, 눈동자, 눈썹으로 된 눈 한 쌍. 얼굴 앞쪽은 -z.</summary>
        public static void Eyes(Transform face, float y, float gap, float size, Color iris, float browTilt, Color brow)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float z = -Mathf.Sqrt(Mathf.Max(0.1f, 0.92f - gap * gap - y * y));
                Solid(face, MeshFactory.Sphere, Color.white, new Vector3(s * gap, y, z), new Vector3(size, size * 1.2f, size * 0.5f), default, 0.7f);
                Solid(face, MeshFactory.Sphere, iris, new Vector3(s * gap * 0.92f, y - size * 0.1f, z - size * 0.38f), new Vector3(size * 0.52f, size * 0.62f, size * 0.25f));
                Solid(face, MeshFactory.Sphere, Color.white, new Vector3(s * gap * 0.92f - size * 0.16f, y + size * 0.18f, z - size * 0.6f), Vector3.one * size * 0.15f, default, 1f);
                if (browTilt != 0f)
                    Solid(face, MeshFactory.Sphere, brow, new Vector3(s * gap, y + size * 1.05f, z - size * 0.25f),
                        new Vector3(size * 1.25f, size * 0.3f, size * 0.4f), new Vector3(0f, 0f, s * browTilt));
            }
        }

    }
}
