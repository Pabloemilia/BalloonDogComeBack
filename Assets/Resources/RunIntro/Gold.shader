Shader "BalloonDog/RunIntro/Gold"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Varyings { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float stamp : TEXCOORD1; };
            Varyings Vertex(float4 pos : POSITION, float3 n : NORMAL, float4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                o.normal = TransformWorldToViewDir(TransformObjectToWorldNormal(n));
                o.stamp = color.r;
                return o;
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                if (i.stamp > .5) return half4(.58,.12,.002,1);
                float3 n = normalize(i.normal);
                float3 r = reflect(float3(0,0,-1),n);
                float rim = pow(1-saturate(n.z),3);
                float3 col = lerp(float3(.78,.245,.012),float3(1,.88,.19),saturate(.56+.42*n.y-.11*n.x));
                col = lerp(col,float3(1,.49,.012),.6*exp(-16*(r.y+.32)*(r.y+.32)));
                float s = pow(saturate(dot(r, normalize(float3(-.41,.68,.61)))),17)
                        + .87*pow(saturate(dot(r,normalize(float3(.75,.35,.51)))),20)
                        + .42*pow(saturate(dot(r,normalize(float3(.26,-.87,.42)))),23);
                col = lerp(col,float3(1,1,.91),saturate(1.5*s+.68*rim));
                return half4(SRGBToLinear(col),1);
            }
            ENDHLSL
        }
    }
}
