Shader "Vesper/Highlands"
{
 Properties {
  _Grass ("Meadow",2D)="white"{}
  _Soil ("Soil",2D)="white"{}
  _Rock ("Rock",2D)="white"{}
  _Alpine ("Alpine",2D)="white"{}
  _Sand ("Sand",2D)="white"{}
  _Stone ("Cave",Float)=0
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   Tags {"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"
   #include "../Reef/Ripple.cginc"
   sampler2D _Grass, _Rock, _Alpine, _Soil, _Sand, _AstraCanopy;
   float _Stone;
   struct inputData {
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct varyings {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    half3 normal:TEXCOORD1;
    half4 mask:COLOR;
    SHADOW_COORDS(2)
    UNITY_FOG_COORDS(3)
    UNITY_VERTEX_OUTPUT_STEREO
   };
   varyings vert(inputData v) {
    varyings o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(varyings,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.mask=v.color;
    TRANSFER_SHADOW(o)
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   half4 frag(varyings i, half facing:VFACE):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.world;
    half3 n=normalize(i.normal)*(facing>0?1:-1);
    half3 w=pow(abs(n),4);
    w/=max(.001,dot(w,half3(1,1,1)));
    half3 rock=tex2D(_Rock,p.zy*.138).rgb*w.x+tex2D(_Rock,p.xz*.138).rgb*w.y+tex2D(_Rock,p.xy*.138).rgb*w.z;
    half3 alpine=tex2D(_Alpine,p.xz*.033 + p.y*.011).rgb;
    half pattern=tex2D(_Soil,p.xz*.043).r;
    half3 base=rock*(.44+alpine*3.5)*half3(.63,.85,1.11);
    if(_Stone<.5) {
     half3 grass=tex2D(_Grass,p.xz*.41).rgb*half3(.84,1.28,.68);
     half3 soil=tex2D(_Soil,p.xz*.33).rgb;
     half3 sand=tex2D(_Sand,p.xz*.26).rgb;
     half3 land=lerp(grass,soil*.82,saturate(.78-i.mask.b+pattern*.8));
     land*=lerp(half3(.24,.41,.30),half3(1.04,1.06,.83),saturate(i.mask.b+pattern));
     land*=.74+.66*saturate(alpine.g*2.7);
     land=lerp(land,lerp(soil*1.3,sand*.8,.31),smoothstep(.22,.86,i.mask.r+pattern*.72));
     land=lerp(land,sand*half3(.84,.9,.95),smoothstep(.12,.95,i.mask.g+pattern*.38));
     half cliff=saturate((.91-n.y)*3.5+smoothstep(58,110,p.y)+pattern*.5);
     base=lerp(land,base,cliff);
     half snow=smoothstep(86,112,p.y+alpine.r*62+21*n.y-14)*(smoothstep(.12,.69,n.y));
     base=lerp(base,half3(.84,.92,1)*(.7+rock.r*1.5),snow);
     base*=lerp(.44,1,smoothstep(-.2,.55,p.y));
     base*=lerp(1,tex2D(_AstraCanopy,p.xz/640.0+.5).r,saturate(n.y*1.6));
    } else {
     base*=.63+i.mask.b*.95;
    }
    half shadow=SHADOW_ATTENUATION(i);
    half light=saturate(dot(n,_WorldSpaceLightPos0.xyz));
    half3 ambient=lerp(half3(.062,.066,.087),half3(.31,.43,.58),n.y*.5+.5);
    half ao=i.mask.a;
    half3 col=base*(ambient*ao + _LightColor0.rgb*shadow*light*ao*ao);
    if(p.y<0) {
      half depth=-p.y;
      half waves=Caustic(p);
      half down=saturate(n.y);
      half3 sediment=lerp(rock,tex2D(_Sand,p.xz*.235).rgb,saturate(down*1.62-.31));
      half3 sand=sediment*(half3(.33,.72,.81)+waves*half3(1.1,1.27,1.19))*(.32+.68*light);
      sand*=half3(.22,.56,.78)+half3(.9,.63,.32)*saturate(1-depth/17);
      sand*=.64+pattern+alpine.g*.82;
      sand*=lerp(.52,1,shadow);
      col=lerp(col,sand,smoothstep(0,.68,depth));
      col=lerp(col,half3(.004,.072,.12),smoothstep(0,6,depth)*saturate(_WorldSpaceCameraPos.y+.2));
    }
    col+=base*(1-ao)*half3(.12,.39,.75);
    half4 finalColor=half4(col,1);
    UNITY_APPLY_FOG(i.fogCoord,finalColor);
    return finalColor;
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
