using System;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>단계마다 다른 하늘, 햇빛, 땅, 그리고 땅 위의 물건.</summary>
    public sealed class Theme
    {
        public string Name;
        public Color Top, Fog, Hill, Sun, Sky, Shade;           // 하늘 위쪽, 지평선(안개), 먼 산, 햇빛, 위에서 오는 빛, 아래에서 오는 빛
        public Vector2 SunAt = new Vector2(48f, 35f);           // 해의 높이와 방향(도)
        public float SunSize = 0.05f, Stars, Clouds = 0.6f, Planets, FogEnd = 46f;
        public Color GroundA, GroundB, Line = Color.white;
        public float Tile, Crack, Ripple, Sparkle;
        public Color DustA = Color.white, DustB = Color.white;  // 공중에 떠다니는 것
        public Vector3 DustWind = new Vector3(0.6f, 0f, 0.3f);
        public float DustSize = 0.08f, DustRate = 14f;
        public Action<Scenery> Build;

        static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        static readonly Theme[] All =
        {
            new Theme { Name = "초록 들판", DustA = C(0xFFC0D8), DustB = C(0xFFFFFF), DustWind = new Vector3(0.9f, -0.5f, 0.4f), DustSize = 0.10f, Top = C(0x2F86E0), Fog = C(0xBFE4F5), Hill = C(0x5FA77A), Sun = C(0xFFF0C8) * 0.78f, Sky = C(0x8FB4DC) * 0.72f, Shade = C(0x5E7A4A) * 0.7f,
                GroundA = C(0x4A9440), GroundB = C(0x6FAE48), Build = s => s.Meadow() },
            new Theme { Name = "노을 해변", DustA = C(0xFFF0C0), DustB = C(0xFFD090), DustWind = new Vector3(1.2f, 0.1f, 0.3f), DustSize = 0.05f, Top = C(0x5B4FA8), Fog = C(0xFFB98A), Hill = C(0xA8607A), Sun = C(0xFFB070) * 0.85f, Sky = C(0xB08AB8) * 0.70f, Shade = C(0xA87858) * 0.6f, SunAt = new Vector2(20f, 20f), SunSize = 0.085f,
                GroundA = C(0xE8BE86), GroundB = C(0xF6D8A4), Ripple = 1f, Sparkle = 0.25f, Build = s => s.Beach() },
            new Theme { Name = "밤의 도시", DustA = C(0xFFE6A0), DustB = C(0x9CC4FF), DustWind = new Vector3(0.2f, 0.1f, 0.2f), DustSize = 0.05f, Top = C(0x0A1238), Fog = C(0x34508F), Hill = C(0x16234F), Sun = C(0xA9C4FF) * 0.50f, Sky = C(0x5A74C0) * 0.62f, Shade = C(0x3A3F70) * 0.6f, SunAt = new Vector2(42f, -30f), SunSize = 0.06f, Stars = 1f, Clouds = 0.25f,
                GroundA = C(0x4C5480), GroundB = C(0x5E6694), Tile = 1f, Build = s => s.City() },
            new Theme { Name = "버섯 숲", DustA = C(0x7CFFD8), DustB = C(0xE8B0FF), DustWind = new Vector3(0.1f, 0.35f, 0.1f), DustSize = 0.09f, DustRate = 22f, Top = C(0x35206E), Fog = C(0x8A66C4), Hill = C(0x4A2F86), Sun = C(0xF0B8FF) * 0.62f, Sky = C(0x8E78D0) * 0.66f, Shade = C(0x4A6A78) * 0.6f, SunAt = new Vector2(50f, 60f), Stars = 0.6f, Clouds = 0.4f, FogEnd = 40f,
                GroundA = C(0x3E7A6A), GroundB = C(0x57A07A), Line = C(0x7CFFD8), Sparkle = 1f, Build = s => s.Mushrooms() },
            new Theme { Name = "얼음 나라", DustA = C(0xFFFFFF), DustB = C(0xE0F2FF), DustWind = new Vector3(0.5f, -1.1f, 0.2f), DustSize = 0.09f, DustRate = 36f, Top = C(0x3E8AD0), Fog = C(0xD8EEFA), Hill = C(0x8FB8DC), Sun = C(0xFFF6EC) * 0.62f, Sky = C(0xA8CCF0) * 0.72f, Shade = C(0x8CA8D0) * 0.62f, SunAt = new Vector2(32f, -50f), Clouds = 0.75f,
                GroundA = C(0xB4CCE2), GroundB = C(0xD6E4F0), Sparkle = 0.8f, Build = s => s.Ice() },
            new Theme { Name = "사막 유적", DustA = C(0xF4D8A0), DustB = C(0xFFE8C0), DustWind = new Vector3(2.4f, 0.05f, 0.8f), DustSize = 0.05f, DustRate = 24f, Top = C(0x3A8CC8), Fog = C(0xF6DDAE), Hill = C(0xC89A5E), Sun = C(0xFFE6B0) * 0.86f, Sky = C(0xB8B8B0) * 0.62f, Shade = C(0xB08850) * 0.62f, SunAt = new Vector2(58f, 10f), SunSize = 0.065f, Clouds = 0.15f,
                GroundA = C(0xDCA864), GroundB = C(0xECC484), Ripple = 1f, Build = s => s.Desert() },
            new Theme { Name = "안개 늪", DustA = C(0xD8FF8A), DustB = C(0xB8F0A0), DustWind = new Vector3(0.15f, 0.1f, 0.1f), DustSize = 0.08f, Top = C(0x5C7478), Fog = C(0x93A79E), Hill = C(0x5C7268), Sun = C(0xE4E8C8) * 0.42f, Sky = C(0x90A49C) * 0.70f, Shade = C(0x4E5E48) * 0.65f, Clouds = 0.9f, SunSize = 0.03f, FogEnd = 31f,
                GroundA = C(0x4A5C3A), GroundB = C(0x66734A), Build = s => s.Swamp() },
            new Theme { Name = "용암 지대", DustA = C(0xFFB040), DustB = C(0xFF5A20), DustWind = new Vector3(0.4f, 1.1f, 0.2f), DustSize = 0.07f, DustRate = 30f, Top = C(0x240A12), Fog = C(0x8A3420), Hill = C(0x3A1218), Sun = C(0xFFA070) * 0.62f, Sky = C(0xA05848) * 0.62f, Shade = C(0xB04A24) * 0.6f, SunAt = new Vector2(36f, 140f), SunSize = 0.04f, Clouds = 0.7f, FogEnd = 40f,
                GroundA = C(0x4A3238), GroundB = C(0x664248), Line = C(0xFF7A1E), Crack = 1f, Build = s => s.Lava() },
            new Theme { Name = "별빛 우주", DustA = C(0x8AE8FF), DustB = C(0xFF9AE0), DustWind = new Vector3(0.1f, 0.25f, 0.1f), DustSize = 0.07f, DustRate = 20f, Top = C(0x05040F), Fog = C(0x2A2A72), Hill = C(0x141448), Sun = C(0xD8E0FF) * 0.66f, Sky = C(0x6E70D0) * 0.60f, Shade = C(0x5A3E98) * 0.6f, SunAt = new Vector2(46f, 100f), SunSize = 0.03f, Stars = 1f, Clouds = 0.12f, Planets = 1f,
                GroundA = C(0x5C5A98), GroundB = C(0x7A72B8), Line = C(0x66E0FF), Sparkle = 0.7f, Build = s => s.Space() },
            new Theme { Name = "대마왕 성", DustA = C(0xFF6A4A), DustB = C(0xFF2E6E), DustWind = new Vector3(0.3f, 0.9f, 0.3f), DustSize = 0.07f, DustRate = 26f, Top = C(0x12040F), Fog = C(0x5C1838), Hill = C(0x26081C), Sun = C(0xFF7A8A) * 0.62f, Sky = C(0x8A4870) * 0.62f, Shade = C(0x5C2040) * 0.65f, SunAt = new Vector2(38f, -20f), SunSize = 0.095f, Stars = 0.5f, Clouds = 0.55f, FogEnd = 42f,
                GroundA = C(0x503A52), GroundB = C(0x64465E), Line = C(0xFF2E4E), Tile = 1f, Crack = 0.45f, Build = s => s.Castle() }
        };

        public static Theme Of(int chapter) => All[(chapter - 1) % All.Length];

        public Vector3 SunDirection => Quaternion.Euler(-SunAt.x, SunAt.y, 0f) * Vector3.forward;
    }
}
