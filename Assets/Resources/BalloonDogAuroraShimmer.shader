Shader "BalloonDog/Aurora Rotor Shimmer"
{
    Properties
    {
        _Intensity ("Shimmer Strength", Range(0, 1)) = 0.68
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 lightColor : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                half2 rotorOffset = input.positionOS.xz;
                half radius = length(rotorOffset);
                half maxRadius = rotorOffset.x * rotorOffset.y >= 0.0h ? 1.53h : 1.08h;
                half bladePosition = saturate(radius / maxRadius);
                float timePhase = _Time.y * 1.94 - bladePosition * 6.6 + rotorOffset.x * 2.2;
                half wave = 0.5h + 0.5h * sin(timePhase);
                half3 green = half3(0.13h, 1.0h, 0.46h);
                half3 turquoise = half3(0.10h, 0.92h, 0.90h);
                half3 ice = half3(0.23h, 0.60h, 1.0h);
                half3 stripe = lerp(lerp(green, turquoise, smoothstep(0.0h, 0.54h, wave)),
                    ice, smoothstep(0.46h, 1.0h, wave));
                half3 faceColor = lerp(ice * 0.85h, half3(0.48h, 0.96h, 1.0h),
                    saturate(dot(input.normalOS, half3(-0.39h, 0.84h, 0.37h))));
                half3 color = lerp(faceColor, stripe, smoothstep(0.16h, 0.25h, radius));
                output.lightColor = color * (0.83h + _Intensity * (0.27h + 0.15h * wave));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.lightColor, 1.0h);
            }
            ENDHLSL
        }
    }
}
