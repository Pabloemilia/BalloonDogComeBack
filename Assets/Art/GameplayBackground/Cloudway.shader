Shader "BalloonDog/Cloudway"
{
    Properties
    {
        _Deck ("Deck", Color) = (0.59, 0.55, 0.79, 1)
        _Panel ("Alternate panel", Color) = (0.49, 0.52, 0.76, 1)
        _Trim ("Red trim", Color) = (0.96, 0.19, 0.24, 1)
        _Rail ("Red side trim", Color) = (0.68, 0.11, 0.18, 1)
        _Seam ("Panel seams", Color) = (0.27, 0.34, 0.63, 1)
        [HideInInspector] _PreviousTrim ("Previous trim", Color) = (0.96, 0.19, 0.24, 1)
        [HideInInspector] _PreviousRail ("Previous side trim", Color) = (0.68, 0.11, 0.18, 1)
        [HideInInspector] _RailBlendSpan ("Rail blend span", Float) = 0
        _Inlay ("Star inlay", Color) = (0.79, 0.92, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deck, _Panel, _Trim, _Rail, _Seam, _Inlay, _PreviousTrim, _PreviousRail;
                float _RailBlendSpan;
            CBUFFER_END

            struct DeckDepth
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            DeckDepth DeckVertex(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                DeckDepth output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }
        ENDHLSL

        // Make the deck occlude buried machinery in camera depth and normal textures too.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DeckVertex
            #pragma fragment DepthFragment
            float DepthFragment(DeckDepth input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DeckVertex
            #pragma fragment DeckNormals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 DeckNormals(DeckDepth input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * .5 + .5)), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "Cloudway"
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float across : TEXCOORD2;
                half fog : TEXCOORD3;
                float roadPosition : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.across = input.positionOS.x * 2;
                output.roadPosition = input.positionOS.z + 0.5;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            float Stripe(float distance, float radius, float pixelWidth)
            {
                float coverage = saturate(radius / pixelWidth);
                return (1 - smoothstep(max(0, radius - pixelWidth), radius + pixelWidth, distance)) * coverage;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float side = abs(input.across);
                float along = input.positionWS.z;
                float pixelX = max(fwidth(input.across), .001);
                float pixelZ = max(fwidth(along), .008);

                // Eight metres repeat evenly across each 56 m chunk and the 896 m origin shift.
                float cycle = frac(along / 8) * 8;
                float panelDistance = abs(frac(along / 4 + .5) - .5) * 4;
                float odd = smoothstep(4 - pixelZ, 4 + pixelZ, cycle);
                odd = lerp(odd, .5, saturate(pixelZ * .4));
                half3 color = lerp(_Deck.rgb, _Panel.rgb, odd * .60);
                color = lerp(color, _Seam.rgb, side * side * .28);

                float seam = Stripe(panelDistance, .027, pixelZ);
                color = lerp(color, _Seam.rgb, seam * .56);
                float seamHighlight = Stripe(abs(panelDistance - .061), .016, pixelZ);
                color = lerp(color, _Inlay.rgb, seamHighlight * .20);

                float stageBlend = smoothstep(0, max(.001, _RailBlendSpan), input.roadPosition);
                stageBlend = _RailBlendSpan > 0 ? stageBlend : 1;
                half3 trim = lerp(_PreviousTrim.rgb, _Trim.rgb, stageBlend);
                half3 rail = lerp(_PreviousRail.rgb, _Rail.rgb, stageBlend);
                float shoulder = smoothstep(.84 - pixelX, .84 + pixelX, side);
                color = lerp(color, rail, shoulder);
                color = lerp(color, trim, Stripe(abs(side - .85), .013, pixelX) * .85);
                color = lerp(color, _Inlay.rgb, Stripe(abs(side - .973), .008, pixelX) * .48);

                // Small four-point inlays sit in the shoulder, away from the collectible lanes.
                float2 star = abs(float2((side - .914) / .037, (cycle - 2) / .21));
                float outline = sqrt(star.x) + sqrt(star.y);
                float motif = (1 - smoothstep(.8, 1.08, outline)) * (1 - saturate(pixelZ * 3));
                color = lerp(color, _Inlay.rgb, motif * .83);

                half3 normal = normalize(input.normalWS);
                color = lerp(rail * lerp(.43, .78, saturate(normal.y + .5)), color, saturate(normal.y));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                Light sun = GetMainLight(shadowCoord);
                half diffuse = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 lighting = .66 + sun.color * (.34 * diffuse);
                return half4(MixFog(color * lighting, input.fog), 1);
            }
            ENDHLSL
        }
    }
}

