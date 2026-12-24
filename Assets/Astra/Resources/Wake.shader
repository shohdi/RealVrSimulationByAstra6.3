Shader "Vesper/Wake" {
 SubShader {
  Tags {"Queue"="Transparent-16" "RenderType"="Transparent"}
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct V { float4 vertex:POSITION; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct F { float4 pos:SV_POSITION; half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   F vert(V v) {
     F o;
     UNITY_SETUP_INSTANCE_ID(v);
     UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.pos=UnityObjectToClipPos(v.vertex);
     o.color=v.color;
     return o;
   }
   half4 frag(F i):SV_Target { return i.color; }
   ENDCG
  }
 }
}
