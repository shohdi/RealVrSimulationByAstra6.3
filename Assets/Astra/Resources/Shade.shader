Shader "Vesper/Shade" {
 SubShader {
  Tags {"Queue"="Transparent-30" "RenderType"="Transparent"}
  ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
  Offset -1,-1
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct V {float4 vertex:POSITION; half4 shade:COLOR; half2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct F {float4 pos:SV_POSITION; half4 shade:COLOR; half2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
   F vert(V v) {
    F o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.shade=v.shade; o.uv=v.uv;
    return o;
   }
   half4 frag(F i):SV_Target {
    half r=saturate(1-dot(i.uv,i.uv));
    return half4(i.shade.rgb*.12,i.shade.a*r*r);
   }
   ENDCG
  }
 }
}
