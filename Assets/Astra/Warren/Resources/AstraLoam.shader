Shader "Astra/Loam"
{
    Properties
    {
        _Soil ("Earth",2D) = "white" {}
        _Rock ("Stone",2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _Soil, _Rock;
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = v.vertex.xyz;
                o.normal = v.normal;
                o.color = v.color;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = _WorldSpaceCameraPos - i.world;
                float3 p = i.world * 1.26;
                half3 n = normalize(i.normal);
                // Use the actual face direction for projection on sharp changes
                // in slope. The averaged normals still light the tunnel smoothly.
                float3 face = normalize(cross(ddx(i.world),ddy(i.world)));
                half3 blend = lerp(n*n,face*face,.57);
                blend *= blend;
                blend /= max(.001, dot(blend,half3(1,1,1)));
                half3 base = tex2D(_Soil,p.xy).rgb * blend.z
                          + tex2D(_Soil,p.zy).rgb * blend.x
                          + tex2D(_Soil,p.xz).rgb * blend.y;
                half3 rock = tex2D(_Rock,p.xy*.77).rgb * blend.z
                           + tex2D(_Rock,p.zy*.77).rgb * blend.x
                           + tex2D(_Rock,p.xz*.77).rgb * blend.y;
                // Exposed clay, ochre sand and slender iron-oxide bands. The
                // bedding is anchored in the soil as the animal tunnels past.
                float phase = p.y*22 + sin(p.x*3.3+p.z*2.7)*1.21
                            + sin(p.x*9.1-p.z*6.2)*.36 + rock.r*6 + base.b*1.8;
                half band = sin(phase);
                half clay = smoothstep(-.25h,.78h,band);
                half sand = smoothstep(.69h,.97h,sin(phase*1.91+rock.r*7));
                half loam = dot(base,half3(.43,.46,.11));
                half grain = saturate((loam-.17h)*3.2h + rock.r*1.4h);
                half3 soil = lerp(half3(.124,.066,.041),half3(.238,.104,.043),clay);
                soil += sand * half3(.083,.064,.038);
                soil *= .39h + grain * 1.48h;
                half stone = step(.2h,i.color.a);
                half3 albedo = lerp(soil,rock*.76h+.055h,stone);
                albedo = lerp(albedo,base*.58h+.086h,step(.46h,i.color.a));
                // Warm light catches freshly loosened soil and cool light
                // spills onto the rock around colonies of parasol mushrooms.
                face *= dot(face,n)<0 ? -1 : 1;
                n = normalize(lerp(n,face,.27h));
                half key = saturate(dot(n,normalize(d + float3(-.29,.36,.08))));
                half rim = saturate(dot(n,half3(.76,-.51,-.39)));
                half3 light = half3(.26h,.235h,.207h) + half3(1.08h,.96h,.83h)*key*key
                              + half3(.048h,.34h,.46h)*rim;
                half glow = step(.88h,i.color.a);
                half motes = step(.70h,i.color.a)-glow;
                half spill = (1-stone)*i.color.a*5.9h;
                half3 col = albedo*i.color.rgb*light;
                col += spill*(.18h+grain)*half3(.025h,.177h,.192h);
                col += glow*i.color.rgb*(1.04h+.15h*sin(_Time.y*1.84+p.y*19));
                col += motes*half3(.48h,.237h,.075h);
                half dist2 = dot(d,d);
                half falloff = rcp(1 + dist2*(.34h + .061h*dist2));
                return half4(lerp(half3(.007h,.005h,.005h),col,falloff),1);
            }
            ENDCG
        }
    }
}
