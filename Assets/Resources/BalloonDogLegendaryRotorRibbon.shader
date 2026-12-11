Shader "BalloonDog/Legendary Rotor Ribbon"
{
    Properties { _Aurora ("Northern Light Palette", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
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

            CBUFFER_START(UnityPerMaterial)
                float _Aurora;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 settings : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 settings : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 position = input.positionOS;
                if (input.settings.y > 3.5)
                {
                    float t = input.uv.x;
                    float fold = sin(input.settings.x * 13.0 + t * 8.8 - _Time.y * 3.7);
                    float crossFold = cos(input.settings.x * 9.0 + t * 5.8 - _Time.y * 2.85);
                    position.xz += float2(fold, crossFold) * t * .14;
                }
                else if (input.settings.y > 2.5)
                {
                    float crest = sin(input.uv.x * 15.0 - _Time.y * 8.0 + input.settings.x * 6.28);
                    position.y += crest * .058 * input.uv.y * sin(input.uv.x * 3.14159);
                }
                output.positionCS = TransformObjectToHClip(position);
                output.uv = input.uv;
                output.settings = input.settings;
                return output;
            }

            half3 NorthernPalette(float wave)
            {
                half3 green = half3(.12h, 1.0h, .43h);
                half3 cyan = half3(.11h, .91h, .88h);
                half3 blue = half3(.22h, .53h, 1.0h);
                return lerp(lerp(green, cyan, smoothstep(0.0h, .52h, wave)),
                    blue, smoothstep(.48h, 1.0h, wave));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = input.uv.x;
                float lane = input.settings.x;
                half edge = 1.0h - abs(input.uv.y * 2.0h - 1.0h);
                half taper = smoothstep(0.0h, .18h, t) * (1.0h - smoothstep(.73h, 1.0h, t));
                float wave = .5 + .5 * sin(6.28318 * (t * 1.23 + lane - _Time.y * .27));
                if (input.settings.y > 3.5)
                {
                    half fall = 1.0h - smoothstep(.39h, 1.0h, t);
                    half veil = smoothstep(0.0h, .10h, t) * fall;
                    half fold = .53h + .47h * sin(t * 25.0 + lane * 11.0 - _Time.y * 5.1);
                    half seam = 1.0h - smoothstep(.008h, .15h, abs(input.uv.y - .43h));
                    half3 hue = lerp(NorthernPalette(wave), half3(.27h, .59h, 1.0h), .58h + t * .20h);
                    half amount = edge * veil * (.20h + .37h * seam) * (.65h + .35h * fold);
                    return half4(hue * amount, amount * .08h);
                }
                if (input.settings.y > 2.5)
                {
                    half wick = 1.0h - smoothstep(.02h, .43h, abs(input.uv.y - .42h));
                    half flame = .55h + .45h * sin(t * 23.0 - _Time.y * 6.0 + lane * 7.0);
                    half3 scarlet = half3(1.0h, .025h, .058h);
                    half3 ember = half3(1.0h, .42h, .12h);
                    half strength = taper * edge * (.22h + .64h * pow(wick, 2.0h)) * (.63h + .37h * flame);
                    return half4(lerp(scarlet, ember, wick * flame * .73h) * strength, 0.0h);
                }
                if (input.settings.y > 1.8)
                {
                    float crossBand = input.uv.y + .055 * sin(t * 26.0 - _Time.y * 2.4 + lane * 6.28);
                    half smoke = smoothstep(.02, .30, crossBand) * (1.0h - smoothstep(.58, .99, crossBand));
                    half rim = 1.0h - smoothstep(.025, .135, abs(crossBand - .78));
                    half filaments = .54h + .46h * sin(t * 39.0 + lane * 6.28 - _Time.y * 3.1);
                    if (_Aurora > .5)
                    {
                        half opacity = taper * (.22h * smoke + .32h * rim) * (.64h + filaments * .36h);
                        return half4(NorthernPalette(wave) * opacity, opacity * .12h);
                    }

                    half black = smoke * taper * (.65h + filaments * .18h);
                    half ember = taper * (rim * (.38h + .34h * wave) + smoke * filaments * .10h);
                    half3 scarlet = lerp(half3(.84h,.007h,.030h), half3(1.0h,.16h,.082h), wave);
                    return half4(scarlet * ember, black);
                }

                half3 color;
                half intensity;
                if (_Aurora > .5)
                {
                    color = NorthernPalette(wave);
                    half folds = .57h + .43h * sin(t * 45.0 + lane * 11.0 - _Time.y * 3.0);
                    intensity = .27h + folds * .20h;
                }
                else
                {
                    half spark = step(1.2h, input.settings.y);
                    half hot = smoothstep(.65h,1.0h,wave);
                    color = lerp(half3(1.0h,.025h,.085h),half3(1.0h,.45h,.11h),hot * (.25h + .68h * spark));
                    intensity = (.28h + hot * .35h) * lerp(1.0h, .37h + hot * .63h, spark);
                }
                return half4(color * (edge * edge * taper * intensity * input.settings.y), 0.0h);
            }
            ENDHLSL
        }
    }
}
