Shader "Vesper/Cataract" {
 Properties { _Flow ("Flow",2D)="gray"{} }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _Flow;
   struct data {float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct vary {float4 pos:SV_POSITION; half seed:COLOR; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO};
   vary vert(data v) {
    vary o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    v.vertex.z+=sin(v.vertex.x*4.7+v.uv.y*33-_Time.y*6)*.22*v.uv.y;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.seed=v.color.r;
    o.uv=v.uv;
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   half4 frag(vary i):SV_Target {
    float x=i.uv.x,y=i.uv.y;
    float2 p=float2(x*.047,y*.92-_Time.y*.31);
    half4 a=tex2D(_Flow,p);
    half4 b=tex2D(_Flow,p*float2(3.4,1.28)+float2(a.r*.045,-_Time.y*.08));
    half streak=tex2D(_Flow,float2(x*.28,y*.04+a.g*.03)).g;
    half wave=tex2D(_Flow,float2(x*.022+.009*a.r,y*.07)).r;
    half folds=tex2D(_Flow,float2(x*.017,y*2.1-_Time.y*.72)).a;
    half foam=(a.a-.5)*.85+(b.g-.5)*.43+(i.seed-.5)*.63+(streak-.5)*.39+(wave-.5)*.49;
    half white=smoothstep(.04,.67,foam+.72*y);
    half3 water=lerp(half3(.017,.164,.175),half3(.8,.92,.95),white);
    water*=.33+b.b*.27+streak*.17+wave*.39+folds*.19;
    water=lerp(water,half3(.06,.32,.34),.70*(1-smoothstep(.02,.22,y)));
    water=lerp(water,half3(.6,.79,.82),smoothstep(.7,.97,y)*(.2+folds*.65));
    half4 c=half4(water,1);
    UNITY_APPLY_FOG(i.fogCoord,c);
    return c;
   }
   ENDCG
  }
 }
}
