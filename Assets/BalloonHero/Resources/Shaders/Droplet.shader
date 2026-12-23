Shader "BalloonHero/Droplet"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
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

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };

            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv * 2.0 - 1.0;
                o.c = color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // 평면 위에 구의 법선을 그려 물방울처럼 보이게 한다
                float r2 = dot(i.uv, i.uv);
                clip(1.0 - r2);
                float3 v = float3(0, 0, 1);
                float3 n = normalize(float3(i.uv, -sqrt(max(1.0 - r2, 0.001))));
                float3 c = tint(throughWater(v, n), i.c.rgb) * 1.5 + studio(reflect(v, n)) * (schlick(v, n) + 0.25) + i.c.rgb * 0.10;
                c = filmic(c);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, i.c.a * smoothstep(1.0, 0.82, r2));
            }
            ENDCG
        }
    }
}
