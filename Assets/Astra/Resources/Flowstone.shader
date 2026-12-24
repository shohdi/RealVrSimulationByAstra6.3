Shader "Vesper/Flowstone"
{
 Properties { _MainTex ("Stone", 2D)="white"{} }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "../Reef/Ripple.cginc"
   sampler2D _MainTex;
   struct Data { float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Vary { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half4 light:COLOR; UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO };
   Vary vert(Data v) {
     Vary o;
     UNITY_SETUP_INSTANCE_ID(v);
     UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.n=UnityObjectToWorldNormal(v.normal);
     o.light=v.color;
     UNITY_TRANSFER_FOG(o,o.pos);
     return o;
   }
   half4 frag(Vary i):SV_Target {
     UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float3 p=i.world;
     half3 n=normalize(i.n);
     half3 w=pow(abs(n),4);
     w/=max(.001,w.x+w.y+w.z);
     float3 q=p*float3(.285,.43,.285);
     half3 stone=tex2D(_MainTex,q.zy).rgb*w.x+tex2D(_MainTex,q.xz).rgb*w.y+tex2D(_MainTex,q.xy).rgb*w.z;
     half pores=tex2D(_MainTex,q.xz*3.7+q.y*.85).r;
     half3 albedo=(stone*.72+stone.bgr*.28)*half3(.8,1,1.14)*(.48+2.65*pores);
     half3 eye=normalize(_WorldSpaceCameraPos-p);
     half rim=1-abs(dot(eye,n));
     half3 light=i.light.rgb*(1.53+.47*abs(dot(n,half3(.73,.3,.57))));
     half3 col=albedo*light;
     half wet=1-smoothstep(.057,.19,pores+stone.g*.28+i.light.a*.44);
     half wash=Caustic(p)*(p.x<0?.19:1);
     half3 gems=p.x<0?half3(1,.4,.13):half3(.1,.78,.94);
     col+=light*rim*rim*(.076+.22*wash);
     col=lerp(col,light*(.1+.34*wash)+gems*rim*rim*(.078+.15*wash),wet);
     col+=gems*.009*saturate(1-i.light.a);
     half4 result=half4(col,1);
     UNITY_APPLY_FOG(i.fogCoord,result);
     return result;
   }
   ENDCG
 }
 }
}
