Shader "Astra/Pelagic"
{
    Properties
    {
        _MainTex ("Scale field", 2D) = "gray" {}
        _Pattern ("Reef markings", 2D) = "white" {}
        _ApplyPattern ("Reef pigment", Float) = 0
        _Membrane ("Translucent fin", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(Off,0,On,1)] _Depth ("Write depth", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend [_Src] [_Dst]
            Cull [_Cull]
            ZWrite [_Depth]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            sampler2D _Pattern;
            half _ApplyPattern;
            half _Membrane;
            struct source
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct varyingFish
            {
                float4 pos : SV_POSITION;
                half4 pigment : COLOR;
                half2 uv : TEXCOORD0;
                half3 diffuse : TEXCOORD1;
                half3 reflectance : TEXCOORD2;
                UNITY_FOG_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            varyingFish vert(source v)
            {
                varyingFish o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(varyingFish,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.pigment=v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.pigment.rgb=GammaToLinearSpace(o.pigment.rgb);
                #endif
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                half3 n=UnityObjectToWorldNormal(v.normal);
                half3 look=normalize(UnityWorldSpaceViewDir(p));
                half3 sun=_WorldSpaceLightPos0.xyz;
                half ndl=dot(n,sun);
                half diffuse=lerp(saturate(ndl*.68h+.38h),.6h+.4h*abs(ndl),_Membrane);
                // Two moving bands of focused light drift over the scales.
                float t=_Time.y;
                half phase=sin(dot(p,float3(5.31,2.04,3.97))+.86*t)
                           +cos(dot(p,float3(-1.88,3.51,6.92))-1.24*t);
                half ripple=1-saturate(abs(phase)*2.63h);
                half3 ambient=max(half3(.23h,.31h,.4h),ShadeSH9(half4(n,1)));
                o.diffuse=ambient+diffuse*_LightColor0.rgb*half3(.76h,.94h,1.04h)*(.87h+ripple*.42h);
                half rim=1-saturate(abs(dot(n,look)));
                half highlight=pow(saturate(dot(normalize(look+sun),n)),24);
                o.reflectance=half3(highlight,rim*rim,ripple*diffuse);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(varyingFish i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half a=i.pigment.a;
                half scale=tex2D(_MainTex,i.uv).r-.5h;
                half plates=(1-_Membrane)*saturate(1-abs(a-.31h)*8);
                half glow=(1-_Membrane)*saturate((a-.62h)*2.64h);
                half3 stripes=tex2D(_Pattern,i.uv*half2(.2h,.125h)).rgb;
                half apply=_ApplyPattern*(1-_Membrane)*(1-step(.016h,abs(a-.30h)));
                half3 skin=lerp(i.pigment.rgb,stripes,apply)*(1+plates*scale*.55h);
                half3 c=skin*i.diffuse;
                c+=half3(.07h,.22h,.3h)*i.reflectance.y*(.52h+plates*scale);
                c+=half3(.42h,.71h,.88h)*i.reflectance.x*(.22h+.29h*a);
                c+=glow*skin*1.26h;
                c+=half3(.016h,.045h,.056h)*i.reflectance.z;
                half4 result=half4(c,lerp(1,a,_Membrane));
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
