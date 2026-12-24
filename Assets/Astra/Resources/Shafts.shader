Shader "Vesper/Shafts"
{
 SubShader {
 Tags { "Queue"="Transparent+8" "RenderType"="Transparent" }
 Pass {
   ZWrite Off Cull Off Blend SrcAlpha One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float _DiveSurface;
   struct In { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 mask:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Out { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; float3 ray:TEXCOORD1; half fade:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   Out vert(In v){
    Out o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 center=unity_ObjectToWorld._m03_m13_m23;
    float2 offset=(frac((v.vertex.xz-center.xz)/64+.5)-.5)*64;
    float3 ray=float3(.48,-1,-.38)*v.uv.y*28;
    float3 p=float3(center.x+offset.x,_DiveSurface-.03,center.z+offset.y)+ray;
    float a=v.mask.z*3.14;
    p.xz+=float2(cos(a),sin(a))*v.uv.x*(1+.49*v.uv.y);
    o.ray=p-center;
    o.pos=UnityWorldToClipPos(p);
    o.uv=float3(sign(v.uv.x),v.uv.y,v.mask.x);
    o.fade=(1-smoothstep(22,32,length(offset)))*(.022+.061*v.mask.y);
    return o;
   }
   half4 frag(Out i):SV_Target {
    float f=i.uv.x;
    float d=length(i.ray);
    float k=f+sin(_Time.y*.27+i.uv.z*62)*.11;
    half strength=saturate(1-abs(k));
    strength*=strength*(.76+.18*sin(29*k+i.uv.z*11)+.12*sin(106*k));
    strength*=smoothstep(.2,5,d)*(1-smoothstep(13,38,d))*(1-smoothstep(0,.8,i.uv.y));
    return half4(.44,.9,1,strength*i.fade);
   }
   ENDCG
 }
 }
}
