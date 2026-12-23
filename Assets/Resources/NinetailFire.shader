Shader "BalloonDog/Ninetail Fire"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Flow;
            CBUFFER_END
            struct Input { float3 anchor : POSITION; float4 data : TEXCOORD0; };
            struct Output { float4 pos : SV_POSITION; half4 uv : TEXCOORD0; };
            Output Vert(Input i)
            {
                Output o;
                float y = i.data.y, seed = i.data.w;
                float t = _Flow.z * (7.2 + .85 * sin(seed)) + seed;
                float size = i.data.z * length(TransformObjectToWorldDir(float3(0,1,0),false));
                float3 world = TransformObjectToWorld(i.anchor);
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 wind = float3(_Flow.x,0,_Flow.y);
                if (y > 1.5)
                {
                    float age = frac(_Flow.z * .87 + seed * .73);
                    float life = saturate(1 - abs(age * 4 - 1));
                    float2 corner = float2(i.data.x,(y-2.5)*2);
                    world += size * (float3(0,.76 + age * 2.35,0) + wind * (.55 + age * 2)
                        + right * (.24 * sin(seed + age * 7) + corner.x * .063 * life)
                        + float3(0,corner.y * .105 * life,0));
                    o.uv = half4(corner,life,1);
                }
                else
                {
                    float wave = sin(t - y*6.4);
                    float flicker = sin(t * 1.83 - y * 9.0 + seed);
                    float sway = (.18 * wave + .074 * flicker) * y;
                    float rise = y * (1.24 + .12 * sin(t) + .07 * sin(t*1.7 + seed));
                    world += size * (float3(0,rise,0) + wind*y*y + right*(sway + i.data.x*.53));
                    o.uv = half4(i.data.x,y,.055*wave + .042*flicker,0);
                }
                o.pos = TransformWorldToHClip(world);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half x = i.uv.x, y = i.uv.y;
                if (i.uv.w > .5h)
                {
                    half a = saturate(1-dot(i.uv.xy,i.uv.xy))*i.uv.z;
                    return half4(half3(.62h,1,1)*a,a);
                }
                half radius = (1-y) * (.72h + i.uv.z) * smoothstep(0,.24h,y);
                half d = radius - abs(x);
                half tongue = .13h - abs(x + .38h - .23h*y) - 1.45h*abs(y-.38h-i.uv.z);
                d = max(d,tongue);
                half body = smoothstep(-.09h,.055h,d) * smoothstep(0,.09h,y) * saturate((1-y)*9);
                half core = smoothstep(.04h,.35h,d-.22h*y);
                half halo = saturate(1-x*x-2.4h*(y-.38h)*(y-.38h));
                halo *= halo * smoothstep(0,.24h,y);
                half3 color = lerp(half3(.008h,.78h,1),half3(.85h,1,1),core);
                return half4(color * body + half3(.0h,.34h,.47h)*halo, body);
            }
            ENDHLSL
        }
    }
}

