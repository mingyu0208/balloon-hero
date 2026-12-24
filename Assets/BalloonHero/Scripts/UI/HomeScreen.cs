using UnityEngine;
using UnityEngine.UI;

namespace BalloonHero
{
    /// <summary>첫 화면: 로고, 이름표, 단계 카드, 시작 버튼.</summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        const string Logo = "물풍선 히어로", Maker = "제작: 김민규";
        static readonly Vector2 Mid = Vector2.one * 0.5f;
        static readonly Color SkyTop = new Color(0.72f, 0.97f, 1f), SkyLow = new Color(0.10f, 0.56f, 1f), SunTop = new Color(1f, 0.96f, 0.50f), SunLow = new Color(1f, 0.50f, 0.10f);

        GameManager game;
        readonly RectTransform[] letters = new RectTransform[Logo.Length];
        readonly Image[] dots = new Image[LevelConfig.Chapters];
        RectTransform start, card, skill;
        Text heroName, best, number, place, done, skillName, skillHead;
        Image skillBack, skillIcon;
        Tint cardTint;
        int shown;
        float bump;

        public void Init(GameManager manager, System.Func<System.Action, System.Action> click)
        {
            game = manager;
            Shades();

            // 로고: 글자마다 조금씩 기울고 통통 튄다
            for (int i = 0; i < Logo.Length; i++)
            {
                if (Logo[i] == ' ') continue;
                float x = 78f + i * 101f - (i > 3 ? 64f : 0f);
                bool blue = i < 3;
                var r = letters[i] = UiFactory.Rect("Logo " + i, transform, new Vector2(0f, 1f), new Vector2(x, -84f), new Vector2(130f, 130f), Mid);
                r.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 5f : -4f);
                var back = UiFactory.Rect("Back", r, Mid, new Vector2(0f, -6f), r.sizeDelta);
                Decor.Title(back, Logo[i].ToString(), 122, Decor.Ink, Decor.Ink, 5f);
                var fill = Decor.Title(UiFactory.Stretch("Fill", r), Logo[i].ToString(), 122, blue ? SkyTop : SunTop, blue ? SkyLow : SunLow, 4f);
                fill.GetComponent<Rim>().effectColor = blue ? new Color(0.04f, 0.32f, 0.80f) : new Color(0.82f, 0.28f, 0.04f);
            }

            NameTag(click);
            Card(click);
            start = (RectTransform)Decor.Chunky(transform, "시작하기", new Vector2(1f, 0f), new Vector2(-218f, 90f), new Vector2(330f, 104f), new Color(1f, 0.86f, 0.26f), new Color(1f, 0.55f, 0.08f), new Color(0.62f, 0.25f, 0.03f), click(game.Play), 52).transform;
            start.pivot = Mid;

            var maker = UiFactory.Label(UiFactory.Rect("Maker", transform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(300f, 24f)), Maker, 18, new Color(1f, 1f, 1f, 0.85f));
            maker.fontStyle = FontStyle.Normal;
        }

        /// <summary>글자가 잘 보이도록 화면 위아래를 살짝 어둡게 한다.</summary>
        void Shades()
        {
            for (int i = 0; i < 2; i++)
            {
                var r = UiFactory.Stretch("Shade", transform);
                r.anchorMin = new Vector2(0f, i == 0 ? 0f : 0.66f);
                r.anchorMax = new Vector2(1f, i == 0 ? 0.34f : 1f);
                r.offsetMin = new Vector2(-600f, i == 0 ? -100f : 0f);
                r.offsetMax = new Vector2(600f, i == 0 ? 0f : 100f);
                var g = r.gameObject.AddComponent<Image>();
                g.raycastTarget = false;
                var dark = new Color(0.01f, 0.04f, 0.16f, i == 0 ? 0.62f : 0.42f);
                var clear = new Color(dark.r, dark.g, dark.b, 0f);
                g.gameObject.AddComponent<Tint>().Set(i == 0 ? clear : dark, i == 0 ? dark : clear);
            }
        }

        void NameTag(System.Func<System.Action, System.Action> click)
        {
            var tag = UiFactory.Rect("Name Tag", transform, Vector2.zero, new Vector2(26f, 36f), new Vector2(330f, 86f));
            UiFactory.Panel(tag, Color.white, true).gameObject.AddComponent<Tint>().Set(new Color(0.12f, 0.36f, 0.80f), new Color(0.05f, 0.15f, 0.44f));
            var face = UiFactory.Rect("Face", tag, new Vector2(0f, 0.5f), new Vector2(14f, 0f), Vector2.one * 58f);
            UiFactory.Icon(face, UiFactory.Disc, new Color(1f, 1f, 1f, 0.22f));
            UiFactory.Icon(UiFactory.Rect("Drop", face, Mid, new Vector2(0f, 1f), Vector2.one * 48f), Drop, UiFactory.Cyan);
            heroName = UiFactory.Label(UiFactory.Rect("Name", tag, new Vector2(0f, 1f), new Vector2(86f, -10f), new Vector2(180f, 38f)), "", 32, Color.white, TextAnchor.MiddleLeft);
            best = UiFactory.Label(UiFactory.Rect("Best", tag, new Vector2(0f, 0f), new Vector2(86f, 9f), new Vector2(180f, 26f)), "", 21, UiFactory.Gold, TextAnchor.MiddleLeft);
            var pen = UiFactory.Rect("Pen", tag, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), Vector2.one * 50f);
            UiFactory.Icon(pen, UiFactory.Disc, UiFactory.Blue);
            UiFactory.Icon(UiFactory.Rect("Icon", pen, Mid, Vector2.zero, Vector2.one * 34f), Pencil, Color.white);
            // 이름표 어디를 눌러도 이름을 바꿀 수 있다
            var b = tag.gameObject.AddComponent<Button>();
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var act = click(() => game.AskName(false));
            b.onClick.AddListener(() => act());
        }

        void Card(System.Func<System.Action, System.Action> click)
        {
            card = UiFactory.Rect("Chapter", transform, new Vector2(1f, 0.5f), new Vector2(-218f, 34f), new Vector2(300f, 290f), Mid);
            cardTint = UiFactory.Panel(card, Color.white).gameObject.AddComponent<Tint>();
            number = Decor.Title(UiFactory.Rect("Number", card, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(200f, 110f)), "1", 104, Color.white, new Color(0.80f, 0.92f, 1f), 6f);
            place = Decor.Title(UiFactory.Rect("Place", card, new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(280f, 44f)), "", 36, Color.white, Color.white, 3f);
            done = Decor.Title(UiFactory.Rect("Done", card, new Vector2(0f, 1f), new Vector2(-16f, 14f), new Vector2(120f, 44f)), "★ 완료", 32, SunTop, SunLow, 4f);
            done.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 9f);

            skill = UiFactory.Rect("Skill", card, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(236f, 58f));
            UiFactory.Panel(skill, new Color(0f, 0.03f, 0.12f, 0.42f)).pixelsPerUnitMultiplier = 1.4f;
            var box = UiFactory.Rect("Box", skill, new Vector2(0f, 0.5f), new Vector2(8f, 0f), Vector2.one * 44f);
            skillBack = UiFactory.Panel(box, Color.white);
            skillBack.pixelsPerUnitMultiplier = 2.4f;
            skillIcon = UiFactory.Icon(UiFactory.Rect("Icon", box, Mid, Vector2.zero, Vector2.one * 32f), UiFactory.Heart, Color.white);
            skillHead = UiFactory.Label(UiFactory.Rect("New", skill, new Vector2(0f, 1f), new Vector2(60f, -5f), new Vector2(170f, 20f)), "새 스킬", 16, UiFactory.Gold, TextAnchor.MiddleLeft);
            skillName = UiFactory.Label(UiFactory.Rect("Name", skill, new Vector2(0f, 0f), new Vector2(60f, 5f), new Vector2(170f, 30f)), "", 25, Color.white, TextAnchor.MiddleLeft);

            for (int i = 0; i < dots.Length; i++)
                dots[i] = UiFactory.Icon(UiFactory.Rect("Dot", card, new Vector2(0.5f, 0f), new Vector2((i - (dots.Length - 1) * 0.5f) * 23f, 26f), Vector2.one * 14f, Mid), UiFactory.Disc, Color.white);
            Arrow("<", -1, click);
            Arrow(">", 1, click);
        }

        void Arrow(string name, int side, System.Func<System.Action, System.Action> click)
        {
            var b = Decor.Chunky(card, name, new Vector2(side < 0 ? 0f : 1f, 0.5f), new Vector2(side * 14f, 34f), new Vector2(78f, 82f), new Color(0.46f, 0.84f, 1f), new Color(0.10f, 0.48f, 0.98f), new Color(0.03f, 0.20f, 0.56f),
                click(() => game.SelectChapter((game.Selected - 1 + side + LevelConfig.Chapters) % LevelConfig.Chapters + 1)), 10);
            ((RectTransform)b.transform).pivot = Mid;
            var label = b.GetComponentInChildren<Text>();
            label.color = Color.clear;
            var icon = UiFactory.Rect("Icon", label.transform.parent, Mid, Vector2.zero, Vector2.one * 56f);
            icon.localRotation = Quaternion.Euler(0f, 0f, side < 0 ? 90f : -90f);
            UiFactory.Icon(icon, UiFactory.Arrow, Color.white);
        }

        static Sprite drop, pencil;
        static Sprite Drop => drop != null ? drop : drop = UiFactory.Draw(64, 0f, (x, y) =>
        {
            float body = y > 4f ? (28f - y) * 0.52f - Mathf.Abs(x) : 19f - Mathf.Sqrt(x * x + (y + 8f) * (y + 8f));
            body = Mathf.Max(body, 19f - Mathf.Sqrt(x * x + (y + 8f) * (y + 8f)));
            // 눈 두 개는 뚫어 둔다
            float ax = Mathf.Abs(x) - 7f, eye = 1f - Mathf.Sqrt(ax * ax / 12f + (y + 7f) * (y + 7f) / 34f);
            return Mathf.Min(body, -eye * 5f);
        });
        static Sprite Pencil => pencil != null ? pencil : pencil = UiFactory.Draw(64, 0f, (x, y) =>
        {
            float u = (x + y) * 0.7071f, v = Mathf.Abs(x - y) * 0.7071f;
            float d = Mathf.Min(7f - v, Mathf.Min(26f - u, (u + 28f) * 0.6f - v));
            return Mathf.Abs(u - 15f) < 1.6f ? -1f : d;
        });

        void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < letters.Length; i++)
                if (letters[i] != null)
                {
                    float hop = Mathf.Max(0f, Mathf.Sin(t * 2.2f - i * 0.45f));
                    letters[i].anchoredPosition = new Vector2(letters[i].anchoredPosition.x, -84f + (i % 2 == 0 ? 5f : -3f) + hop * hop * 9f);
                }
            start.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(t * 4.2f));
            bump = Mathf.MoveTowards(bump, 0f, Time.unscaledDeltaTime * 5f);
            card.localScale = Vector3.one * (1f + 0.06f * bump);
            heroName.text = game.HeroName.Length > 0 ? game.HeroName : "이름 정하기";
            best.text = game.Best > 0 ? "최고 " + game.Best.ToString("N0") : "";
            heroName.rectTransform.anchoredPosition = new Vector2(86f, game.Best > 0 ? -10f : -24f);

            int c = game.Selected;
            done.enabled = game.IsCleared(c);
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].color = i + 1 == c ? Color.white : game.IsCleared(i + 1) ? UiFactory.Gold : new Color(0f, 0.02f, 0.10f, 0.45f);
                dots[i].transform.localScale = Vector3.one * (i + 1 == c ? 1.35f : 1f);
            }
            if (shown == c) return;
            if (shown > 0) bump = 1f;
            shown = c;
            var look = Theme.Of(c);
            number.text = c.ToString();
            place.text = look.Name;
            Color.RGBToHSV(look.Hill, out float h, out float s, out _);
            cardTint.Set(Color.HSVToRGB(h, Mathf.Clamp(s, 0.35f, 0.75f), 0.82f), Color.HSVToRGB(h, Mathf.Clamp(s + 0.15f, 0.5f, 0.85f), 0.36f));
            SkillId fresh = SkillId.Homing;
            foreach (var id in Skills.All)
                if (c > 1 && Skills.UnlockedAt(id) == c) fresh = id;
            skillBack.color = SkillIcons.ColorOf(fresh);
            skillIcon.sprite = SkillIcons.Of(fresh);
            skillHead.text = c > 1 ? "새 스킬" : "기본 스킬";
            skillName.text = c > 1 ? Skills.Name(fresh) : "12가지";
        }
    }
}
