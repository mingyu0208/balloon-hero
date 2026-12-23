// 그림자와 조준선에 쓰는 둥근 점
Shader "BalloonHero/Blob"
{
    Properties { _Color ("Color", Color) = (0, 0, 0, 0.5)  _Soft ("Softness", Range(0.05, 1)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Soft;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv * 2.0 - 1.0;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                return float4(_Color.rgb, _Color.a * smoothstep(1.0, 1.0 - _Soft, length(i.uv)));
            }
            ENDCG
        }
    }
}
