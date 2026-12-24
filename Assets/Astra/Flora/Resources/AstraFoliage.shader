Shader "Astra/Foliage"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _Bark ("Wood", Float) = 0
        _Grass ("Meadow", Float) = 0
        _Woodline ("Distant trees", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        half _Bark, _Grass, _Woodline;

        struct vertexData
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float3 uv : TEXCOORD0; // z is flexibility, -1 marks an aerial crown
            half4 color : COLOR; // alpha 0 is a solid petal or stem
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // Mesh vertices are in world space, so adjoining leaves experience
        // the same gust even when generated in different streaming tiles.
        void sway(inout vertexData v)
        {
            float2 p = v.vertex.xz;
            float wind = sin(dot(p, float2(.49, .31)) + _Time.y * 1.9)
                       + .42 * sin(dot(p, float2(-1.26, .84)) + _Time.y * 3.1);
            v.vertex.xz += wind * v.uv.z * float2(.085, .036);
        }
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            AlphaToMask On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _AstraCanopy;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR0;
                half4 light : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                SHADOW_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(vertexData v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                if (_Woodline < .5 && _Bark < .5) sway(v);
                float3 toEye = _WorldSpaceCameraPos - v.vertex.xyz;
                // Gradually shorten meadow plants at the streaming boundary.
                v.vertex.y -= saturate((dot(toEye,toEye) * _Grass - 625) / 820) * 1.7;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv.xy;
                o.tint = v.color;
                if (_Woodline > .5)
                {
                    // Reveal the rounded crown as a bird looks down. From below
                    // retain the finer outline of the photographed branches.
                    float dist2 = dot(toEye,toEye);
                    float slope = toEye.y * rsqrt(max(.01,dist2));
                    float cap = v.uv.z < 0 ? saturate((slope-.04)*3.65) : 1;
                    o.tint.a = cap * saturate((90000-dist2)/25000);
                }
                if (_Grass > .5)
                {
                    half shade = tex2Dlod(_AstraCanopy,float4(v.vertex.xz/640 + .5,0,0)).r;
                    o.tint.rgb *= lerp(.3h,1.0h,shade);
                }
                half3 sun = _WorldSpaceLightPos0.xyz;
                half incidence = dot(v.normal, sun);
                half scatter = saturate(dot(-sun, normalize(toEye)));
                scatter *= scatter;
                scatter *= scatter;
                half diffuse = lerp(.27 + .62 * saturate(incidence) + .42 * scatter,
                                    saturate(incidence), _Bark);
                o.light = half4(diffuse * _LightColor0.rgb, .36 + .12 * v.normal.y);
                UNITY_TRANSFER_FOG(o,o.pos);
                TRANSFER_SHADOW(o);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half textured = max(i.tint.a,_Woodline);
                half4 sampleColor = lerp(half4(1,1,1,1), tex2D(_MainTex, i.uv), textured);
                sampleColor.a *= lerp(1,i.tint.a,_Woodline);
                if (_Grass > .5 && i.tint.a > .5)
                {
                    // The atlas's cut edges disappear at varied heights. Retain
                    // highlights on blades and seed heads in the outer fringe.
                    half2 local = frac(i.uv*2);
                    half edge = min(min(local.x,1-local.x),1-local.y);
                    half fringe = saturate((edge-.035h)*6.3h + sampleColor.g*.75h);
                    sampleColor.a *= fringe;
                }
                clip(sampleColor.a - .32h);
                half shadow = 1;
                if (_Woodline < .5) shadow = SHADOW_ATTENUATION(i);
                half3 illumination = i.light.w * half3(.78h, .90h, 1.06h) + i.light.rgb * shadow;
                // Cool, saturated flower tips remain luminous in the shade.
                half glow = (1 - textured) * saturate((i.tint.b - i.tint.r) * 1.65h);
                half4 result = half4(sampleColor.rgb * i.tint.rgb * (illumination + glow),
                                     saturate((sampleColor.a - .29h) * 2.1h));
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(vertexData v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                sway(v);
                o.uv = v.uv.xy;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                clip(tex2D(_MainTex, i.uv).a - .46h);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
