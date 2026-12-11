Shader "BalloonDog/Arlecchino Falling Ember"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+8" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                half2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half2 corner : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.corner = input.uv * 2.0h - 1.0h;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half2 p = input.corner;
                half r = dot(p, p);
                half body = 1.0h - smoothstep(.16h, .97h, r);
                half diamond = abs(p.x + p.y * .21h) * 1.40h + abs(p.y) * .75h;
                half coal = 1.0h - smoothstep(.19h, .65h, diamond);
                half hot = 1.0h - smoothstep(.05h, .44h, diamond);
                half3 glow = input.color.rgb * (hot * .81h + body * .10h);
                half darkness = body * .58h + coal * .23h;
                return half4(glow, darkness) * input.color.a;
            }
            ENDHLSL
        }
    }
}
