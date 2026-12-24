Shader "Vesper/Flecks"
{
 SubShader {
 Tags {"Queue"="Transparent+6" "RenderType"="Transparent"}
 Pass {
   ZWrite Off Cull Off Blend SrcAlpha One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct Data { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Vary { float4 pos:SV_POSITION; half2 uv:TEXCOORD0; half4 glow:COLOR; half large:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
   Vary vert(Data v){
     Vary o;
     UNITY_SETUP_INSTANCE_ID(v);
     UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.large=step(.18,v.color.a);
     float3 p=v.vertex.xyz;
     float t=p.x*11.1+p.y*3.5+p.z*.1+_Time.y*.72;
     p+=float3(.11*cos(t),.18*sin(t),.11*sin(.71*t))*(1-o.large);
     float3 eye=mul(UNITY_MATRIX_MV,float4(p,1)).xyz;
     o.uv=v.uv*2-1;
     eye.xy+=o.uv*v.color.a*(1+.68*o.large);
     o.pos=mul(UNITY_MATRIX_P,float4(eye,1));
     half a=smoothstep(.24,1.1,-eye.z)*(1-smoothstep(22,53,-eye.z));
     o.glow=half4(v.color.rgb,a*(.78+.21*sin(t*2.62)));
     return o;
   }
   half4 frag(Vary i):SV_Target {
     half r=dot(i.uv,i.uv);
     half halo=saturate(1-r);
     half core=exp2(-72*r);
     return half4(i.glow.rgb+.32*core,i.glow.a*(halo*halo*.156+core*(1-i.large)));
   }
   ENDCG
 }
 }
}
