Shader "BalloonDog/ScarletAir" {
 Properties { _Pearl("Pearl", Float) = 0 }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 view:TEXCOORD1; };
 V vert(appdata_base a){
 V o;
 o.pos=UnityObjectToClipPos(a.vertex);
 o.n=UnityObjectToWorldNormal(a.normal);
 o.view=WorldSpaceViewDir(a.vertex);
 return o;
 }
 float _Pearl;
 half4 frag(V i):SV_Target{
 if (_Pearl>.5) return half4(1,.98,.94,1);
 float3 n=normalize(i.n),v=normalize(i.view);
 float3 l=normalize(float3(-.55,.8,-.45));
 float d=saturate(.58+.55*dot(l,n));
 float edge=pow(1-saturate(dot(v,n)),3);
 float shine=saturate(dot(n,normalize(v+l)));
 float3 c=lerp(float3(.32,.002,.018),float3(1,.018,.027),d);
 c+=float3(.55,.14,.12)*edge+float3(.24,.08,.06)*pow(shine,14)+.92*smoothstep(.974,.994,shine);
 #ifdef UNITY_COLORSPACE_GAMMA
 c=LinearToGammaSpace(c);
 #endif
 return half4(c,1);
 }
 ENDCG
 }
 }
}
