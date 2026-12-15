Shader "BalloonDog/Screen Cloud Skybox"
{
    Properties
    {
        _MainTex ("Cloud Background", 2D) = "white" {}
        _Sharpness ("Cloud Sharpness", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half _Sharpness;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 screenPosition : TEXCOORD0;
            };

            Varyings vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.screenPosition = ComputeScreenPos(output.position);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.screenPosition.xy / input.screenPosition.w;
                // Cover the viewport without stretching the supplied portrait art.
                // Portrait screens crop the sides; wide screens crop top and bottom.
                float viewportAspect = _ScreenParams.x / _ScreenParams.y;
                float imageAspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float2 crop = float2(min(1.0, viewportAspect / imageAspect),
                                     min(1.0, imageAspect / viewportAspect));
                uv = (uv - 0.5) * crop + 0.5;
                // Sharpen the cloud detail at the texture's scale and limit ringing at bright edges.
                float2 radius = max(_MainTex_TexelSize.xy * 6.5, fwidth(uv));
                half3 center = tex2D(_MainTex, uv).rgb;
                half3 left = tex2D(_MainTex, uv - float2(radius.x, 0)).rgb;
                half3 right = tex2D(_MainTex, uv + float2(radius.x, 0)).rgb;
                half3 bottom = tex2D(_MainTex, uv - float2(0, radius.y)).rgb;
                half3 top = tex2D(_MainTex, uv + float2(0, radius.y)).rgb;
                half3 average = (left + right + bottom + top) * 0.25;
                half3 lowest = min(center, min(min(left, right), min(bottom, top)));
                half3 highest = max(center, max(max(left, right), max(bottom, top)));
                return half4(clamp(center + (center - average) * _Sharpness, lowest, highest), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
