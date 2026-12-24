using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BalloonHero
{
    /// <summary>내가 고른 스킬을 화면 왼쪽 아래에 작은 아이콘과 레벨로 보여준다.</summary>
    public sealed class SkillBar : MonoBehaviour
    {
        const float Size = 46f, Gap = 6f;
        int perRow = 6;

        sealed class Tile { public SkillId Id; public RectTransform Root; public Text Level; public Image Back; public float Pulse; }

        readonly List<Tile> tiles = new List<Tile>();
        RunModel model;

        /// <summary>휴대폰에서는 조이스틱과 화면 버튼 사이에 한 줄로 놓는다.</summary>
        public void PlaceBetweenPads()
        {
            perRow = Skills.All.Length;
            ((RectTransform)transform).offsetMin = new Vector2(TouchPad.LeftWidth, 0f);
            Rebuild();
        }

        void Rebuild()
        {
            foreach (var t in tiles) Destroy(t.Root.gameObject);
            tiles.Clear();
        }

        public void Init(RunModel m) => model = m;

        public void Pulse(SkillId id) { foreach (var t in tiles) if (t.Id == id) t.Pulse = 1f; }

        void Update()
        {
            // 새 단계를 시작하면 스킬이 줄어든다
            if (tiles.Count > model.Owned.Count) Rebuild();
            while (tiles.Count < model.Owned.Count) tiles.Add(Make(model.Owned[tiles.Count], tiles.Count));
            foreach (var t in tiles)
            {
                int lv = model.LevelOf(t.Id);
                bool awake = Skills.Awake(lv);
                t.Level.text = awake ? "각성" : "Lv" + lv;
                t.Level.color = awake ? UiFactory.Gold : Color.white;
                t.Pulse = Mathf.MoveTowards(t.Pulse, 0f, Time.unscaledDeltaTime * 4f);
                t.Root.localScale = Vector3.one * (1f + 0.22f * t.Pulse);
                // 방패는 쓰고 나서 다시 찰 때까지 흐리게 보인다
                float a = t.Id == SkillId.Shield && !model.ShieldUp ? 0.35f : 0.95f;
                Color c = SkillIcons.ColorOf(t.Id);
                if (awake) c = Color.Lerp(c, UiFactory.Gold, 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f));
                t.Back.color = new Color(c.r, c.g, c.b, a);
            }
        }

        Tile Make(SkillId id, int index)
        {
            var pos = new Vector2(24f + Size * 0.5f + index % perRow * (Size + Gap), 24f + Size * 0.5f + index / perRow * (Size + Gap + 8f));
            var r = UiFactory.Rect("Skill " + id, transform, Vector2.zero, pos, Vector2.one * Size, Vector2.one * 0.5f);
            var back = UiFactory.Panel(r, SkillIcons.ColorOf(id));
            back.pixelsPerUnitMultiplier = 2.4f;
            UiFactory.Icon(UiFactory.Rect("Icon", r, Vector2.one * 0.5f, new Vector2(0f, 4f), Vector2.one * 32f), SkillIcons.Of(id), Color.white);
            var level = UiFactory.Label(UiFactory.Rect("Level", r, new Vector2(0.5f, 0f), new Vector2(0f, -7f), new Vector2(Size, 18f)), "", 17, Color.white);
            return new Tile { Id = id, Root = r, Level = level, Back = back };
        }
    }
}
