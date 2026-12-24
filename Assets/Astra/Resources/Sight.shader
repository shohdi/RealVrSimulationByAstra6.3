Shader "Vesper/Sight" {
 Properties { [PerRendererData] _MainTex ("Font", 2D)="white"{} }
 SubShader {
  Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
  Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   half4 _TextureSampleAdd;
   struct V { float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct F { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
   F vert(V v) {
    F o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.color=v.color; o.uv=v.uv;
    return o;
   }
   half4 frag(F i):SV_Target {
    return (tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.color;
   }
   ENDCG
  }
 }
}
