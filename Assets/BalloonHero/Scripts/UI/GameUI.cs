using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BalloonHero
{
    /// <summary>HUD와 제목/일시정지/결과 화면. RunModel을 읽기만 하고 바꾸지 않는다.</summary>
    public sealed class GameUI : MonoBehaviour
    {
        static readonly Vector2 Mid = Vector2.one * 0.5f, Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f);

        GameManager game;
        GameAudio sound;
        Camera cam;
        Canvas canvas;
        RectTransform root, hud, title, pause, result, floats, naming, talk;
        Text score, clock, level, banner, resultTitle, resultBody, resultRecord, prompt, bossName, talkName, talkText;
        Image xpFill, bossFill, flash, cross;
        readonly Image[] arrows = new Image[8];
        RectTransform bossBar;
        SkillBar skillBar;
        TouchKey bombKey;
        Text bombCount;
        CardPicker picker;
        TouchPad pad;
        CanvasScaler scaler;
        InputField nameField;
        Coroutine talkRoutine;
        readonly Image[] hearts = new Image[RunModel.MaxLives];
        Button nextButton, retryButton;
        Coroutine bannerRoutine, flashRoutine, showRoutine;
        float shownScore, shownXp;
        bool record;
        Rect safe;
        Vector4 insets;     // 웹 페이지가 알려 준 노치 여백(왼쪽, 아래, 오른쪽, 위 비율)
        Vector2Int size;

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void ShowPage(int menu);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void AskNamePage(string now, int max);
#else
        static void ShowPage(int menu) { }
#endif

        public void Init(GameManager manager, GameAudio audio, Camera camera)
        {
            game = manager; sound = audio; cam = camera;

            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;     // 가로/세로 화면 모두 대응
            gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(game.transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var f = UiFactory.Stretch("Flash", transform);
            flash = f.gameObject.AddComponent<Image>();
            flash.raycastTarget = false;
            flash.color = Color.clear;
            root = UiFactory.Stretch("Safe Area", transform);
            floats = UiFactory.Stretch("Float Texts", root);
            BuildHud();
            BuildTitle();
            BuildPause();
            BuildResult();
            BuildTalk();
            BuildName();
            picker = UiFactory.Stretch("Cards", root).gameObject.AddComponent<CardPicker>();
            picker.Init(game.Model, game.Choose);
            picker.Close();
            skillBar = UiFactory.Stretch("Skill Bar", root).gameObject.AddComponent<SkillBar>();
            skillBar.Init(game.Model);
            pad = UiFactory.Stretch("Touch Pad", hud).gameObject.AddComponent<TouchPad>();
            pad.Init();
            pad.gameObject.SetActive(false);
            banner = UiFactory.Label(UiFactory.Rect("Banner", root, Mid, new Vector2(0f, 110f), new Vector2(600f, 90f)), "", 64, Color.white);
            banner.gameObject.SetActive(false);
        }

        void BuildHud()
        {
            hud = UiFactory.Stretch("HUD", root);
            var line = UiFactory.Stretch("Xp Line", hud);
            line.anchorMin = new Vector2(0f, 1f);
            line.offsetMin = new Vector2(20f, -28f);
            line.offsetMax = new Vector2(-20f, -10f);
            UiFactory.Panel(line, new Color(0.02f, 0.05f, 0.12f, 0.55f)).pixelsPerUnitMultiplier = 3.4f;
            xpFill = UiFactory.Panel(UiFactory.Stretch("Xp", line), UiFactory.Cyan);
            xpFill.pixelsPerUnitMultiplier = 3.4f;
            var corner = new Vector2(0f, 1f);
            level = UiFactory.Label(UiFactory.Rect("Level", hud, corner, new Vector2(26f, -36f), new Vector2(200f, 50f)), "", 44, Color.white, TextAnchor.MiddleLeft);
            score = UiFactory.Label(UiFactory.Rect("Score", hud, corner, new Vector2(26f, -84f), new Vector2(300f, 30f)), "0", 26, UiFactory.Gold, TextAnchor.MiddleLeft);
            clock = UiFactory.Label(UiFactory.Rect("Clock", hud, Top, new Vector2(0f, -36f), new Vector2(400f, 38f)), "", 32, Color.white);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i] = UiFactory.HeartIcon(UiFactory.Rect("Heart", hud, Vector2.one, new Vector2(-206f + i * 54f, -38f), new Vector2(52f, 52f)), UiFactory.Red);
            UiFactory.Button(hud, "II", Vector2.one, new Vector2(-24f, -36f), new Vector2(56f, 56f), UiFactory.Navy, Click(game.Pause), 28);

            bossBar = UiFactory.Rect("Boss", hud, Top, new Vector2(0f, -78f), new Vector2(460f, 54f));
            bossName = UiFactory.Label(UiFactory.Rect("Name", bossBar, Top, Vector2.zero, new Vector2(300f, 30f)), "", 24, UiFactory.Red);
            bossFill = UiFactory.Bar(bossBar, Bottom, Vector2.zero, new Vector2(460f, 20f), UiFactory.Red);

            cross = UiFactory.Icon(UiFactory.Rect("Crosshair", hud, Mid, Vector2.zero, Vector2.one * 34f), UiFactory.Draw(64, 0f, (x, y) =>
                Mathf.Max(4f - Mathf.Sqrt(x * x + y * y), 2.5f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 24f))), new Color(1f, 1f, 1f, 0.8f));
            var bomb = UiFactory.Rect("Bomb", hud, new Vector2(1f, 0f), new Vector2(-24f, 24f), Vector2.one * 96f);
            bombKey = bomb.gameObject.AddComponent<TouchKey>();
            bombKey.Back = UiFactory.Icon(bomb, UiFactory.Disc, TouchKey.Idle);
            bombKey.Back.raycastTarget = true;
            bomb.gameObject.AddComponent<CanvasGroup>();
            bombKey.Pressed = () => GameInput.PadBombFrame = Time.frameCount;
            UiFactory.Icon(UiFactory.Rect("Icon", bomb, Mid, new Vector2(0f, 6f), Vector2.one * 60f), SkillIcons.Bomb, Color.white);
            bombCount = UiFactory.Label(UiFactory.Rect("Count", bomb, Bottom, new Vector2(0f, 2f), new Vector2(120f, 26f)), "", 24, UiFactory.Gold);
            for (int i = 0; i < arrows.Length; i++)
                arrows[i] = UiFactory.Icon(UiFactory.Rect("Danger", hud, Mid, Vector2.zero, Vector2.one * 44f), UiFactory.Arrow, UiFactory.Red);
        }

        void BuildTitle()
        {
            title = UiFactory.Stretch("Title", root);
            title.gameObject.AddComponent<HomeScreen>().Init(game, Click);
        }

        void BuildName()
        {
            naming = Dialog("Name", 330f, out var card);
            UiFactory.Label(UiFactory.Rect("Head", card, Top, new Vector2(0f, -28f), new Vector2(480f, 56f)), "히어로의 이름은?", 46, UiFactory.Cyan);
            var box = UiFactory.Rect("Box", card, Top, new Vector2(0f, -106f), new Vector2(400f, 76f));
            var back = UiFactory.Panel(box, Color.white, true);
            var text = UiFactory.Label(UiFactory.Stretch("Text", box), "", 40, Decor.Ink);
            DestroyImmediate(text.GetComponent<Shadow>());
            text.supportRichText = false;
            var hint = UiFactory.Label(UiFactory.Stretch("Hint", box), BossTalk.DefaultName, 40, new Color(0f, 0.05f, 0.2f, 0.3f));
            DestroyImmediate(hint.GetComponent<Shadow>());
            nameField = box.gameObject.AddComponent<InputField>();
            nameField.targetGraphic = back;
            nameField.textComponent = text;
            nameField.placeholder = hint;
            nameField.characterLimit = BossTalk.MaxName;
            nameField.navigation = new Navigation { mode = Navigation.Mode.None };
            nameField.onSubmit.AddListener(_ => TakeName());
            UiFactory.Button(card, "좋아요!", Top, new Vector2(0f, -214f), new Vector2(400f, 80f), UiFactory.Blue, Click(TakeName), 40);
            naming.gameObject.SetActive(false);
        }

        void TakeName() { if (!naming.gameObject.activeSelf) return; naming.gameObject.SetActive(false); game.SetName(nameField.text); }

        /// <summary>이름을 묻는다. 웹에서는 한글 입력이 되도록 웹 페이지의 입력 칸을 쓴다.</summary>
        public void AskName(string now)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;
            AskNamePage(now, BossTalk.MaxName);
#else
            nameField.text = now;
            naming.gameObject.SetActive(true);
            naming.SetAsLastSibling();
            nameField.ActivateInputField();
#endif
        }

        /// <summary>웹 페이지가 정한 이름을 넘겨준다.</summary>
        public void SetName(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = true;
#endif
            game.SetName(text);
        }

        void BuildTalk()
        {
            talk = UiFactory.Rect("Talk", root, Top, new Vector2(0f, -140f), new Vector2(720f, 104f));
            UiFactory.Panel(talk, new Color(1f, 0.30f, 0.34f, 0.95f)).pixelsPerUnitMultiplier = 1.2f;
            var inside = UiFactory.Stretch("Inside", talk);
            inside.offsetMin = Vector2.one * 4f;
            inside.offsetMax = Vector2.one * -4f;
            UiFactory.Panel(inside, new Color(0.10f, 0.02f, 0.08f, 0.94f)).pixelsPerUnitMultiplier = 1.2f;
            talkName = Decor.Title(UiFactory.Rect("Who", talk, new Vector2(0f, 1f), new Vector2(30f, 20f), new Vector2(300f, 42f)), "", 34, new Color(1f, 0.90f, 0.45f), new Color(1f, 0.42f, 0.20f), 4f, TextAnchor.MiddleLeft);
            talkText = UiFactory.Label(UiFactory.Stretch("Line", talk), "", 31, Color.white);
            talk.gameObject.SetActive(false);
        }

        /// <summary>대장이 하는 말을 한 글자씩 보여 준다.</summary>
        public void Talk(string who, string line)
        {
            HideTalk();
            talkName.text = who;
            talk.gameObject.SetActive(true);
            talk.SetAsLastSibling();
            talkRoutine = StartCoroutine(TalkRoutine(line));
        }

        void HideTalk()
        {
            if (talkRoutine != null) StopCoroutine(talkRoutine);
            talkRoutine = null;
            talk.gameObject.SetActive(false);
        }

        IEnumerator TalkRoutine(string line)
        {
            talkText.text = "";
            talkText.fontSize = line.Length > 32 ? 27 : 31;
            yield return Ease.Tween(0.22f, k => talk.localScale = new Vector3(k, k, 1f), Ease.OutBack);
            for (int i = 1; i <= line.Length; i++)
            {
                talkText.text = line.Substring(0, i);
                if (i % 3 == 1) sound.Play("click", 0.22f, 0.45f, 0.08f);
                yield return new WaitForSecondsRealtime(0.045f);
            }
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Ease.Tween(0.18f, k => talk.localScale = new Vector3(1f, 1f - k, 1f), Ease.OutCubic);
            HideTalk();
        }

        RectTransform Dialog(string name, float height, out RectTransform card)
        {
            var r = UiFactory.Stretch(name, root);
            UiFactory.Shade(r, new Color(0.01f, 0.02f, 0.06f, 0.6f));
            card = UiFactory.Rect("Card", r, Mid, Vector2.zero, new Vector2(520f, height));
            UiFactory.Panel(card, UiFactory.Navy, true);
            return r;
        }

        void BuildPause()
        {
            pause = Dialog("Pause", 560f, out var card);
            UiFactory.Label(UiFactory.Rect("Head", card, Top, new Vector2(0f, -30f), new Vector2(400f, 60f)), "잠시 멈춤", 50, Color.white);
            Volume(card, "배경음", -110f, sound.MusicVolume, sound.SetMusic);
            Volume(card, "효과음", -164f, sound.SfxVolume, sound.SetSfx);
            Volume(card, "회전 속도", -218f, GameInput.LookSpeed, v => GameInput.LookSpeed = v);
            UiFactory.Button(card, "계속하기", Top, new Vector2(0f, -286f), new Vector2(380f, 68f), UiFactory.Blue, Click(game.Resume));
            UiFactory.Button(card, "처음부터", Top, new Vector2(0f, -366f), new Vector2(380f, 68f), UiFactory.Dim, Click(game.StartGame));
            UiFactory.Button(card, "제목으로", Top, new Vector2(0f, -446f), new Vector2(380f, 68f), UiFactory.Dim, Click(game.ToTitle));
            prompt = UiFactory.Label(UiFactory.Rect("Help", pause, Bottom, new Vector2(0f, 10f), new Vector2(1000f, 30f)), "W A S D 이동   ·   마우스 시점   ·   스페이스바 점프   ·   B 폭탄   ·   V 1인칭/3인칭", 20, Color.white);
        }

        static void Volume(Transform card, string name, float y, float value, System.Action<float> set)
        {
            UiFactory.Label(UiFactory.Rect(name, card, Top, new Vector2(-170f, y), new Vector2(120f, 40f)), name, 28, Color.white);
            UiFactory.Slider(card, Top, new Vector2(70f, y - 10f), new Vector2(280f, 20f), value, set);
        }

        void BuildResult()
        {
            result = Dialog("Result", 520f, out var card);
            resultTitle = UiFactory.Label(UiFactory.Rect("Head", card, Top, new Vector2(0f, -30f), new Vector2(480f, 70f)), "", 58, Color.white);
            resultRecord = UiFactory.Label(UiFactory.Rect("Record", card, Top, new Vector2(0f, -104f), new Vector2(480f, 40f)), "", 30, UiFactory.Gold);
            resultBody = UiFactory.Label(UiFactory.Rect("Body", card, Top, new Vector2(0f, -150f), new Vector2(480f, 150f)), "", 32, Color.white);
            nextButton = UiFactory.Button(card, "다음 단계로", Top, new Vector2(0f, -330f), new Vector2(380f, 74f), UiFactory.Blue, Click(game.NextChapter), 36);
            retryButton = UiFactory.Button(card, "다시 하기", Top, new Vector2(0f, -330f), new Vector2(380f, 74f), UiFactory.Blue, Click(game.StartGame), 36);
            UiFactory.Button(card, "제목으로", Top, new Vector2(0f, -420f), new Vector2(380f, 64f), UiFactory.Dim, Click(game.ToTitle));
        }

        System.Action Click(System.Action act) => () => { sound.Play("click", 0.6f); act(); };

        // ---- 화면 전환 ----
        public bool CardsOpen => picker.Open;
        public void PulseSkill(SkillId id) => skillBar.Pulse(id);

        public void SetRecord(bool isRecord) => record = isRecord;

        public void Show(RunState s)
        {
            ShowPage(s == RunState.Title || s == RunState.Paused ? 1 : 0);
            if (showRoutine != null) StopCoroutine(showRoutine);
            hud.gameObject.SetActive(s == RunState.Playing || s == RunState.Paused || s == RunState.Picking);
            title.gameObject.SetActive(s == RunState.Title);
            pause.gameObject.SetActive(s == RunState.Paused);
            result.gameObject.SetActive(false);
            picker.Close();
            skillBar.gameObject.SetActive(s != RunState.Title && s != RunState.Won);
            if (s != RunState.Won && s != RunState.Playing && s != RunState.Paused && s != RunState.Picking) HideTalk();
            if (s == RunState.Title || s == RunState.Playing && game.Model.Seconds <= 0f) { shownScore = game.Model.Score; ClearFloats(); }

            RectTransform page = s == RunState.Title ? title : s == RunState.Paused ? pause : null;
            if (s == RunState.Picking) showRoutine = StartCoroutine(ShowCards());
            else if (s == RunState.Won || s == RunState.Lost) showRoutine = StartCoroutine(ShowResult(s == RunState.Won));
            else if (page != null) showRoutine = StartCoroutine(FadeIn(page));
        }

        IEnumerator FadeIn(RectTransform page)
        {
            var g = page.GetComponent<CanvasGroup>();
            if (g == null) g = page.gameObject.AddComponent<CanvasGroup>();
            return Ease.Tween(0.25f, t => { g.alpha = t; page.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, t); }, Ease.OutCubic);
        }

        IEnumerator ShowCards()
        {
            yield return new WaitForSecondsRealtime(0.25f);
            yield return picker.Present();
        }

        IEnumerator ShowResult(bool won)
        {
            // 마지막 슬로우 모션을 먼저 보여준다
            yield return new WaitForSecondsRealtime(won ? 3.4f : 1.2f);
            var m = game.Model;
            bool last = m.Chapter == LevelConfig.Chapters;
            resultTitle.text = !won ? "목숨을 모두 잃었어요" : last ? "모든 단계를 깼어요!" : m.Chapter + "단계 완료!";
            resultTitle.fontSize = won ? 54 : 46;
            resultTitle.color = won ? UiFactory.Cyan : UiFactory.Red;
            resultRecord.text = record ? "최고 기록 갱신!" : "최고 점수  " + game.Best.ToString("N0");
            nextButton.gameObject.SetActive(won && !last);
            retryButton.gameObject.SetActive(!won || last);
            resultBody.text = "";
            result.gameObject.SetActive(true);
            yield return FadeIn(result);
            yield return Ease.Tween(0.7f, t => resultBody.text =
                (won ? "" : m.Chapter + "단계  레벨 " + m.Level + " / " + LevelConfig.MaxLevel + "\n") + "총점  " + Mathf.RoundToInt(m.Score * t).ToString("N0") +
                "\n물리친 악당  " + Mathf.RoundToInt(m.Kills * t) +
                "\n버틴 시간  " + Clock(m.Seconds * t), Ease.OutCubic);
        }

        // ---- 순간 연출 ----
        public void Banner(string text, Color c)
        {
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            banner.text = text;
            banner.color = c;
            banner.gameObject.SetActive(true);
            bannerRoutine = StartCoroutine(BannerRoutine());
        }

        IEnumerator BannerRoutine()
        {
            var t = banner.transform;
            yield return Ease.Tween(0.35f, k => t.localScale = Vector3.one * k, Ease.OutBack);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Ease.Tween(0.2f, k => t.localScale = Vector3.one * (1f - k), Ease.OutCubic);
            banner.gameObject.SetActive(false);
        }

        public void Flash(Color c)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Ease.Tween(0.35f, k => flash.color = new Color(c.r, c.g, c.b, c.a * (1f - k)), Ease.OutCubic));
        }

        static string Clock(float s) => (int)s / 60 + ":" + ((int)s % 60).ToString("00");

        public void FloatText(Vector3 world, string text, Color c)
        {
            Vector3 at = cam.WorldToScreenPoint(world);
            if (at.z < 0f) at = new Vector3(Screen.width * 0.5f, Screen.height * 0.6f);     // 등 뒤에서 생긴 일
            RectTransformUtility.ScreenPointToLocalPointInRectangle(floats, at, null, out var p);
            var r = UiFactory.Rect("Float", floats, Mid, p, new Vector2(300f, 50f));
            var label = UiFactory.Label(r, text, 40, c);
            StartCoroutine(FloatRoutine(r, label, p, c));
        }

        static IEnumerator FloatRoutine(RectTransform r, Text label, Vector2 from, Color c)
        {
            yield return Ease.Tween(0.75f, k =>
            {
                if (r == null) return;
                r.anchoredPosition = from + Vector2.up * 80f * k;
                label.color = new Color(c.r, c.g, c.b, 1f - k * k * k);
            }, Ease.OutCubic);
            if (r != null) Destroy(r.gameObject);
        }

        void ClearFloats() { foreach (Transform t in floats) Destroy(t.gameObject); }

        void Update()
        {
            ApplySafeArea();
            ApplyTouchMode();
            var m = game.Model;
            float dt = Time.unscaledDeltaTime;
            if (!hud.gameObject.activeSelf) return;

            shownScore = Mathf.MoveTowards(shownScore, m.Score, Mathf.Max(200f, Mathf.Abs(m.Score - shownScore) * 8f) * dt);
            score.text = game.HeroName + "   " + Mathf.RoundToInt(shownScore).ToString("N0");
            level.text = "Lv " + m.Level + (m.IsMaxLevel ? "  MAX" : "");
            clock.text = Clock(m.Seconds) + "   처치 " + m.Kills;
            float xp = m.IsMaxLevel ? 1f : (float)m.Xp / m.Config.XpNeed;
            shownXp = xp < shownXp ? xp : Mathf.Lerp(shownXp, xp, 1f - Mathf.Exp(-12f * dt));
            xpFill.color = m.IsMaxLevel ? UiFactory.Gold : UiFactory.Cyan;
            UiFactory.SetBar(xpFill, shownXp);
            for (int i = 0; i < hearts.Length; i++)
            {
                bool on = i < m.Lives;
                hearts[i].color = on ? UiFactory.Red : UiFactory.Dim;
                hearts[i].transform.localScale = Vector3.MoveTowards(hearts[i].transform.localScale, Vector3.one * (on ? 1f : 0.7f), dt * 2f);
            }

            var boss = game.Arena.Boss;
            if (bossBar.gameObject.activeSelf != (boss != null)) bossBar.gameObject.SetActive(boss != null);
            if (boss != null)
            {
                bossName.text = VillainShape.NameOf(m.Chapter, VillainKind.Boss) + (boss.Final ? "  (마지막 대장)" : "");
                UiFactory.SetBar(bossFill, (float)boss.Hp / boss.MaxHp);
            }
            bombCount.text = (GameInput.TouchMode ? "x" : "B  x") + m.Bombs;
            bombKey.GetComponent<CanvasGroup>().alpha = m.Bombs > 0 ? 1f : 0.35f;
            ((RectTransform)bombKey.transform).anchoredPosition = GameInput.TouchMode ? new Vector2(-40f, 162f) : new Vector2(-24f, 24f);
            ShowDangers();
        }

        /// <summary>1인칭에서는 옆과 뒤가 안 보이므로 가까이 온 악당 쪽을 화살표로 알려준다.</summary>
        void ShowDangers()
        {
            bool first = game.Rig.FirstPerson && game.Model.State == RunState.Playing;
            cross.enabled = first;
            int n = 0;
            if (first)
                foreach (var v in game.Arena.Villains)
                {
                    Vector3 d = v.Position - game.Hero.Position;
                    d.y = 0f;
                    float angle = Vector3.SignedAngle(Quaternion.Euler(0f, game.Rig.Yaw, 0f) * Vector3.forward, d, Vector3.up);
                    if (d.magnitude > 6f || Mathf.Abs(angle) < 50f || n >= arrows.Length) continue;
                    var a = arrows[n++];
                    a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
                    a.rectTransform.anchoredPosition = Quaternion.Euler(0f, 0f, -angle) * Vector3.up * 190f;
                    a.color = new Color(1f, 0.3f, 0.3f, Mathf.Clamp01(1.3f - d.magnitude / 6f));
                }
            for (int i = 0; i < arrows.Length; i++) arrows[i].enabled = i < n;
        }

        /// <summary>휴대폰에서는 글자와 버튼을 키우고 화면 버튼을 보여준다.</summary>
        void ApplyTouchMode()
        {
            if (!GameInput.TouchMode || pad.gameObject.activeSelf) return;
            pad.gameObject.SetActive(true);
            FitHeight();
            skillBar.PlaceBetweenPads();
            prompt.text = "";
            picker.SetHint("스킬을 하나 골라 누르세요");
        }

        /// <summary>노치가 있는 휴대폰에서 HUD가 가려지지 않게 한다.</summary>
        void ApplySafeArea()
        {
            var now = new Vector2Int(Screen.width, Screen.height);
            if (Screen.safeArea == safe && now == size || now.x <= 0 || now.y <= 0) return;
            safe = Screen.safeArea;
            size = now;
            root.anchorMin = new Vector2(safe.xMin / now.x + insets.x, safe.yMin / now.y + insets.y);
            root.anchorMax = new Vector2(safe.xMax / now.x - insets.z, safe.yMax / now.y - insets.w);
            FitHeight();
        }

        /// <summary>주소창 때문에 화면이 납작해도 멈춤 창과 카드가 잘리지 않게 줄인다.</summary>
        void FitHeight()
        {
            const float Need = 590f;
            var r = GameInput.TouchMode ? new Vector2(1120f, 630f) : new Vector2(1280f, 720f);
            float inside = root.anchorMax.y - root.anchorMin.y;
            float height = Screen.height / Mathf.Sqrt(Screen.width / r.x * Screen.height / r.y) * inside;
            bool flat = height < Need;
            scaler.matchWidthOrHeight = flat ? 1f : 0.5f;
            scaler.referenceResolution = flat ? new Vector2(r.x, Need / inside) : r;
        }

        /// <summary>웹 페이지가 부른다. 화면은 끝까지 채우고 글자와 버튼만 노치 안쪽으로 넣는다.</summary>
        public void SetInsets(string text)
        {
            var p = text.Split(' ');
            var v = new Vector4();
            for (int i = 0; i < 4 && i < p.Length; i++)
                if (float.TryParse(p[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) v[i] = Mathf.Clamp(f, 0f, 0.2f);
            insets = v;
            size = default;     // 다음 프레임에 다시 맞춘다
        }
    }
}
