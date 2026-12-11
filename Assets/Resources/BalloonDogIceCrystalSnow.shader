Shader "BalloonDog/Ice Crystal Snow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 originOS : POSITION;
                float2 corner : TEXCOORD0;
                float2 sizeAndPhase : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 flakeUV : TEXCOORD0;
                float opacity : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float age = frac(_Time.y * .57 + input.sizeAndPhase.y);
                float3 positionWS = TransformObjectToWorld(input.originOS);
                positionWS.y -= age * 1.24;
                positionWS.x += sin(age * 3.14159 + input.sizeAndPhase.y * 6.28318) * age * .11;
                float3 positionVS = TransformWorldToView(positionWS);
                positionVS.xy += input.corner * input.sizeAndPhase.x;
                output.positionCS = mul(UNITY_MATRIX_P, float4(positionVS, 1.0));
                output.flakeUV = input.corner;
                output.opacity = .78 * smoothstep(0.0, .14, age) * (1.0 - smoothstep(.69, 1.0, age));
                return output;
            }

            float SegmentDistanceSq(float2 uv, float2 start, float2 end)
            {
                float2 axis = end - start;
                float2 offset = uv - start;
                float2 residual = offset - axis * saturate(dot(offset, axis) / dot(axis, axis));
                return dot(residual, residual);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Reflect and fold into one 30-degree half-spoke, including its two branches.
                float2 uv = abs(input.flakeUV);
                float2 diagonal = float2(abs(.5 * uv.x - .8660254 * uv.y), .8660254 * uv.x + .5 * uv.y);
                uv = lerp(uv, diagonal, step(uv.y * .5773503, uv.x));
                float distanceSq = SegmentDistanceSq(uv, float2(0, 0), float2(0, .91));
                distanceSq = min(distanceSq, SegmentDistanceSq(uv, float2(0, .36), float2(.227, .60)));
                distanceSq = min(distanceSq, SegmentDistanceSq(uv, float2(0, .61), float2(.187, .79)));
                float stroke = 1.0 - smoothstep(.0013, .012, distanceSq);
                return half4(.79, .92, 1.0, stroke * input.opacity);
            }
            ENDHLSL
        }
    }
}
