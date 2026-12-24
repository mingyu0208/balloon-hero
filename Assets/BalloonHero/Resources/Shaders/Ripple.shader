// 땅 위로 퍼지는 물거품 고리와 얇은 물막. 얼음 파동에도 쓴다.
Shader "BalloonHero/Ripple"
{
    Properties { _Color ("Color", Color) = (0.3, 0.75, 1, 1)  _T ("Time 0..1", Float) = 0  _Seed ("Seed", Float) = 0  _Ice ("Ice", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-12" "IgnoreProjector" = "True" }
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
            float4 _Color;
            float _T, _Seed, _Ice;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.w = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                o.uv = uv * 2.0 - 1.0;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv);
                float2 p = i.w.xz;
                float lace = vnoise(float3(p * 2.4, _Seed + _T * 2.0)), fine = vnoise(float3(p * 7.5, _Seed + _T * 3.0));
                float front = lerp(0.25, 0.93, 1.0 - (1.0 - _T) * (1.0 - _T)) + 0.06 * lace;
                float left = 1.0 - _T;
                float inside = smoothstep(front, front - 0.05, r);
                float ring = inside * smoothstep(front - 0.16 - 0.10 * _T, front - 0.02, r);
                float web = smoothstep(0.17, 0.02, abs(lace + 0.5 * fine)) * inside * smoothstep(0.0, front, r);      // 거품 그물
                float foam = saturate(ring * (0.75 + 0.5 * fine) + web * 0.55);
                float frost = smoothstep(0.10, 0.0, abs(frac(atan2(i.uv.y, i.uv.x) * 3.8197 + 0.25 * lace) - 0.5) * r) * inside;
                foam = lerp(foam, saturate(ring + frost * 0.6 + web * 0.3), _Ice);
                float glint = pow(saturate(0.5 + 0.5 * lace + 0.3 * fine), 8.0) * inside;
                float3 day = saturate(_SunCol + _SkyCol * 0.9) * 0.85 + 0.2;
                float3 c = lerp(_Color.rgb * day * 0.8 + glint * 0.5, float3(0.93, 0.98, 1.0) * day, foam);
                float alpha = saturate(foam * 0.9 + inside * 0.42) * smoothstep(0.0, 0.45, left) * _Color.a;
                return float4(applyFog(c, i.w), alpha);
            }
            ENDCG
        }
    }
}
