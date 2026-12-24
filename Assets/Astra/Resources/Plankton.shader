Shader "Vesper/Plankton"
{
 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
 Pass {
   ZWrite Off Cull Off Blend SrcAlpha One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float _DiveSurface;
   struct In { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 mask:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   Out vert(In v){
    Out o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 center=unity_ObjectToWorld._m03_m13_m23;
    float t=_Time.y;
    float3 drift=float3(.18*sin(t*.51+v.vertex.y),t*(.024+.047*v.mask.y),.14*t);
    float3 delta=(frac((v.vertex.xyz+drift-center)/16+.5)-.5)*16;
    float d=length(delta);
    float3 p=delta+center;
    float3 eye=mul(UNITY_MATRIX_V,float4(p,1)).xyz;
    o.uv=v.uv*2-1;
    eye.xy+=o.uv*(.002+.018*v.mask.r*v.mask.r);
    o.pos=mul(UNITY_MATRIX_P,float4(eye,1));
    half intensity=(1-smoothstep(5,8,d))*smoothstep(.4,1.2,d)*smoothstep(.03,.55,_DiveSurface-p.y);
    o.tint=half4(.42+.49*v.mask.x,.87,1,intensity*(.36+.29*sin(v.mask.a*18+t)));
    return o;
   }
   half4 frag(Out i):SV_Target {
    half r=saturate(1-dot(i.uv,i.uv));
    return half4(i.tint.rgb,i.tint.a*r*r);
   }
   ENDCG
 }
 }
}
