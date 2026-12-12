Shader "Hidden/ImHuman/AiHelmetDisplay"
{
    Properties
    {
        _FaceState ("Expression", Vector) = (0, 0, 0, 0)
        _FaceBlink ("Blink", Float) = 1
        _FaceTime ("Display time", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _FaceState;
            float _FaceBlink;
            float _FaceTime;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            float Segment(float2 p, float2 a, float2 b)
            {
                float2 direction = b - a;
                return length(p - a - direction * saturate(dot(p - a, direction) / max(dot(direction, direction), 0.00001)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 sphere = input.positionOS;
                float2 screen = sphere.xy;
                float blink = _FaceBlink;
                float happy = _FaceState.x;
                float caught = _FaceState.y;

                // Sample the expression at display-pixel centers, directly on the curved glass.
                const float pixel = .012;
                float2 p = (floor(screen / pixel) + .5) * pixel;
                float2 eye = float2(abs(p.x) - .205, p.y - .126);
                float neutral = Segment(eye, float2(0, -.054 * blink), float2(0, .054 * blink));
                float eyeX = clamp(eye.x, -.075, .075);
                float arch = .058 * blink * (1 - pow(eyeX / .075, 2));
                float smileEye = length(eye - float2(eyeX, arch));
                float frownEye = Segment(eye, float2(-.068, -.03 * blink), float2(.068, .04 * blink));
                float idle = saturate(1 - happy - caught);
                float eyeDistance = neutral * idle + smileEye * happy + frownEye * caught;

                float mouthX = clamp(p.x, -.115, .115);
                float corner = pow(mouthX / .115, 2);
                float mouthY = -.154 + (.067 * happy - .051 * caught) * (corner - .5);
                float mouthDistance = length(p - float2(mouthX, mouthY));
                float figure = 1 - smoothstep(.017, .024, min(eyeDistance, mouthDistance));

                float2 cell = abs(frac(screen / pixel) - .5);
                float gap = smoothstep(.36, .49, max(cell.x, cell.y));
                float gridVisibility = 1 - smoothstep(.0015, .006, max(fwidth(screen.x), fwidth(screen.y)));
                float pixels = 1 - gap * gridVisibility * .25;
                float front = smoothstep(.08, .28, sphere.z);
                float light = figure * pixels * front * (.96 + .04 * sin(_FaceTime * 9.0));
                float gleam = pow(saturate(1 - length((screen - float2(-.13, .28)) * float2(1.5, 3.0))), 3) * front;
                half3 glass = half3(.011, .024, .034) + gleam * half3(.08, .12, .14);
                half3 cyan = lerp(half3(.10, .82, .96), half3(.34, 1, .72), happy);
                half3 signal = lerp(cyan, half3(1, .26, .12), caught);
                return half4(glass + signal * light, 1);
            }
            ENDHLSL
        }
    }
}
