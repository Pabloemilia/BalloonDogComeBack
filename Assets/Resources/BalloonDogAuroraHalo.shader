Shader "BalloonDog/Aurora Rotor Halo"
{
    Properties
    {
        _Opacity ("Halo Opacity", Range(0, 0.5)) = 0.20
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
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                half phase = sin(_Time.y * 1.2h + input.settings.y * 1.3h);
                half radius = input.settings.x * (1.0h + phase * 0.06h);
                float3 viewPosition = TransformWorldToView(TransformObjectToWorld(input.centerOS));
                viewPosition.xy += input.corner * radius;
                viewPosition.z += 0.055;
                output.positionCS = mul(UNITY_MATRIX_P, float4(viewPosition, 1.0));
                half center = 1.0h - step(0.5h, input.settings.y);
                half3 color = lerp(half3(0.53h, 0.66h, 1.0h), half3(0.28h, 0.80h, 1.0h), center);
                output.glow = half4(color, _Opacity * (0.88h + phase * 0.12h));
                output.corner = input.corner;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half falloff = 1.0h - smoothstep(0.04h, 1.0h, dot(input.corner, input.corner));
                return half4(input.glow.rgb, falloff * falloff * input.glow.a);
            }
            ENDHLSL
        }
    }
}
