// 떠다니는 꽃잎, 눈, 반딧불
Shader "BalloonHero/Mote"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+2" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv * 2.0 - 1.0; o.c = color;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv * float2(1.0, 1.35));
                return float4(i.c.rgb * (1.0 + 0.4 * smoothstep(0.5, 0.0, r)), i.c.a * smoothstep(1.0, 0.45, r));
            }
            ENDCG
        }
    }
}
