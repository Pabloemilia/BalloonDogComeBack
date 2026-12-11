Shader "BalloonDog/Legendary Rotor Particles"
{
    Properties { _Aurora ("Northern Light Palette", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+5" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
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
                float3 birthOS : POSITION;
                float2 corner : TEXCOORD0;
                float2 settings : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 corner : TEXCOORD0;
                half4 glow : TEXCOORD1;
                half center : TEXCOORD2;
                half frost : TEXCOORD3;
            };

            float2 RotatePlane(float2 value, float heading)
            {
                float s, c;
                sincos(heading, s, c);
                return float2(c * value.x + s * value.y, c * value.y - s * value.x);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float seed = input.settings.x;
                float kind = input.settings.y;
                half coreSpark = step(.5h, kind);
                half frost = step(2.5h, kind);
                half center = step(1.5h, kind) - frost;
                float age = frac(_Time.y * (1.33 + seed * .49) + seed);
                float3 position = input.birthOS;
                float2 tangentOS = float2(0, 0);
                if (frost > .5h)
                {
                    age = frac(_Time.y * (.71 + seed * .2) + seed);
                    position.xz = RotatePlane(position.xz, -age * (.34 + seed * .52));
                    position.xz += normalize(position.xz) * age * .25;
                    position.y -= age * (.98 + seed * .43);
                    tangentOS = float2(-position.z, position.x) * .19;
                }
                else if (kind < 1.5)
                {
                    float lag = lerp(1.62, .56, coreSpark) * lerp(1.0, .69, _Aurora);
                    float2 outward = normalize(position.xz);
                    float travel = age * lerp(.48, .19, coreSpark) * (.6 + .55 * seed);
                    position.xz = RotatePlane(position.xz + outward * travel, -age * lag);
                    position.y += age * lerp(.52, .82, _Aurora) * (.48 + .46 * seed) - age * age * .33;
                    tangentOS = float2(-position.z, position.x);
                }

                float3 view = TransformWorldToView(TransformObjectToWorld(position));
                float3 direction = TransformWorldToView(
                    TransformObjectToWorld(position + float3(tangentOS.x, .05, tangentOS.y))) - view;
                float2 along = normalize(direction.xy + float2(.001, .001));
                float2 across = float2(-along.y, along.x);
                half pulse = .55h + .45h * sin(_Time.y * 4.0 + seed * 11.0);
                float radius = (.052 + seed * .048) * lerp(1.0, .68, _Aurora) * (1.0 - age * .46);
                float length = radius * lerp(2.70, 1.55, _Aurora) * lerp(1.0, .78, coreSpark);
                radius *= lerp(1.0, 1.35, frost);
                length = lerp(length, radius, frost);
                float2 offset = along * (input.corner.x * length) + across * (input.corner.y * radius);
                view.xy += lerp(offset, input.corner * lerp(.26, .22, _Aurora) * (.88 + .12 * pulse), center);
                view.z += lerp(.025, .08, center);
                output.positionCS = mul(UNITY_MATRIX_P, float4(view, 1.0));

                half warm = smoothstep(.27h, .84h, seed) * (1.0h - age * .65h);
                half3 embers = lerp(half3(1.0h,.018h,.042h), half3(1.0h,.48h,.13h), warm);
                half hue = .5h + .5h * sin(_Time.y * 1.8 + seed * 13.0);
                half3 aurora = lerp(lerp(half3(.13h,1.0h,.45h), half3(.13h,.94h,.86h), saturate(hue * 2.0h)),
                    half3(.30h,.62h,1.0h), smoothstep(.47h,1.0h,hue));
                half life = smoothstep(0.0, .09, age) * (1.0 - smoothstep(.43, 1.0, age));
                half power = lerp(life * (.72h + seed * .24h), .30h + .36h * pulse, center);
                output.glow = half4(lerp(embers, aurora, _Aurora), power);
                output.corner = input.corner;
                output.center = center;
                output.frost = frost;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half2 uv = input.corner;
                half outer = 1.0h - smoothstep(.03h, 1.0h, dot(uv, uv));
                half spark = 1.0h - smoothstep(.025h, .46h, abs(uv.x) + abs(uv.y) * 1.2h);
                half flame = outer * outer * .37h + spark * .79h;
                if (input.frost > .5h)
                {
                    half axes = 1.0h - smoothstep(.015h, .13h, min(abs(uv.x), abs(uv.y)));
                    half star = axes * (1.0h - smoothstep(.12h, .80h, max(abs(uv.x), abs(uv.y))));
                    flame = outer * outer * .30h + star * .92h;
                }
                half halo = outer * outer * outer * .72h;
                return half4(input.glow.rgb * input.glow.a * lerp(flame, halo, input.center), 0.0h);
            }
            ENDHLSL
        }
    }
}
