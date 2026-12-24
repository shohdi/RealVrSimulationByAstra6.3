Shader "Vesper/Tide" {
 Properties { _Flow ("Flow",2D)="gray"{} _Sky ("Reflection",2D)="white"{} }
 SubShader {
  Tags {"RenderType"="Transparent" "Queue"="Transparent-20"}
  Pass {
   Cull Off ZWrite On Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _Flow,_Sky;
   struct data { float4 vertex:POSITION; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct vary { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half4 mask:COLOR; UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO };
   vary vert(data v){
    vary o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.p=v.vertex.xyz;
    o.mask=v.color;
    o.pos=UnityObjectToClipPos(v.vertex);
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   half4 frag(vary i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float t=_Time.y;
    float2 p=i.p.xz;
    float2 drift=float2(.07,t*.83);
    half4 a=tex2D(_Flow,(p+drift)*float2(.14,.079));
    half4 b=tex2D(_Flow,(p.yx+float2(t*.43,-t*.23))*.075);
    half2 grad=(a.ba+b.ag-1.0)*half2(.26,.42);
    float3 n=normalize(float3(grad.x,1,grad.y));
    float3 eye=normalize(_WorldSpaceCameraPos-i.p);
    if(_WorldSpaceCameraPos.y<i.p.y-.038){
     // The illuminated cone overhead narrows to Snell's window. At a
     // shallower angle the interface mirrors the turquoise water below.
     float3 up=-eye;
     half vertical=dot(up,n);
     half window=smoothstep(.609,.716,vertical);
     half flash=saturate(dot(up,normalize(float3(-.37,.88,.28)))+grad.x*.17);
     half3 cyan=lerp(half3(.008,.102,.136),half3(.069,.392,.423),saturate(a.b+b.g-.59));
     half3 skylight=lerp(half3(.14,.51,.59),half3(.52,.94,.95),saturate(n.y-.25+grad.y*3));
     half3 underside=lerp(cyan,skylight,window*.84)+half3(1,.91,.67)*(pow(flash,88)+pow(flash,15)*.22);
     half4 color=half4(underside,1);
     UNITY_APPLY_FOG(i.fogCoord,color);
     return color;
    }
    float3 refl=reflect(-eye,n);
    half3 sky=tex2D(_Sky,float2(.49-atan2(refl.x,refl.z)*.159155,.5+asin(saturate(refl.y))*.3183)).rgb;
    half fres=pow(1-saturate(dot(eye,n)),4);
    half3 c=lerp(half3(.037,.33,.298),half3(.006,.114,.179),i.mask.r);
    half trees=saturate(.83-refl.y*3.7)*saturate((p.y+145)*.038);
    sky=lerp(sky,half3(.026,.117,.098),trees*.86);
    c=lerp(c,sky, .12+fres*.69);
    half shore=saturate((.32-i.mask.r)*6);
    half foam=smoothstep(.58,.81,a.a*.65+b.g*.35+.18*shore+.21*i.mask.g)*(shore+i.mask.g);
    half sun=pow(saturate(dot(refl,normalize(float3(-.49,.74,.47)))),170);
    c+=sun*half3(1,.94,.68)*2.8;
    c=lerp(c,half3(.82,.94,1),saturate(foam));
    half range=length(_WorldSpaceCameraPos-i.p);
    half alpha=lerp(.23,.93,saturate(fres*1.48+.24*i.mask.r+.75*smoothstep(6,32,range)));
    half4 final=half4(c,saturate(alpha+foam+.75*sun));
    UNITY_APPLY_FOG(i.fogCoord,final);
    return final;
   }
   ENDCG
  }
 }
}
