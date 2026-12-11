Shader "BalloonDog/Ninetail Petal and Lantern Glow"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Mode ("Surface", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Mode;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                half3 normalOS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.positionOS = input.positionOS;
                output.normalOS = input.normalOS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalOS);
                half facing = saturate(dot(normal, half3(-.39h, .80h, .45h)));
                half gleam = pow(facing, 10.0h);
                float radius = length(input.positionOS.xz);
                half3 color;
                if (_Mode < .5)
                {
                    float travel = frac(_Time.y * .34 - radius * .62);
                    half ripple = smoothstep(.58, .99, 1.0 - abs(travel * 2.0 - 1.0));
                    color = _Tint.rgb * (.60h + .34h * facing + .19h * ripple);
                    color += half3(1.0h, .53h, .70h) * gleam * .24h;
                }
                else if (_Mode < 1.5)
                {
                    half pulse = .94h + .06h * sin(_Time.y * 2.0);
                    color = (_Tint.rgb * (.76h + facing * .42h) + half3(.18h,.39h,.38h) * gleam) * pulse;
                }
                else
                {
                    half pulse = .93h + .07h * sin(_Time.y * 2.2);
                    if (_Mode < 2.5)
                    {
                        half weave = .5h + .5h * sin(input.positionOS.y * 250.0);
                        half belly = saturate(1.0h - abs(normal.y));
                        color = (_Tint.rgb * (.71h + belly * .42h + weave * .06h)
                            + half3(.32h,.122h,.025h) * facing) * pulse;
                    }
                    else
                    {
                        color = _Tint.rgb * (1.03h + .09h * facing) * pulse;
                    }
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
