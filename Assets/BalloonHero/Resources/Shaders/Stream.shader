// 날아가는 물풍선과 물방울 구슬이 남기는 물줄기
Shader "BalloonHero/Stream"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-1" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Studio.cginc"
            #include "World.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float4 c : COLOR; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                v2f o;
                o.w = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                o.uv = uv; o.c = color;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float y = i.uv.y * 2.0 - 1.0, x = i.uv.x;
                float n = vnoise(float3(x * 7.0 - _Time.y * 5.0, y * 1.6, 3.0)), m = vnoise(float3(x * 16.0 - _Time.y * 9.0, y * 4.0, 8.0));
                float body = 1.0 - abs(y + 0.22 * n);
                float keep = smoothstep(0.02, 0.22, body - x * 0.75 + 0.35 * n * x);
                float edge = smoothstep(0.45, 0.10, body - x * 0.5) + smoothstep(0.35, 0.75, m) * 0.6;
                float3 day = saturate(_SunCol + _SkyCol * 0.9) * 0.85 + 0.2;
                float3 c = lerp(i.c.rgb, float3(0.92, 0.98, 1.0), saturate(edge * 0.75)) * day;
                return float4(applyFog(c, i.w), keep * i.c.a * (1.0 - x * 0.7));
            }
            ENDCG
        }
    }
}
