using System;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>스킬 아이콘을 그림 파일 없이 도형 공식으로 그린다. 좌표는 가운데가 (0,0), 끝이 ±32.</summary>
    public static class SkillIcons
    {
        static readonly Sprite[] Cache = new Sprite[Skills.All.Length];

        public static Sprite Of(SkillId id)
        {
            if (id == SkillId.Heal) return UiFactory.Heart;
            int i = (int)id;
            return Cache[i] != null ? Cache[i] : Cache[i] = UiFactory.Draw(64, 0f, Shape(id));
        }

        public static Color ColorOf(SkillId id)
        {
            switch (id)
            {
                case SkillId.Homing: return new Color(0.95f, 0.36f, 0.55f);
                case SkillId.Orbit: return new Color(0.13f, 0.62f, 0.95f);
                case SkillId.Meteor: return new Color(0.42f, 0.38f, 0.95f);
                case SkillId.Wave: return new Color(0.05f, 0.60f, 0.72f);
                case SkillId.Freeze: return new Color(0.36f, 0.66f, 0.90f);
                case SkillId.Shield: return new Color(0.16f, 0.64f, 0.42f);
                case SkillId.Multi: return new Color(0.92f, 0.52f, 0.12f);
                case SkillId.Big: return new Color(0.68f, 0.34f, 0.86f);
                case SkillId.Rapid: return new Color(0.84f, 0.64f, 0.08f);
                case SkillId.Power: return new Color(0.86f, 0.24f, 0.22f);
                case SkillId.Magnet: return new Color(0.88f, 0.30f, 0.62f);
                case SkillId.Boots: return new Color(0.46f, 0.62f, 0.16f);
                default: return new Color(0.78f, 0.20f, 0.36f);
            }
        }

        static float Circle(float x, float y, float cx, float cy, float r) => r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
        static float Ring(float x, float y, float r, float w) => w - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - r);

        static float Line(float x, float y, float ax, float ay, float bx, float by, float w)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            return Circle(x, y, ax + dx * t, ay + dy * t, w);
        }

        static Func<float, float, float> Shape(SkillId id)
        {
            switch (id)
            {
                case SkillId.Homing:    // 조준경
                    return (x, y) =>
                    {
                        float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                        return Mathf.Max(Mathf.Max(Ring(x, y, 17f, 2.6f), Circle(x, y, 0f, 0f, 6f)), Mathf.Max(Line(ax, y, 14f, 0f, 26f, 0f, 2.6f), Line(x, ay, 0f, 14f, 0f, 26f, 2.6f)));
                    };
                case SkillId.Orbit:     // 가운데를 도는 물방울 셋
                    return (x, y) =>
                    {
                        float d = Mathf.Max(Circle(x, y, 0f, 0f, 8f), Ring(x, y, 20f, 1.2f));
                        for (int i = 0; i < 3; i++) d = Mathf.Max(d, Circle(x, y, Mathf.Sin(i * 2.094f) * 20f, Mathf.Cos(i * 2.094f) * 20f, 7f));
                        return d;
                    };
                case SkillId.Meteor:    // 꼬리를 끌며 떨어지는 공
                    return (x, y) => Mathf.Max(Circle(x, y, -8f, -10f, 13f), Mathf.Max(Line(x, y, 2f, 6f, 20f, 26f, 2.6f), Mathf.Max(Line(x, y, -9f, 9f, 4f, 25f, 2.6f), Line(x, y, 10f, -5f, 25f, 11f, 2.6f))));
                case SkillId.Wave:
                    return (x, y) =>
                    {
                        float d = -9f, s = Mathf.Sin(x / 5.2f) * 4.5f;
                        for (int i = -1; i <= 1; i++) d = Mathf.Max(d, 3.2f - Mathf.Abs(y - i * 14f - s) * 0.8f);
                        return Mathf.Min(d, 26f - Mathf.Abs(x));
                    };
                case SkillId.Freeze:    // 눈꽃
                    return (x, y) =>
                    {
                        float d = -9f;
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * Mathf.PI / 3f, c = Mathf.Cos(a), s = Mathf.Sin(a), u = x * c + y * s, v = Mathf.Abs(y * c - x * s);
                            d = Mathf.Max(d, Mathf.Max(Line(u, v, 0f, 0f, 25f, 0f, 2.3f), Line(u, v, 14f, 0f, 21f, 7f, 2f)));
                        }
                        return d;
                    };
                case SkillId.Shield:
                    return (x, y) =>
                    {
                        float body = y > 0f ? Mathf.Min(21f - Mathf.Abs(x), 22f - y) : 21f * (1f - Mathf.Sqrt(x * x / 441f + y * y / 676f));
                        return Mathf.Max(Mathf.Min(body, 3.6f - body), Circle(x, y, 0f, 1f, 7.5f));
                    };
                case SkillId.Multi:
                    return (x, y) => Mathf.Max(Circle(x, y, 0f, 13f, 10f), Mathf.Max(Circle(x, y, -14f, -10f, 10f), Circle(x, y, 14f, -10f, 10f)));
                case SkillId.Big:
                    return (x, y) => Mathf.Max(Circle(x, y, 0f, 0f, 15f), Mathf.Min(Ring(x, y, 24f, 2.6f), Mathf.Sin(Mathf.Atan2(y, x) * 8f) * 9f + 4f));
                case SkillId.Rapid:     // 빨리 감기 표시
                    return (x, y) =>
                    {
                        float ay = Mathf.Abs(y);
                        return Mathf.Max(Line(x, ay, 0f, 0f, -16f, 17f, 4f), Line(x, ay, 20f, 0f, 4f, 17f, 4f));
                    };
                case SkillId.Magnet:    // 말굽자석
                    return (x, y) =>
                    {
                        float ax = Mathf.Abs(x), u = y > 0f ? 6f - Mathf.Abs(ax - 15f) : 6f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 15f);
                        u = Mathf.Min(u, 24f - y);
                        return y > 12f && y < 15f ? -1f : u;
                    };
                case SkillId.Boots:     // 바람을 가르는 신발
                    return (x, y) =>
                    {
                        float boot = Mathf.Max(Mathf.Min(7f - Mathf.Abs(x - 1f), 13f - Mathf.Abs(y - 7f)), Mathf.Min(13f - Mathf.Abs(x - 8f), 7f - Mathf.Abs(y + 9f)));
                        return Mathf.Max(boot, Mathf.Max(Line(x, y, -24f, 12f, -13f, 12f, 2.2f), Mathf.Max(Line(x, y, -28f, 1f, -13f, 1f, 2.2f), Line(x, y, -22f, -10f, -13f, -10f, 2.2f))));
                    };
                default:                // 강한 물살: 별
                    return (x, y) =>
                    {
                        float a = Mathf.Repeat(Mathf.Atan2(x, y) / (Mathf.PI * 0.4f) + 0.5f, 1f) - 0.5f;
                        return Mathf.Lerp(27f, 11f, Mathf.Abs(a) * 2f) - Mathf.Sqrt(x * x + y * y);
                    };
            }
        }
    }
}
