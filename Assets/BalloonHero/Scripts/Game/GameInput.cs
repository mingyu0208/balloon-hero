using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BalloonHero
{
    /// <summary>
    /// 키보드, 마우스, 터치 입력을 한곳에서 읽는다.
    /// 휴대폰은 화면 왼쪽을 누른 손가락이 조이스틱, 오른쪽을 누른 손가락이 시점 회전이 된다.
    /// </summary>
    public static class GameInput
    {
        const int None = -1;
        const float LeftSide = 0.45f, MouseDegrees = 2.4f, SwipeDegrees = 210f;
        const string LookKey = "BalloonHero.Look";

        static readonly List<RaycastResult> hits = new List<RaycastResult>();
        static bool touched;
        static int frame = -1, stickFinger = None, lookFinger = None;
        static Vector2 stickNow, lookDelta;
        static float lookSpeed = -1f;

        /// <summary>휴대폰이거나 화면을 한 번이라도 터치했으면 참. 화면 버튼을 보여줄지 정한다.</summary>
        public static bool TouchMode => touched || (touched = Application.isMobilePlatform || Input.touchCount > 0);

        /// <summary>화면 버튼을 누른 프레임. TouchPad가 채운다.</summary>
        public static int PadJumpFrame { get; set; } = -10;
        public static int PadViewFrame { get; set; } = -10;
        public static int PadBombFrame { get; set; } = -10;

        /// <summary>조이스틱을 누르고 있는지와 처음 누른 자리(화면 좌표).</summary>
        public static bool StickHeld { get { ReadTouches(); return stickFinger != None; } }
        public static Vector2 StickOrigin { get; private set; }
        /// <summary>조이스틱을 끝까지 민 것으로 치는 거리(픽셀).</summary>
        public static float StickReach => Screen.height * 0.14f;
        public static bool Swiping { get { ReadTouches(); return lookFinger != None; } }

        /// <summary>화면 회전 속도(0~1).</summary>
        public static float LookSpeed
        {
            get => lookSpeed >= 0f ? lookSpeed : lookSpeed = PlayerPrefs.GetFloat(LookKey, 0.5f);
            set { lookSpeed = value; PlayerPrefs.SetFloat(LookKey, value); }
        }

        /// <summary>이동. x는 오른쪽, y는 앞. 길이는 1을 넘지 않는다.</summary>
        public static Vector2 Move
        {
            get
            {
                ReadTouches();
                Vector2 m = stickFinger == None ? Vector2.zero : (stickNow - StickOrigin) / StickReach;
                if (m.magnitude < 0.12f) m = Vector2.zero;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) m.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) m.x += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) m.y -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) m.y += 1f;
                return Vector2.ClampMagnitude(m, 1f);
            }
        }

        /// <summary>이번 프레임에 돌린 시점(도).</summary>
        public static Vector2 Look
        {
            get
            {
                ReadTouches();
                float k = 0.4f + 1.2f * LookSpeed;
                Vector2 d = lookDelta / Mathf.Max(1, Screen.height) * SwipeDegrees * k;
                // 터치 화면은 손가락을 마우스로도 흉내 내므로 마우스가 잠겼을 때만 읽는다
                if (Cursor.lockState == CursorLockMode.Locked) d += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * MouseDegrees * k;
                return d;
            }
        }

        // 버튼 이벤트가 이번 프레임의 게임 계산보다 늦게 올 수 있어 다음 프레임까지 인정한다. 공중에서는 다시 뛰지 않는다.
        public static bool Jump => Time.frameCount - PadJumpFrame <= 1 || Input.GetKeyDown(KeyCode.Space);
        public static bool Bomb => Time.frameCount - PadBombFrame == 1 || Input.GetKeyDown(KeyCode.B);
        /// <summary>1인칭과 3인칭 바꾸기.</summary>
        public static bool ToggleView => Time.frameCount - PadViewFrame == 1 || Input.GetKeyDown(KeyCode.V);
        /// <summary>Esc. 안드로이드의 뒤로 가기도 같은 키로 들어온다.</summary>
        public static bool PauseKey => Input.GetKeyDown(KeyCode.Escape);
        public static bool Clicked => Input.GetMouseButtonDown(0);
        public static Vector2 Pointer => Input.mousePosition;

        /// <summary>숫자 1~3으로 고른 카드(0부터). 안 눌렀으면 -1.</summary>
        public static int PickKey
        {
            get
            {
                for (int i = 0; i < 3; i++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) return i;
                return -1;
            }
        }

        static void ReadTouches()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            lookDelta = Vector2.zero;
            bool stick = false, look = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && !OnUi(t.position))
                {
                    if (t.position.x < Screen.width * LeftSide) { if (stickFinger == None) { stickFinger = t.fingerId; StickOrigin = t.position; } }
                    else if (lookFinger == None) lookFinger = t.fingerId;
                }
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                if (t.fingerId == stickFinger)
                {
                    stick = true;
                    stickNow = t.position;
                    // 손가락이 멀리 가면 조이스틱이 따라와서 방향을 바로 바꿀 수 있다
                    Vector2 d = stickNow - StickOrigin;
                    if (d.magnitude > StickReach * 1.4f) StickOrigin = stickNow - d.normalized * StickReach * 1.4f;
                }
                else if (t.fingerId == lookFinger) { look = true; lookDelta = t.deltaPosition; }
            }
            if (!stick) stickFinger = None;
            if (!look) lookFinger = None;
        }

        static bool OnUi(Vector2 screen)
        {
            if (EventSystem.current == null) return false;
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, hits);
            return hits.Count > 0;
        }
    }
}
