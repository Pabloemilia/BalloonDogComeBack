Shader "BalloonDog/Arlecchino Rotor Shimmer"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 color : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                float face = saturate(.48 + dot(input.normalOS, float3(-.39, .44, .26)));
                float3 violet = float3(.72, .012, .036);
                float3 orchid = float3(1.10, .20, .12);
                float pulse = .98 + .08 * sin(_Time.y * 1.65 + length(input.positionOS.xz) * 4.0);
                output.color = lerp(violet, orchid, face) * pulse;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
