Shader "Vesper/Other Sky"
{
 Properties { _MainTex("Sky panorama",2D)="white"{} _Dust("Swirls",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Dust;
 struct app {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct SkyVary {float4 pos:SV_POSITION; float3 ray:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
 SkyVary vert(app v) {
   SkyVary o;
   UNITY_SETUP_INSTANCE_ID(v);
   UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.pos=UnityObjectToClipPos(v.vertex);
   o.ray=v.vertex.xyz;
   return o;
 }
 half4 frag(SkyVary i):SV_Target {
   float3 d=normalize(i.ray);
   float2 uv=float2(.49-atan2(d.x,d.z)*.159155,.5+asin(d.y)*.31831);
   half3 sky=tex2D(_MainTex,uv).rgb*half3(.82,1.08,1.09);
   float3 axis=normalize(float3(.41,.54,1));
   float3 right=normalize(cross(float3(0,1,0),axis));
   float3 up=cross(axis,right);
   float2 p=float2(dot(d,right),dot(d,up))/.159;
   p=mul(float2x2(.925,.38,-.38,.925),p);
   float r=length(p);
   float ring=length(p*float2(1,4.6));
   float near=step(.5,dot(d,axis));
   half atmosphere=(1-smoothstep(.28,.97,sky.r)*.82)*near;
   float3 n=float3(p,sqrt(saturate(1-r*r)));
   half swirls=tex2D(_Dust,n.xy*.45+float2(.58,.44)).r;
   float band=n.y+.12*swirls;
   half striae=sin(56*band)*.058+sin(118*band)*.034+sin(22*band)*.108;
   half lit=saturate(dot(n,float3(-.85,.45,.31)));
   half3 planet=lerp(half3(.84,.32,.16),half3(1,.87,.7),saturate(.34+striae+swirls*2.2))*lit;
   half haze=pow(saturate(r),5)*.24;
   sky=lerp(sky,sky*.59+planet+half3(.21,.54,.62)*haze,atmosphere*(1-smoothstep(.993,1.005,r)));
   half density=smoothstep(1.18,1.34,ring)*(1-smoothstep(2.03,2.1,ring))*
       (.49+.11*sin(101*ring)+.15*sin(41*ring))*(1-.82*smoothstep(1.71,1.73,ring)*(1-smoothstep(1.77,1.78,ring)));
   sky=lerp(sky,half3(1,.84,.67),density*atmosphere*max(step(1,r),step(p.y,0)));
   sky=lerp(half3(.49,.67,.77),sky,smoothstep(-.15,.14,d.y));
   return half4(sky,1);
 }
 ENDCG
 }
 }
}
