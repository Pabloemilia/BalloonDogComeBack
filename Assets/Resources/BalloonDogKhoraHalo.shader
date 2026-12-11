Shader "BalloonDog/Khora Rotor Halo"
{
    Properties
    {
        _Opacity ("Halo Opacity", Range(0, 0.5)) = 0.27
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha One
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float3 centerOS : POSITION;
                half2 corner : TEXCOORD0;
                half2 settings : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 corner : TEXCOORD0;
                half4 glow : TEXCOORD1;
                half sparkle : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                half tip = step(3.5h, input.settings.y);
                half center = 1.0h - step(0.5h, input.settings.y);
                half phase = sin(_Time.y * 2.0 + input.settings.y * 2.0944);
                half twinkle = smoothstep(0.35h, 0.95h, phase);
                half radius = input.settings.x * (1.0h + phase * 0.06h);
                float3 viewPosition = TransformWorldToView(TransformObjectToWorld(input.centerOS));
                viewPosition.xy += input.corner * radius;
                viewPosition.z += 0.045;
                output.positionCS = mul(UNITY_MATRIX_P, float4(viewPosition, 1.0));
                half3 color = lerp(half3(0.91h, 0.20h, 0.87h), half3(0.76h, 0.40h, 1.0h), center);
                color = lerp(color, half3(0.80h, 0.48h, 1.0h), tip);
                output.glow = half4(color, _Opacity * (0.82h + phase * 0.18h) * lerp(1.0h, 0.50h, tip));
                output.sparkle = (0.06h + twinkle * 0.18h) * max(tip, center * 0.75h);
                output.corner = input.corner;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half radiusSq = dot(input.corner, input.corner);
                half falloff = 1.0h - smoothstep(0.04h, 1.0h, radiusSq);
                half2 axes = abs(input.corner);
                half streak = 1.0h - smoothstep(0.015h, 0.11h, min(axes.x, axes.y));
                half glint = streak * (1.0h - smoothstep(0.0h, 0.48h, max(axes.x, axes.y))) * input.sparkle;
                return half4(input.glow.rgb, falloff * falloff * input.glow.a + glint);
            }
            ENDHLSL
        }
    }
}
