// 캐릭터, 악당, 나무, 건물에 쓰는 기본 재질. 정점 색을 쓰고 그림자를 주고받는다.
// uv.x는 움직이는 부위(1·2 발, 3·4 날개, 5 가시공, 6 흔들리는 잎, 7·8 팔), 색의 알파는 광택 배율, uv.y는 스스로 빛나는 정도.
Shader "BalloonHero/Solid"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Flash ("Hit flash", Range(0, 1)) = 0
        _Glow ("Self light", Range(0, 1)) = 0
        _Phase ("Walk phase", Float) = 0
        _Ammo ("Ammo size", Float) = 1
        _Gloss ("Gloss", Range(0, 1)) = 0.35
        _Near ("See-through distance", Float) = 0
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "World.cginc"
    float _Gloss, _Near;
    float3 _HeroPos;
    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
        UNITY_DEFINE_INSTANCED_PROP(float, _Flash)
        UNITY_DEFINE_INSTANCED_PROP(float, _Glow)
        UNITY_DEFINE_INSTANCED_PROP(float, _Phase)
        UNITY_DEFINE_INSTANCED_PROP(float, _Ammo)
    UNITY_INSTANCING_BUFFER_END(Props)

    struct appdata
    {
        float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float3 moved(float3 p, float part)
    {
        float t = UNITY_ACCESS_INSTANCED_PROP(Props, _Phase);
        if (part < 0.5) return p;
        if (part < 2.5)
        {
            float s = part < 1.5 ? 1.0 : -1.0;
            p.z += sin(t) * 0.36 * s;
            p.y += max(0.0, cos(t) * s) * 0.2;
        }
        else if (part < 4.5)
        {
            float s = part < 3.5 ? 1.0 : -1.0, a = sin(t * 3.0) * 0.7;
            float2 q = float2(p.x * s - 0.7, p.y - 0.2);
            p.xy = float2((q.x * cos(a) - q.y * sin(a) + 0.7) * s, q.x * sin(a) + q.y * cos(a) + 0.2);
        }
        else if (part < 5.5) p = lerp(float3(1.05, 0.35, 0.35), p, UNITY_ACCESS_INSTANCED_PROP(Props, _Ammo));
        else if (part > 8.5) return p;
        else if (part > 6.5)
        {
            // 팔은 어깨를 축으로 앞뒤로 흔든다
            float a = sin(t) * (part < 7.5 ? 0.55 : -0.55);
            p.yz = float2(p.y * cos(a) - p.z * sin(a), p.y * sin(a) + p.z * cos(a));
        }
        else
        {
            float3 o = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
            p.x += sin(_Time.y * 1.6 + o.x * 0.5 + o.z * 0.3) * 0.045 * min(p.y, 4.0);
        }
        return p;
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION; float4 n : TEXCOORD0; float3 w : TEXCOORD1; float4 c : COLOR;
                UNITY_SHADOW_COORDS(2)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                v.vertex.xyz = moved(v.vertex.xyz, v.uv.x);
                o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = float4(UnityObjectToWorldNormal(v.normal), v.uv.x > 8.5 ? -1.0 : v.color.a);   // w: 광택 배율, 음수면 연못
                o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1));
                o.c = float4(v.color.rgb * UNITY_ACCESS_INSTANCED_PROP(Props, _Color).rgb, max(v.uv.y, UNITY_ACCESS_INSTANCED_PROP(Props, _Glow)));
                UNITY_TRANSFER_SHADOW(o, o.w);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                if (_Near > 0.0)
                {
                    float2 s = floor(fmod(i.pos.xy, 4.0));
                    float bayer = frac(s.x * 0.5 + s.y * 0.25 + fmod(s.x + s.y, 2.0) * 0.375) * 0.94 + 0.03;
                    float3 d = i.w - _WorldSpaceCameraPos, h = _HeroPos - _WorldSpaceCameraPos;
                    float far = length(h), along = dot(d, h / far);
                    float keep = smoothstep(_Near * 0.6, _Near * 0.8, length(d));
                    // 카메라와 주인공 사이를 가리는 부분은 둥글게 뚫어 준다
                    if (along < far - 0.9) keep = min(keep, smoothstep(1.1, 2.4, length(d - h / far * along) * far / max(along, 0.5)));
                    clip(keep - bayer);
                }
                float3 v = normalize(i.w - _WorldSpaceCameraPos), n = normalize(i.n.xyz);
                if (dot(n, v) > 0.0) n = -n;
                UNITY_LIGHT_ATTENUATION(shadow, i, i.w);
                shadow *= cloudShadow(i.w);
                if (i.n.w < -0.5) return float4(applyFog(pondColor(i.c.rgb, i.w, i.c.a, shadow), i.w), 1);
                float3 c = litColor(i.c.rgb, n, v, shadow, _Gloss * i.n.w);
                c = lerp(c, i.c.rgb * 1.15, i.c.a);
                c = lerp(c, float3(0.8, 0.95, 1.0), UNITY_ACCESS_INSTANCED_PROP(Props, _Flash) * 0.8);
                return float4(applyFog(c, i.w), 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                v.vertex.xyz = moved(v.vertex.xyz, v.uv.x);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
