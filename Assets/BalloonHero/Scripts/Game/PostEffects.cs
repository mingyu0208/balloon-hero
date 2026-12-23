using UnityEngine;

namespace BalloonHero
{
    /// <summary>카메라에 붙어 빛 번짐과 색감을 더한다.</summary>
    public sealed class PostEffects : MonoBehaviour
    {
        const int Steps = 4;
        readonly RenderTexture[] chain = new RenderTexture[Steps];
        Material mat;

        /// <summary>목숨이 하나 남았을 때 가장자리가 붉어지는 정도.</summary>
        public float Danger { get; set; }
        /// <summary>얼음 파동을 쓸 때 가장자리가 하얘지는 정도.</summary>
        public float Ice { get; set; }

        void Awake() => mat = Materials.Create("PostFx");

        void OnRenderImage(RenderTexture source, RenderTexture target)
        {
            int w = source.width / 4, h = source.height / 4;
            Texture from = source;
            for (int i = 0; i < Steps; i++)
            {
                chain[i] = RenderTexture.GetTemporary(Mathf.Max(2, w >> i), Mathf.Max(2, h >> i), 0, RenderTextureFormat.Default);
                chain[i].filterMode = FilterMode.Bilinear;
                Graphics.Blit(from, chain[i], mat, i == 0 ? 0 : 1);
                from = chain[i];
            }
            for (int i = Steps - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], mat, 2);
            mat.SetTexture("_Bloom", chain[0]);
            mat.SetFloat("_Danger", Danger);
            mat.SetFloat("_Ice", Ice);
            Graphics.Blit(source, target, mat, 3);
            for (int i = 0; i < Steps; i++) RenderTexture.ReleaseTemporary(chain[i]);
        }
    }
}
