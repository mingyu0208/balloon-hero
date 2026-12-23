using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BalloonHero
{
    /// <summary>휴대폰 화면의 조이스틱 그림(왼쪽)과 점프, 시점 버튼(오른쪽 아래).</summary>
    public sealed class TouchPad : MonoBehaviour
    {
        /// <summary>쉬고 있는 조이스틱이 차지하는 폭. 스킬 아이콘은 이 오른쪽부터 놓는다.</summary>
        public const float LeftWidth = 236f;
        const float BaseSize = 180f, KnobSize = 78f;
        static readonly Vector2 Rest = new Vector2(126f, 118f);

        RectTransform stick, knob;
        Image back, tip;

        public void Init()
        {
            stick = UiFactory.Rect("Stick", transform, Vector2.zero, Rest, Vector2.one * BaseSize, Vector2.one * 0.5f);
            back = UiFactory.Icon(stick, UiFactory.Disc, Color.white);
            knob = UiFactory.Rect("Knob", stick, Vector2.one * 0.5f, Vector2.zero, Vector2.one * KnobSize);
            tip = UiFactory.Icon(knob, UiFactory.Disc, Color.white);
            Key("점프", new Vector2(-24f, 22f), 128f, 36).Pressed = () => GameInput.PadJumpFrame = Time.frameCount;
            Key("시점", new Vector2(-164f, 26f), 92f, 27).Pressed = () => GameInput.PadViewFrame = Time.frameCount;
        }

        TouchKey Key(string text, Vector2 pos, float size, int fontSize)
        {
            var r = UiFactory.Rect("Pad " + text, transform, new Vector2(1f, 0f), pos, Vector2.one * size);
            var key = r.gameObject.AddComponent<TouchKey>();
            key.Back = UiFactory.Icon(r, UiFactory.Disc, TouchKey.Idle);
            key.Back.raycastTarget = true;
            UiFactory.Label(UiFactory.Stretch("Label", r), text, fontSize, Color.white);
            return key;
        }

        void Update()
        {
            bool held = GameInput.StickHeld;
            Vector2 at = Rest;
            if (held)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, GameInput.StickOrigin, null, out at);
                at -= ((RectTransform)transform).rect.min;
            }
            stick.anchoredPosition = at;
            knob.anchoredPosition = GameInput.Move * (BaseSize - KnobSize) * 0.55f;
            back.color = new Color(0.02f, 0.05f, 0.12f, held ? 0.45f : 0.3f);
            tip.color = new Color(1f, 1f, 1f, held ? 0.75f : 0.4f);
        }
    }

    /// <summary>누르는 순간 반응하는 화면 버튼.</summary>
    public sealed class TouchKey : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public static readonly Color Idle = new Color(0.02f, 0.05f, 0.12f, 0.45f);
        static readonly Color Down = new Color(0.10f, 0.42f, 1f, 0.8f);

        public Image Back { get; set; }
        public System.Action Pressed { get; set; }

        public void OnPointerDown(PointerEventData e) { Back.color = Down; Pressed?.Invoke(); }
        public void OnPointerUp(PointerEventData e) => Back.color = Idle;
        void OnDisable() { if (Back != null) Back.color = Idle; }
    }
}
