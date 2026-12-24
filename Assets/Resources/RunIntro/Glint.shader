Shader "BalloonDog/RunIntro/Glint"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; };
            Varyings Vertex(float4 pos : POSITION, half4 color : COLOR)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(pos.xyz);
                o.color=color;
                return o;
            }
            half4 Fragment(Varyings i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
