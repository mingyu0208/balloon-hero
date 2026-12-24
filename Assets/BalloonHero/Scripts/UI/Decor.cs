using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonHero
{
    /// <summary>글자나 판을 위에서 아래로 물들인다.</summary>
    public sealed class Tint : BaseMeshEffect
    {
        public Color Top = Color.white, Bottom = Color.white;

        public void Set(Color top, Color bottom)
        {
            if (Top == top && Bottom == bottom) return;
            Top = top; Bottom = bottom;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper h)
        {
            if (!IsActive() || h.currentVertCount == 0) return;
            var v = new UIVertex();
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < h.currentVertCount; i++) { h.PopulateUIVertex(ref v, i); low = Mathf.Min(low, v.position.y); high = Mathf.Max(high, v.position.y); }
            for (int i = 0; i < h.currentVertCount; i++)
            {
                h.PopulateUIVertex(ref v, i);
                v.color = (Color)v.color * Color.Lerp(Bottom, Top, (v.position.y - low) / Mathf.Max(0.01f, high - low));
                h.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>모서리가 둥근 두꺼운 테두리.</summary>
    public sealed class Rim : Shadow
    {
        public float Width = 4f;

        public override void ModifyMesh(VertexHelper h)
        {
            if (!IsActive()) return;
            var list = new List<UIVertex>();
            h.GetUIVertexStream(list);
            int count = list.Count;
            var all = new List<UIVertex>(count * 17);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                var move = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * Width;
                for (int j = 0; j < count; j++) { var v = list[j]; v.position += move; v.color = effectColor; all.Add(v); }
            }
            all.AddRange(list);
            h.Clear();
            h.AddUIVertexTriangleStream(all);
        }
    }

    /// <summary>게임다운 두툼한 글자와 버튼.</summary>
    public static class Decor
    {
        public static readonly Color Ink = new Color(0.03f, 0.09f, 0.26f);

        public static Text Title(RectTransform r, string text, int size, Color top, Color bottom, float rim, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = UiFactory.Label(r, text, size, Color.white, align);
            Object.DestroyImmediate(t.GetComponent<Shadow>());
            t.gameObject.AddComponent<Tint>().Set(top, bottom);
            var o = t.gameObject.AddComponent<Rim>();
            o.effectColor = Ink;
            o.Width = rim;
            return t;
        }

        /// <summary>아래쪽이 두꺼워 눌러 보고 싶은 버튼.</summary>
        public static Button Chunky(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Color top, Color bottom, Color edge, System.Action act, int fontSize)
        {
            var root = UiFactory.Rect("Button " + text, parent, anchor, pos, size);
            var under = UiFactory.Panel(root, edge, true);
            var face = UiFactory.Stretch("Face", root);
            face.offsetMin = new Vector2(3f, 11f);
            face.offsetMax = new Vector2(-3f, -3f);
            UiFactory.Panel(face, Color.white).gameObject.AddComponent<Tint>().Set(top, bottom);
            var shine = UiFactory.Stretch("Shine", face);
            shine.anchorMin = new Vector2(0f, 0.54f);
            shine.offsetMin = new Vector2(10f, 0f);
            shine.offsetMax = new Vector2(-10f, -6f);
            UiFactory.Panel(shine, new Color(1f, 1f, 1f, 0.26f)).pixelsPerUnitMultiplier = 2f;
            Title(UiFactory.Stretch("Label", face), text, fontSize, Color.white, new Color(1f, 0.97f, 0.86f), 3.5f);
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = under;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => act());
            root.gameObject.AddComponent<Press>().Face = face;
            return b;
        }
    }

    /// <summary>누르면 버튼 윗면이 쑥 들어간다.</summary>
    public sealed class Press : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        public RectTransform Face { get; set; }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => Face.anchoredPosition = new Vector2(0f, -3f);
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => Face.anchoredPosition = new Vector2(0f, 4f);
        void OnDisable() { if (Face != null) Face.anchoredPosition = new Vector2(0f, 4f); }
    }
}
