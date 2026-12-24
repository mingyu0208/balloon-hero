// 햇빛, 하늘빛, 안개. 값은 단계마다 World.cs가 전역으로 넣는다.
#ifndef BALLOON_WORLD_INCLUDED
#define BALLOON_WORLD_INCLUDED
#include "Studio.cginc"

float3 _SunDir, _SunCol, _SkyCol, _GndCol, _FogCol;
float4 _FogRange;   // x: 시작 거리, y: 끝 거리
float _CloudShade;    // 땅에 흘러가는 구름 그림자의 진하기

float3 applyFog(float3 c, float3 w)
{
    float3 d = w - _WorldSpaceCameraPos;
    float f = smoothstep(_FogRange.x, _FogRange.y, length(d.xz));
    // 해가 있는 쪽 안개는 햇빛에 물든다
    float glow = pow(saturate(dot(normalize(d), _SunDir)), 6.0);
    return lerp(c, _FogCol + _SunCol * glow * 0.16, f);
}

float cloudShadow(float3 w)
{
    float n = vnoise(float3(w.xz * 0.055 + _Time.y * float2(0.10, 0.06), 11.0));
    return 1.0 - _CloudShade * smoothstep(-0.05, 0.45, n);
}

// 연못. edge는 물가에 가까운 정도(0~1)
float3 pondColor(float3 albedo, float3 w, float edge, float shadow)
{
    float t = _Time.y;
    float2 p = w.xz;
    float3 n = normalize(float3(
        0.09 * sin(p.x * 2.3 + t * 1.3 + sin(p.y * 1.7 + t)) + 0.05 * sin(p.x * 6.1 - t * 2.1 + p.y * 3.0), 1.0,
        0.09 * sin(p.y * 2.9 - t * 1.1 + sin(p.x * 2.1 - t * 0.7)) + 0.05 * sin(p.y * 7.3 + t * 1.9 + p.x * 2.0)));
    float3 v = normalize(w - _WorldSpaceCameraPos), r = reflect(v, n);
    float3 c = albedo * (_SkyCol + _SunCol * (0.45 + 0.55 * shadow));
    // 바닥에 어른거리는 빛그물
    float web = smoothstep(0.13, 0.0, abs(vnoise(float3(p * 1.9, t * 0.55)) + 0.35 * vnoise(float3(p * 4.1, 5.0 - t * 0.8))));
    c += albedo * web * 0.55 * shadow + _SunCol * web * 0.06 * shadow;
    float fres = pow(1.0 - saturate(-dot(v, n)), 3.0);
    c = lerp(c, lerp(_FogCol, _SkyCol * 1.5, saturate(r.y * 1.4)), 0.10 + 0.72 * fres);
    c += _SunCol * pow(saturate(dot(r, _SunDir)), 160.0) * 1.6 * shadow;
    float foam = smoothstep(0.90, 0.99, edge + 0.045 * sin(t * 1.4 + p.x * 1.5 + p.y) + 0.05 * vnoise(float3(p * 5.0, t * 0.5)));
    return lerp(c, (_SkyCol + _SunCol) * 0.85, foam * 0.6);
}

float3 litColor(float3 albedo, float3 n, float3 v, float shadow, float gloss)
{
    float nl = dot(n, _SunDir);
    // 경계가 부드러운 장난감 같은 명암
    float d = smoothstep(-0.15, 0.65, nl) * lerp(0.12, 1.0, shadow);
    float3 amb = lerp(_GndCol, _SkyCol, n.y * 0.5 + 0.5);
    float3 c = albedo * (amb + _SunCol * d);
    float rim = pow(1.0 - saturate(-dot(v, n)), 3.0) * saturate(n.y * 0.6 + 0.6);
    c += _SkyCol * rim * (0.12 + 0.5 * gloss);
    float3 h = normalize(_SunDir - v);
    c += _SunCol * pow(saturate(dot(n, h)), 48.0) * gloss * shadow;
    return c;
}

// studio()는 카메라가 +z를 본다고 가정하므로 카메라 기준 방향으로 바꿔서 쓴다
float3 toStudio(float3 d) { return float3(dot(UNITY_MATRIX_V[0].xyz, d), dot(UNITY_MATRIX_V[1].xyz, d), -dot(UNITY_MATRIX_V[2].xyz, d)); }
#endif
