using UnityEngine;

namespace BalloonHero
{
    /// <summary>기기에 맞춰 그림자와 효과의 무게를 정한다.</summary>
    public static class GameQuality
    {
        public static bool Phone => Application.isMobilePlatform;

        public static void Apply()
        {
            QualitySettings.pixelLightCount = 1;
            QualitySettings.shadows = Phone ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowDistance = Phone ? 24f : 38f;
            QualitySettings.shadowCascades = Phone ? 1 : 2;
            QualitySettings.shadowResolution = Phone ? ShadowResolution.Medium : ShadowResolution.VeryHigh;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.antiAliasing = Phone ? 2 : 4;
        }
    }
}
