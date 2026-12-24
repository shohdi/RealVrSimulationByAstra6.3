Shader "Vesper/Spindrift" {
 Properties { _Flow ("Flow",2D)="gray"{} }
 SubShader {
  Tags {"RenderType"="Transparent" "Queue"="Transparent"}
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _Flow;
   struct data {float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half2 phase:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
   vary vert(data v) {
    vary o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float f=frac(_Time.y*.14+v.color.g);
    v.vertex.y+=f*6;
    v.vertex.z-=f*7;
    o.uv=v.uv-.5;
    float3 p=UnityObjectToViewPos(v.vertex);
    p.xy+=o.uv*v.color.r*16*(.72+f);
    o.pos=mul(UNITY_MATRIX_P,float4(p,1));
    o.phase=half2(v.color.g,sin(f*3.14159)*smoothstep(0,4,-p.z));
    return o;
   }
   half4 frag(vary i):SV_Target {
    half cloud=tex2D(_Flow,i.uv*.47+float2(i.phase.x,-_Time.y*.035)).a;
    half opacity=saturate(1-4*dot(i.uv,i.uv));
    return half4(.77,.91,1,opacity*opacity*i.phase.y*cloud*.89);
   }
   ENDCG
  }
 }
}
