Shader "Vesper/Quartz" {
 SubShader {
 Tags { "RenderType"="Opaque" }
 Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct data {float4 vertex:POSITION; half4 color:COLOR; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct vary {float4 pos:SV_POSITION; half4 color:COLOR; float3 p:TEXCOORD0; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO};
 vary vert(data v) {
   vary o;
   UNITY_SETUP_INSTANCE_ID(v);
   UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.pos=UnityObjectToClipPos(v.vertex);
   o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
   o.color=v.color*(.64+.34*abs(v.normal.x)+.11*sin(v.vertex.x+_Time.y*1.3));
   UNITY_TRANSFER_FOG(o,o.pos);
   return o;
 }
 half4 frag(vary i):SV_Target {
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   half3 eye=normalize(_WorldSpaceCameraPos-i.p);
   float3 face=normalize(cross(ddx(i.p),ddy(i.p)));
   half rim=1-abs(dot(eye,face));
   half glint=pow(saturate(dot(reflect(-eye,face),half3(-.48,.75,.45))),46);
   half inner=.5+.5*sin(i.p.y*47+sin(i.p.x*17+i.p.z*12)*1.4);
   half3 glow=i.color.rgb*(.59+.24*abs(face.x)+.14*inner*inner+.32*abs(face.y));
   glow+=glint*.86+rim*rim*(.14+.39*i.color.rgb);
   half4 c=half4(glow,1);
   UNITY_APPLY_FOG(i.fogCoord,c);
   return c;
 }
 ENDCG
 }
 }
}
