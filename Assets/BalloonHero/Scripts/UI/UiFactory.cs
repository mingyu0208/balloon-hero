using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonHero
{
    public static class Ease
    {
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float OutBack(float t) { const float c = 1.70158f; t -= 1f; return 1f + (c + 1f) * t * t * t + c * t * t; }

        /// <summary>일시정지 중에도 UI가 움직이도록 현실 시간으로 흐른다.</summary>
        public static IEnumerator Tween(float seconds, Action<float> apply, Func<float, float> ease)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds) { apply(ease(t)); yield return null; }
            apply(1f);
        }
    }

    /// <summary>색상표와 UI 부품. 그림 파일 없이 스프라이트를 코드로 그린다.</summary>
    public static class UiFactory
    {
        public static readonly Color Navy = new Color(0.02f, 0.05f, 0.12f, 0.86f);
        public static readonly Color Blue = new Color(0.10f, 0.42f, 1f);
        public static readonly Color Cyan = new Color(0.40f, 0.86f, 1f);
        public static readonly Color Gold = new Color(1f, 0.76f, 0.22f);
        public static readonly Color Red = new Color(1f, 0.35f, 0.38f);
        public static readonly Color Dim = new Color(1f, 1f, 1f, 0.16f);

        static Font font;
        static Sprite rounded, heart, disc, arrow;

        static Font Font => font != null ? font : font = Resources.Load<Font>("Fonts/Jua");
        static Sprite Rounded => rounded != null ? rounded : rounded = Draw(64, 30f, (x, y) =>
        {
            float qx = Mathf.Max(Mathf.Abs(x) - 2f, 0f), qy = Mathf.Max(Mathf.Abs(y) - 2f, 0f);
            return 29f - Mathf.Sqrt(qx * qx + qy * qy);
        });
        public static Sprite Disc => disc != null ? disc : disc = Draw(128, 0f, (x, y) => 63f - Mathf.Sqrt(x * x + y * y));
        /// <summary>위쪽을 가리키는 세모.</summary>
        public static Sprite Arrow => arrow != null ? arrow : arrow = Draw(64, 0f, (x, y) => Mathf.Min(y + 20f, (24f - y) * 0.5f - Mathf.Abs(x) * 0.85f));
        /// <summary>글꼴에 있는 글자인지. 없는 글자는 웹에서 빈칸으로 나온다.</summary>
        public static bool Knows(char c) => Font.HasCharacter(c);
        public static Sprite Heart => heart != null ? heart : heart = Draw(64, 0f, (x, y) =>
        {
            // 하트 곡선 (x²+y²-1)³ = x²y³
            float F(float px, float py)
            {
                float u = px / 25f, v = (py + 3f) / 25f, a = u * u + v * v - 1f;
                return a * a * a - u * u * v * v * v;
            }
            // 기울기로 나눠 실제 거리에 가깝게 만들면 가장자리가 매끈하다
            float f = F(x, y), gx = (F(x + 0.5f, y) - F(x - 0.5f, y)), gy = (F(x, y + 0.5f) - F(x, y - 0.5f));
            return 0.5f - f / Mathf.Max(0.004f, Mathf.Sqrt(gx * gx + gy * gy));
        });

        public static Sprite Draw(int size, float border, Func<float, float, float> distance)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(distance(x + 0.5f - size / 2f, y + 0.5f - size / 2f)));
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot ?? anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var r = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one * 0.5f);
            r.anchorMax = Vector2.one;
            return r;
        }

        /// <summary>창 뒤를 어둡게 덮는다. 노치 옆 여백까지 덮도록 부모보다 크게 깐다.</summary>
        public static void Shade(Transform parent, Color c)
        {
            var r = Stretch("Shade", parent);
            r.sizeDelta = Vector2.one * 1200f;
            r.gameObject.AddComponent<Image>().color = c;
        }

        public static Image Panel(RectTransform r, Color c, bool raycast = false)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = Rounded;
            i.type = Image.Type.Sliced;
            i.color = c;
            i.raycastTarget = raycast;
            return i;
        }

        /// <summary>얇은 막대에서 둥근 모서리가 뾰족하게 눌리지 않도록 모서리를 높이에 맞춰 줄인다.</summary>
        static Image Thin(Image i, float height)
        {
            i.pixelsPerUnitMultiplier = Mathf.Max(1f, 60f / height);
            return i;
        }

        public static Image Icon(RectTransform r, Sprite sprite, Color c)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = c;
            i.raycastTarget = false;
            return i;
        }

        public static Image HeartIcon(RectTransform r, Color c) => Icon(r, Heart, c);

        public static Text Label(RectTransform r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = c;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var s = r.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0.02f, 0.08f, 0.7f);
            s.effectDistance = new Vector2(0f, -3f);
            return t;
        }

        public static Button Button(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Color c, Action onClick, int fontSize = 34)
        {
            var r = Rect("Button " + text, parent, anchor, pos, size);
            var img = Panel(r, c, true);
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.selectedColor = Color.white;
            b.colors = colors;
            // 스페이스바가 마지막으로 누른 버튼을 다시 누르지 않게 한다(스페이스는 점프 키)
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => onClick());
            Label(Stretch("Label", r), text, fontSize, Color.white);
            return b;
        }

        public static Image Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var back = Rect("Bar", parent, anchor, pos, size);
            Thin(Panel(back, Dim), size.y);
            // 폭을 앵커로 조절한다. 둥근 모서리가 찌그러지지 않는다.
            return Thin(Panel(Stretch("Fill", back), c), size.y);
        }

        public static void SetBar(Image fill, float v)
        {
            fill.enabled = v > 0.005f;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1f);
        }

        public static Slider Slider(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float value, Action<float> onChange)
        {
            var root = Rect("Slider", parent, anchor, pos, size);
            Thin(Panel(root, Dim, true), size.y);
            var fill = Thin(Panel(Stretch("Fill", root), Blue), size.y);
            var area = Stretch("Handle Area", root);
            var handle = Rect("Handle", area, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 20f), Vector2.one * 0.5f);
            var hi = Panel(handle, Color.white, true);
            var s = root.gameObject.AddComponent<Slider>();
            s.targetGraphic = hi;
            s.fillRect = fill.rectTransform;
            s.handleRect = handle;
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            s.value = value;
            s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }
    }
}
