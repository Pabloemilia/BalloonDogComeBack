Shader "BalloonDog/Aurora Rotor Shimmer"
{
    Properties
    {
        _Intensity ("Shimmer Strength", Range(0, 1)) = 0.48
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
                half timePhase = _Time.y * 1.20h - bladePosition * 3.0h;
                half wave = sin(timePhase);
                half tips = smoothstep(0.74h, 1.0h, bladePosition + wave * 0.04h);
                half3 mint = half3(0.29h, 0.88h, 0.74h);
                half3 lilac = half3(0.64h, 0.63h, 0.98h);
                half3 ice = half3(0.20h, 0.73h, 0.99h);
                half3 stripe = lerp(lerp(ice, mint, smoothstep(0.20h, 0.63h, bladePosition)), lilac, tips);
                half3 faceColor = lerp(ice * 0.78h, half3(0.52h, 0.87h, 0.99h),
                    saturate(dot(input.normalOS, half3(-0.39h, 0.84h, 0.37h))));
                half3 color = lerp(faceColor, stripe, smoothstep(0.16h, 0.25h, radius));
                output.lightColor = saturate(color * (0.80h + _Intensity * (0.32h + 0.14h * wave)));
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
