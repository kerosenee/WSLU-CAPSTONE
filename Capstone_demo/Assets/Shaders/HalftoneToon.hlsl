// Custom Function code used by HalftoneToon.shadergraph and HalftoneToonOutline.shadergraph.

#ifndef HALFTONE_TOON_INCLUDED
#define HALFTONE_TOON_INCLUDED

#ifndef SHADERGRAPH_PREVIEW
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#endif

// Overlay blend, faded in by opacity.
float3 HT_Filter(float3 c, float3 filterColor, float opacity)
{
    c = saturate(c);
    float3 overlay = lerp(2.0 * c * filterColor, 1.0 - 2.0 * (1.0 - c) * (1.0 - filterColor), step(0.5, c));
    return lerp(c, overlay, saturate(opacity));
}

// Halftone dot coverage: dot size grows with amount (0 = none, 1 = solid).
float HT_Dots(float amount, float dist)
{
    float radius = sqrt(saturate(amount)) * 0.7072;
    float aa = max(fwidth(dist), 1e-5);
    float mask = saturate((radius - dist) / aa + 0.5) * step(1e-3, amount);
    return lerp(mask, 1.0, step(0.999, amount));
}

// ---- Toon + halftone surface (fragment) ----
void HalftoneToon_float(
    float4 Albedo, float4 Tint, float3 PositionWS, float3 NormalWS,
    float ShadowThreshold, float HighlightThreshold, float HalftoneSpread,
    float DotDensity, float DotAngle, float4 HalftoneColor, float HalftoneOpacity,
    float ShadowBrightness, float HighlightBrightness,
    float4 ShadowFilter, float ShadowOpacity,
    float4 MidtoneFilter, float MidtoneOpacity,
    float4 HighlightFilter, float HighlightOpacity,
    out float3 Color)
{
    float3 n = normalize(NormalWS);

    // Light: half-lambert x shadows
#ifdef SHADERGRAPH_PREVIEW
    float light = dot(n, normalize(float3(0.5, 0.6, -0.6))) * 0.5 + 0.5;
    float3 lightColor = 1.0;
#else
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(PositionWS));
    #else
        float4 shadowCoord = TransformWorldToShadowCoord(PositionWS);
    #endif
    Light mainLight = GetMainLight(shadowCoord);
    float light = (dot(n, mainLight.direction) * 0.5 + 0.5) * mainLight.shadowAttenuation;
    float3 lightColor = mainLight.color;
#endif

    // Screen-space halftone grid
    float4 positionCS = TransformWorldToHClip(PositionWS);
    float2 uv = positionCS.xy / positionCS.w * float2(_ScreenParams.x / _ScreenParams.y, 1.0);
    float s, c;
    sincos(radians(DotAngle), s, c);
    uv = float2(c * uv.x - s * uv.y, s * uv.x + c * uv.y) * DotDensity * 0.5;
    float dist = length(frac(uv) - 0.5);

    // Band masks with halftone transitions
    float spread = max(HalftoneSpread, 1e-4);
    float shadowMask = HT_Dots(1.0 - smoothstep(ShadowThreshold - spread, ShadowThreshold + spread, light), dist);
    float highlightMask = HT_Dots(smoothstep(HighlightThreshold - spread, HighlightThreshold + spread, light), dist) * (1.0 - shadowMask);
    float midMask = saturate(1.0 - shadowMask - highlightMask);

    // Band colours + colour filters
    float3 base = Albedo.rgb * Tint.rgb * lightColor;
    float3 shadowCol    = HT_Filter(base * ShadowBrightness,    ShadowFilter.rgb,    ShadowOpacity);
    float3 midCol       = HT_Filter(base,                       MidtoneFilter.rgb,   MidtoneOpacity);
    float3 highlightCol = HT_Filter(base * HighlightBrightness, HighlightFilter.rgb, HighlightOpacity);

    // Halftone ink colour for the shadow dots (and the solid shadow they grow into)
    shadowCol = lerp(shadowCol, HalftoneColor.rgb, saturate(HalftoneOpacity));

    Color = shadowCol * shadowMask + midCol * midMask + highlightCol * highlightMask;
}

// ---- Outline (vertex): pushes the hull out a constant number of screen pixels ----
// Width is in pixels at 1080p, so thickness stays uniform at any distance/resolution.
// SmoothNormal (UV3) is baked by Editor/OutlineNormalsPostprocessor.cs in tangent space;
// if a mesh has none, the regular normal is used.
void HalftoneOutline_float(float3 PositionOS, float3 NormalOS, float3 TangentOS, float3 BitangentOS,
                           float3 SmoothNormal, float Width, out float3 Out)
{
    float3 n = NormalOS;
    if (dot(SmoothNormal, SmoothNormal) > 1e-4)
        n = SmoothNormal.x * TangentOS + SmoothNormal.y * BitangentOS + SmoothNormal.z * NormalOS;

    float3 positionVS = TransformWorldToView(TransformObjectToWorld(PositionOS));
    float3 normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(n), true);

    float2 dir = normalVS.xy;
    dir = dot(dir, dir) > 1e-8 ? normalize(dir) : 0;

    float depth = unity_OrthoParams.w > 0.5 ? 1.0 : -positionVS.z;
    positionVS.xy += dir * Width * 2.0 * depth / (abs(UNITY_MATRIX_P[1][1]) * 1080.0);

    Out = TransformWorldToObject(mul(UNITY_MATRIX_I_V, float4(positionVS, 1.0)).xyz);
}

#endif
