using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonHero
{
    /// <summary>레벨이 오를 때 스킬 카드 3장 중 하나를 고르는 화면.</summary>
    public sealed class CardPicker : MonoBehaviour
    {
        sealed class Card { public RectTransform Root; public Image Tile, Icon; public Text Tag, Name, Level, Body; public Image[] Pips; }

        static readonly Vector2 Top = new Vector2(0.5f, 1f), Mid = Vector2.one * 0.5f;
        readonly Card[] cards = new Card[RunModel.ChoiceCount];
        RectTransform content;
        CanvasGroup group;
        Text head, sub;
        RunModel model;

        /// <summary>카드가 다 나와서 고를 수 있는 상태.</summary>
        public bool Open { get; private set; }

        public void Init(RunModel m, Action<int> choose)
        {
            model = m;
            UiFactory.Shade(transform, new Color(0.01f, 0.02f, 0.06f, 0.62f));
            group = gameObject.AddComponent<CanvasGroup>();
            content = UiFactory.Rect("Content", transform, Mid, new Vector2(0f, 20f), new Vector2(860f, 520f));
            head = UiFactory.Label(UiFactory.Rect("Head", content, Top, Vector2.zero, new Vector2(800f, 60f)), "", 50, UiFactory.Cyan);
            sub = UiFactory.Label(UiFactory.Rect("Sub", content, Top, new Vector2(0f, -62f), new Vector2(800f, 40f)), "스킬을 하나 고르세요  (클릭 또는 숫자 1 · 2 · 3)", 26, Color.white);
            for (int i = 0; i < cards.Length; i++) cards[i] = Make(i, choose);
        }

        Card Make(int i, Action<int> choose)
        {
            var c = new Card();
            var b = UiFactory.Button(content, "", Top, new Vector2((i - 1) * 280f, -120f), new Vector2(262f, 390f), new Color(0.05f, 0.10f, 0.22f, 0.97f), () => choose(i));
            c.Root = (RectTransform)b.transform;
            c.Root.pivot = Mid;
            c.Root.anchoredPosition = new Vector2((i - 1) * 280f, -120f - 195f);
            c.Tag = UiFactory.Label(UiFactory.Rect("Tag", c.Root, Top, new Vector2(0f, -14f), new Vector2(240f, 28f)), "", 22, UiFactory.Gold);
            var tile = UiFactory.Rect("Tile", c.Root, Top, new Vector2(0f, -50f), new Vector2(104f, 104f));
            c.Tile = UiFactory.Panel(tile, Color.white);
            c.Icon = UiFactory.Icon(UiFactory.Rect("Icon", tile, Mid, Vector2.zero, new Vector2(78f, 78f)), null, Color.white);
            c.Name = UiFactory.Label(UiFactory.Rect("Name", c.Root, Top, new Vector2(0f, -166f), new Vector2(240f, 40f)), "", 32, Color.white);
            c.Level = UiFactory.Label(UiFactory.Rect("Level", c.Root, Top, new Vector2(0f, -206f), new Vector2(240f, 28f)), "", 22, UiFactory.Cyan);
            c.Pips = new Image[Skills.MaxLevel];
            for (int p = 0; p < c.Pips.Length; p++)
            {
                c.Pips[p] = UiFactory.Panel(UiFactory.Rect("Pip", c.Root, Top, new Vector2((p - 2) * 34f, -242f), new Vector2(28f, 10f)), Color.white);
                c.Pips[p].pixelsPerUnitMultiplier = 6f;
            }
            c.Body = UiFactory.Label(UiFactory.Rect("Body", c.Root, Top, new Vector2(0f, -264f), new Vector2(240f, 110f)), "", 24, new Color(1f, 1f, 1f, 0.92f));
            return c;
        }

        public IEnumerator Present()
        {
            Open = false;
            head.text = model.IsMaxLevel ? "최대 레벨 " + model.Level + "!" : "레벨 " + model.Level + " 달성!";
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                bool on = i < model.Choices.Count;
                c.Root.gameObject.SetActive(on);
                if (!on) continue;
                var pick = model.Choices[i];
                bool heal = pick.Id == SkillId.Heal;
                bool awake = !heal && Skills.Awake(pick.Level);
                c.Tile.color = SkillIcons.ColorOf(pick.Id);
                c.Icon.sprite = SkillIcons.Of(pick.Id);
                c.Tag.text = heal ? "회복" : awake ? "★ 각성 ★" : pick.Level > 1 ? "업그레이드!" : model.Chapter > 1 && Skills.UnlockedAt(pick.Id) == model.Chapter ? "이 단계의 새 스킬!" : Skills.IsBody(pick.Id) ? "새 스킬 · 몸 강화" : Skills.IsAuto(pick.Id) ? "새 스킬 · 자동" : "새 스킬 · 던지기 강화";
                c.Tag.color = pick.Level > 1 && !heal ? UiFactory.Gold : UiFactory.Cyan;
                c.Name.text = awake ? Skills.AwakeName(pick.Id) : Skills.Name(pick.Id);
                c.Name.color = awake ? UiFactory.Gold : Color.white;
                ((Image)c.Root.GetComponent<Button>().targetGraphic).color = awake ? new Color(0.34f, 0.17f, 0.05f, 0.98f) : new Color(0.05f, 0.10f, 0.22f, 0.97f);
                c.Level.text = heal ? "목숨 " + model.Lives + " > " + (model.Lives + 1) : pick.Level > 1 ? "Lv" + (pick.Level - 1) + "  >  Lv" + pick.Level : "Lv1";
                c.Body.text = Skills.Describe(pick.Id, pick.Level);
                for (int p = 0; p < c.Pips.Length; p++)
                {
                    c.Pips[p].gameObject.SetActive(!heal);
                    c.Pips[p].color = p < pick.Level - 1 ? UiFactory.Cyan : p == pick.Level - 1 ? UiFactory.Gold : UiFactory.Dim;
                }
                c.Root.localScale = Vector3.zero;
            }
            group.alpha = 0f;
            gameObject.SetActive(true);
            // 좁은 창에서도 카드 3장이 다 보이게 줄인다
            content.localScale = Vector3.one * Mathf.Min(1f, ((RectTransform)transform).rect.width / 880f);
            yield return Ease.Tween(0.15f, t => group.alpha = t, Ease.OutCubic);
            for (int i = 0; i < model.Choices.Count; i++)
            {
                var r = cards[i].Root;
                yield return Ease.Tween(0.16f, t => r.localScale = Vector3.one * t, Ease.OutBack);
            }
            Open = true;
        }

        public void SetHint(string text) => sub.text = text;

        public void Close() { Open = false; gameObject.SetActive(false); }

        void Update()
        {
            if (!Open) return;
            // 마우스가 올라간 카드를 살짝 키운다
            foreach (var c in cards)
            {
                bool over = RectTransformUtility.RectangleContainsScreenPoint(c.Root, GameInput.Pointer);
                c.Root.localScale = Vector3.Lerp(c.Root.localScale, Vector3.one * (over ? 1.06f : 1f), 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            }
        }
    }
}
