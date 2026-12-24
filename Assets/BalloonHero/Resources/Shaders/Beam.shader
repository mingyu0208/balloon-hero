// 번개, 그리고 물보라에 비친 무지개
Shader "BalloonHero/Beam"
{
    Properties { _Rainbow ("Rainbow", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+4" "IgnoreProjector" = "True" }
        Pass
        {
            // 색은 덮고 빛은 더한다
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Studio.cginc"
            float _Rainbow;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 color : COLOR)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv; o.c = color;
                return o;
            }

            float4 bolt(v2f i)
            {
                float y = abs(i.uv.y * 2.0 - 1.0), core = smoothstep(0.45, 0.05, y);
                float a = saturate(core + 0.55 * smoothstep(1.0, 0.2, y)) * i.c.a;
                return float4(lerp(i.c.rgb, 1.0, core) * a, a);
            }

            float4 rainbow(v2f i)
            {
                float x = i.uv.x, t = _Time.y;
                // 물결에 비친 듯 띠가 살짝 일렁인다
                float y = i.uv.y + 0.035 * vnoise(float3(x * 6.0 - t * 2.4, t * 0.8, 3.0));
                float band = saturate((y - 0.17) / 0.66);
                // 빨강에서 보라까지 경계 없이 이어지는 색
                float3 c = saturate(0.56 + 0.50 * cos(6.2832 * (band * 0.80 + float3(0.0, 0.67, 0.34))));
                c = lerp(c, float3(0.62, 0.34, 1.0), smoothstep(0.82, 1.0, band));
                float body = smoothstep(0.10, 0.30, y) * smoothstep(0.90, 0.70, y);
                float glow = exp(-10.0 * (y - 0.5) * (y - 0.5));
                // 안쪽을 흐르는 가는 빛결
                float strand = 0.5 + 0.5 * vnoise(float3(x * 7.0 - t * 5.0, y * 22.0, 1.0));
                float gleam = smoothstep(0.62, 0.95, strand);
                float pulse = pow(saturate(0.5 + 0.5 * sin(x * 9.0 - t * 8.0)), 6.0);
                // 물방울이 반짝이는 점
                float2 g = float2(x * 34.0 - t * 5.0, y * 6.0), id = floor(g), f = frac(g) - 0.5;
                float r = frac(sin(dot(id, float2(12.99, 78.23))) * 43758.5);
                f += (float2(r, frac(r * 7.3)) - 0.5) * 0.5;
                float star = smoothstep(0.75, 1.0, r) * saturate(0.035 / (abs(f.x) * abs(f.y) * 14.0 + dot(f, f) * 1.6 + 0.02) - 0.12) * (0.5 + 0.5 * sin(t * 9.0 + r * 40.0));
                float ends = smoothstep(0.0, 0.14, x) * smoothstep(1.0, 0.90, x) * i.c.a;
                float a = body * (0.60 + 0.22 * strand) * ends;
                float3 light = c * glow * 0.22 + (c * 0.5 + 0.5) * (gleam * 0.38 + pulse * 0.28) * body + star * body * 0.9;
                return float4(c * a + light * ends, a);
            }

            float4 frag(v2f i) : SV_Target { return _Rainbow > 0.5 ? rainbow(i) : bolt(i); }
            ENDCG
        }
    }
}
