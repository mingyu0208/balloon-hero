// 영상과 같은 스튜디오 조명을 수식으로 만든 공용 함수.
// 렌더 파이프라인 기능에 기대지 않으므로 Built-in과 URP에서 같은 그림이 나온다.
#ifndef BALLOON_STUDIO_INCLUDED
#define BALLOON_STUDIO_INCLUDED

float hash31(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float vnoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(hash31(i), hash31(i + float3(1, 0, 0)), f.x),
                   lerp(hash31(i + float3(0, 1, 0)), hash31(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(hash31(i + float3(0, 0, 1)), hash31(i + float3(1, 0, 1)), f.x),
                   lerp(hash31(i + float3(0, 1, 1)), hash31(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z) * 2.0 - 1.0;
}

float softRect(float2 p, float2 c, float2 h, float s)
{
    float2 d = smoothstep(h + s, h - s, abs(p - c));
    return d.x * d.y;
}

// 방향 d에서 들어오는 빛. 카메라는 +z를 본다.
float3 studio(float3 d)
{
    float3 c = float3(0.004, 0.010, 0.028);
    float ax = max(abs(d.x), 1e-3);
    float ay = max(abs(d.y), 1e-3);
    float az = max(abs(d.z), 1e-3);
    // 뒤쪽 좌우의 세로 조명
    c += float3(0.92, 0.97, 1.10) * 1.5 * softRect(d.yz / ax, float2(0.0, 0.62), float2(1.05, 0.26), 0.05);
    // 천장 조명
    if (d.y > 0.0) c += float3(1.0, 1.0, 1.0) * 1.1 * softRect(d.xz / ay, float2(0.0, 0.45), float2(0.95, 0.20), 0.05);
    // 바닥의 푸른 반사
    else c += float3(0.30, 0.55, 1.0) * 0.8 * softRect(d.xz / ay, float2(0.0, 0.55), float2(0.75, 0.10), 0.05);
    if (d.z > 0.0)
    {
        // 배경의 푸른 그라데이션
        float g = saturate(1.0 - length(d.xy / az - float2(-0.1, 0.12)) / 1.5);
        c += float3(0.10, 0.36, 0.66) * g * g;
    }
    else
    {
        // 앞쪽의 작은 창문 하이라이트
        c += float3(1.0, 0.96, 0.92) * 0.75 * softRect(d.xy / az, float2(-0.62, 0.62), float2(0.13, 0.13), 0.02);
    }
    return c;
}

float schlick(float3 v, float3 n)
{
    return 0.03 + 0.97 * pow(1.0 - saturate(-dot(v, n)), 5.0);
}

// 물로 채워진 공을 통과한 빛(들어갈 때와 나올 때 두 번 굴절)
float3 throughWater(float3 v, float3 n)
{
    float3 t = refract(v, n, 0.752);
    float3 n2 = normalize(n - 2.0 * dot(t, n) * t);
    float3 o = refract(t, -n2, 1.33);
    if (dot(o, o) < 0.01) o = reflect(t, -n2);
    return studio(o);
}

// 배경광이 파랗기 때문에 다른 색 풍선은 밝기만 가져와 제 색으로 물들인다
float3 tint(float3 light, float3 color)
{
    float l = dot(light, float3(0.35, 0.40, 0.25)) * 1.7;
    return lerp(light, float3(l, l, l), 0.85) * color;
}

float3 filmic(float3 c)
{
    c = max(c, 0.0);
    return saturate((c * (2.2 * c + 0.12)) / (c * (2.0 * c + 0.62) + 0.10));
}

// ---- 고무막: pole에서 구멍이 열리며 반대쪽으로 수축 ----
float3 peelLatex(float3 p, float3 pole, float peel, float seed)
{
    if (peel <= 0.0) return p;
    float r = length(p);
    float3 d = p / max(r, 1e-4);
    float c = clamp(dot(d, pole), -1.0, 1.0);
    float psi = acos(c);
    float3 t = d - c * pole;
    t = t / max(length(t), 1e-4);
    float k = peel / 3.14159;
    // 가장자리를 들쭉날쭉하게
    float tooth = vnoise(t * 2.3 + seed) * 0.55 + vnoise(t * 5.1 + seed * 2.0) * 0.25;
    float front = clamp(peel * (1.0 + tooth), 0.0, 3.05);
    float q = front + psi * (3.14159 - front) / 3.14159;
    float3 nd = cos(q) * pole + sin(q) * t;
    float edge = exp(-psi * 1.4);
    float wave = vnoise(nd * 3.0 + seed + peel * 1.2) * 0.38 * k + sin(psi * 9.0 + tooth * 6.0) * 0.05 * k;
    return nd * r * (1.0 + 0.32 * edge * k + wave) - pole * 1.1 * k * k * k;
}

// ---- 물: 풍선 모양 유지 -> 출렁임 -> 무너짐 (t: 0..1) ----
float3 burstWater(float3 p, float3 pole, float t, float seed)
{
    float r = length(p);
    float3 d = p / max(r, 1e-4);
    float psi = acos(clamp(dot(d, pole), -1.0, 1.0));
    float early = saturate(t * 6.0) * saturate(1.0 - t * 1.2);
    float ripple = sin(psi * 11.0 - t * 38.0) * 0.022 + vnoise(d * 5.0 + seed + t * 3.0) * 0.045;
    float g = smoothstep(0.16, 1.0, t);
    float lump = vnoise(d * 1.55 + seed) * 1.25 + vnoise(d * 3.4 + seed * 1.7 + t) * 0.55;
    float spike = pow(saturate(vnoise(d * 4.2 + seed * 3.1) * 0.5 + 0.5), 4.0);
    float s = 1.0 + ripple * early * 1.6 + g * (lump * 0.85 + spike * 1.5 - 0.10);
    float3 o = d * r * max(s, 0.10);
    o.y *= 1.0 - 0.18 * g;
    return o;
}
#endif
