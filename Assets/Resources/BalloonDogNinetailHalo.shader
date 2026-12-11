Shader "BalloonDog/Ninetail Turquoise and Lantern Halo"
{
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
                half lantern = step(2.5h, input.settings.y);
                half orb = 1.0h - step(.5h, input.settings.y);
                half pulse = .91h + .09h * sin(_Time.y * 2.1 + input.settings.y * 1.17);
                float3 viewPosition = TransformWorldToView(TransformObjectToWorld(input.centerOS));
                viewPosition.xy += input.corner * input.settings.x * pulse;
                viewPosition.z += .052;
                output.positionCS = mul(UNITY_MATRIX_P, float4(viewPosition, 1.0));
                half3 color = lerp(half3(.16h,.90h,.86h), half3(1.0h,.35h,.11h), lantern);
                output.glow = half4(color, (.20h + orb * .21h + lantern * .17h) * pulse);
                output.corner = input.corner;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half falloff = 1.0h - smoothstep(.035h, 1.0h, dot(input.corner, input.corner));
                return half4(input.glow.rgb, falloff * falloff * input.glow.a);
            }
            ENDHLSL
        }
    }
}
