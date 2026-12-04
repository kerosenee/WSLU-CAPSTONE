Shader "Custom/VHSShader"
{
    Properties
    {
        _MainTex ("Video Texture", 2D) = "white" {}
        _Grain ("Grain", Range(0, 0.15)) = 0.04
        _Bleed ("Color Bleed", Range(0, 0.1)) = 0.003
        _Wobble ("Horizontal Wobble", Range(0, 0.01)) = 0.002
        _Tracking ("Tracking Glitch", Range(0, 1)) = 0
        _Static ("Full Screen Static", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
        }

        Cull Off
        ZWrite On
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            float _Grain;
            float _Bleed;
            float _Wobble;
            float _Tracking;
            float _Static;

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            FragmentInput vert(VertexInput input)
            {
                FragmentInput output;

                output.position =
                    UnityObjectToClipPos(input.position);

                output.uv =
                    TRANSFORM_TEX(input.uv, _MainTex);

                return output;
            }

            float4 frag(FragmentInput input) : SV_Target
            {
                // Horizontal wobble
                float2 videoUV = input.uv;

                videoUV.x +=
                    sin(input.uv.y * 24.0 + _Time.y * 3.0)
                    * _Wobble;

                // Tracking glitch
                float band = 1.0 - smoothstep(
                    0.025,
                    0.05,
                    abs(input.uv.y - 0.10)
                );

                float row = floor(input.uv.y * 120.0);

                float jump = sin(
                    row * 7.0 +
                    floor(_Time.y * 30.0) * 2.3
                );

                videoUV.x +=
                    jump * band * _Tracking * 0.035;

                // Sample footage
                float3 video =
                    tex2D(_MainTex, saturate(videoUV)).rgb;

                // Colour bleed
                float2 offset = float2(_Bleed, 0.0);

                float3 left = tex2D(
                    _MainTex,
                    saturate(videoUV - offset)
                ).rgb;

                float3 right = tex2D(
                    _MainTex,
                    saturate(videoUV + offset)
                ).rgb;

                float3 lumaWeights =
                    float3(0.299, 0.587, 0.114);

                float3 softened = lerp(
                    video,
                    (left + video + right) / 3.0,
                    0.25
                );

                float brightness =
                    dot(softened, lumaWeights);

                float3 average =
                    (left + video + right) / 3.0;

                float3 softColor =
                    average - dot(average, lumaWeights);

                video = saturate(
                    brightness + softColor * 0.90
                );

                // Grain
                float2 grainCell = floor(
                    input.uv * float2(640.0, 480.0)
                );

                float frame = floor(_Time.y * 30.0);

                float2 seed = grainCell +
                    float2(frame * 17.0, frame * 31.0);

                float3 rgbNoise = frac(sin(float3(
                    dot(seed, float2(12.9898, 78.233)),
                    dot(seed, float2(39.3468, 11.1351)),
                    dot(seed, float2(73.1562, 52.2357))
                )) * 43758.5453) - 0.5;

                float3 grain = lerp(
                    rgbNoise.rrr,
                    rgbNoise,
                    0.65
                );

                video = saturate(video + grain * _Grain);

                // Scanlines
                float lines = 0.5 + 0.5 * cos(
                    input.uv.y * 6.2831853 * 120.0
                );

                video *= 1.0 - lines * 0.4;

                // Full screen static
                float2 staticCell = floor(
                    input.uv * float2(320.0, 240.0)
                );

                float2 staticSeed = staticCell +
                    float2(frame * 17.0, frame * 31.0);

                float3 staticNoise = frac(sin(float3(
                    dot(staticSeed, float2(12.9898, 78.233)),
                    dot(staticSeed, float2(39.3468, 11.1351)),
                    dot(staticSeed, float2(73.1562, 52.2357))
                )) * 43758.5453) - 0.5;

                float3 snow = saturate(
                    float3(0.07, 0.06, 0.8) +
                    lerp(
                        staticNoise.rrr,
                        staticNoise,
                        0.35
                    ) * 0.35
                );

                video = lerp(video, snow, _Static);

                return float4(video, 1.0);
            }

            ENDCG
        }
    }
}