Shader "Astra/Wildlife"
{
    Properties
    {
        _MainTex("Hair grain", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;

            struct appdata
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct varyings
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half3 ambient : TEXCOORD1;
                half3 sheen : TEXCOORD2;
                UNITY_FOG_COORDS(3)
                SHADOW_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            varyings vert(appdata v)
            {
                varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(varyings, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.color=v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color.rgb=GammaToLinearSpace(o.color.rgb);
                #endif
                o.uv=v.uv;
                float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
                half3 normal=UnityObjectToWorldNormal(v.normal);
                half3 eye=normalize(UnityWorldSpaceViewDir(world));
                half3 sun=_WorldSpaceLightPos0.xyz;
                half diffuse=saturate(.24h+.76h*dot(normal,sun));
                o.ambient=max(.16h,ShadeSH9(half4(normal,1)));
                half highlight=saturate(dot(normal,normalize(eye+sun)));
                half rim=1-saturate(dot(eye,normal));
                o.sheen=half3(pow(highlight,18),rim*rim*diffuse,diffuse*.82h);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            half4 frag(varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half fur=1-step(.3h,i.color.a);
                half emission=step(.8h,i.color.a);
                half gloss=(1-emission)*(1-fur);
                half mane=step(.19h,i.color.a)*fur;
                half3 strand=tex2D(_MainTex,i.uv).rgb-.5h;
                half3 fine=tex2D(_MainTex,i.uv*half2(2.76h,1.93h)+.273h).rgb-.5h;
                half grain=dot(strand,half3(.34h,.33h,.21h))
                    +dot(fine,half3(.35h,.12h,.14h))
                    +mane*(strand.g*.45h+strand.b*.32h);
                half3 albedo=i.color.rgb*(1+grain*fur);
                half3 light=_LightColor0.rgb*SHADOW_ATTENUATION(i);
                half3 result=albedo*(i.ambient+i.sheen.z*light);
                result+=light*(i.sheen.x*(.009h+gloss*.31h)+i.sheen.y*.064h*fur);
                result+=half3(.011h,.015h,.021h)*gloss;
                result+=emission*albedo*1.15h;
                half4 color=half4(result,1);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return color;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
