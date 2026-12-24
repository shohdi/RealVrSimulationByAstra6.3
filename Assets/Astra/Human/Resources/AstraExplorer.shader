Shader "Astra/Explorer"
{
    Properties
    {
        _MainTex ("Woven cotton and leather grain",2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                half4 tint : COLOR;
                float2 uv : TEXCOORD0;
                half4 lighting : TEXCOORD1;
                half3 ambient : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.tint = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.tint.rgb = GammaToLinearSpace(o.tint.rgb);
                #endif
                float3 world = mul(unity_ObjectToWorld,v.vertex).xyz;
                half3 n = UnityObjectToWorldNormal(v.normal);
                half3 view = normalize(UnityWorldSpaceViewDir(world));
                half3 sun = _WorldSpaceLightPos0.xyz;
                half metal = step(.8h,v.color.a);
                half skin = step(.46h,v.color.a) - metal;
                half cloth = 1-step(.2h,v.color.a);
                half key = saturate(dot(n,sun)*.78h+.22h);
                half spec = pow(saturate(dot(n,normalize(view+sun))),lerp(16,48,metal));
                half rim = 1-saturate(dot(n,view));
                o.lighting = half4(key, spec*(.074h+metal*.53h-cloth*.062h), skin, cloth);
                o.ambient = max(half3(.195h,.21h,.23h),ShadeSH9(half4(n,1))) +
                            rim*rim*(.05h+metal*.27h);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 textureGrain = tex2D(_MainTex,i.uv).rgb-.5h;
                half detail = lerp(textureGrain.g*.6h,textureGrain.r*.67h,i.lighting.w);
                detail = lerp(detail,textureGrain.b*.073h,i.lighting.z);
                half3 albedo = i.tint.rgb * (1 + detail);
                half3 sun = _LightColor0.rgb*SHADOW_ATTENUATION(i);
                half3 col = albedo * (i.ambient + sun * i.lighting.x) + sun*i.lighting.y;
                half4 result = half4(col,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
