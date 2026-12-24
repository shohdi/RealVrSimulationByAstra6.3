Shader "Astra/CoralShelf"
{
    Properties
    {
        _Shell ("Calcium carbonate",2D) = "white" {}
        _Fronds ("Sea fans",2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            AlphaToMask On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "../Ripple.cginc"

            sampler2D _Shell, _Fronds;
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 n : TEXCOORD1;
                half3 uv : TEXCOORD2;
                half4 color : COLOR;
                UNITY_FOG_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.vertex.xyz;
                float surging = _Time.y*1.36 + p.x*.61 + p.z*.86;
                p.xz += v.uv.w * float2(sin(surging)+.3*sin(surging*1.3+p.y),
                                        cos(surging*.79 + p.y*.25)*.59);
                o.pos = UnityObjectToClipPos(float4(p,1));
                o.world = p;
                o.n = v.normal;
                o.color = v.color;
                o.uv = v.uv.xyz;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.n);
                float3 p = i.world;
                half3 pigment = i.color.rgb;
                half opacity = 1;
                half light = saturate(dot(n,half3(-.36,.89,.27)));
                if (i.uv.z < .5h)
                {
                    half3 w = n*n;
                    w *= w;
                    w /= max(.001,dot(w,half3(1,1,1)));
                    half3 stone = tex2D(_Shell,p.xy*.55).rgb*w.z
                                + tex2D(_Shell,p.zy*.55).rgb*w.x
                                + tex2D(_Shell,p.xz*.55).rgb*w.y;
                    half algae = saturate((n.y+.1h)*.62h+stone.g-.12h);
                    pigment *= (.13h+stone*2.15h)*lerp(half3(.9,1,1.12),half3(.57,1.23,.86),algae);
                }
                else if (i.uv.z > 1.5h && i.uv.z < 2.5h)
                {
                    half4 fan = tex2D(_Fronds,i.uv.xy);
                    clip(fan.a-.38h);
                    pigment *= fan.rgb;
                    opacity = saturate(fan.a*2.4h-.78h);
                    light = max(.47h,light);
                }
                else
                {
                    half grains = tex2D(_Shell,p.xz*2.3+float2(p.y*1.7,p.y*.87)).r;
                    pigment *= .61h + grains*1.37h;
                    if (i.uv.z > 2.5h)
                    {
                        // Curled, meandering ridges in the surface of brain coral.
                        float2 st = p.xz*2.65 + p.y * float2(1.75,1.01);
                        half fold = tex2D(_AstraRipple,st).g;
                        pigment *= .27h + fold*1.15h;
                    }
                }
                half depth = saturate(1.0h+p.y*.032h);
                half beam = Caustic(p)*(.48h+.92h*depth);
                half3 sky = half3(.22,.37,.45) * (.83h+.35h*n.y);
                half3 direct = half3(1.08,1.18,1.03) * (.63h+.4h*depth+beam);
                half3 col = pigment * (sky + light*direct);
                col += pigment*i.color.a*(.62h+.11h*sin(_Time.y*1.91+p.x*.7));
                half4 result = half4(col,opacity);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
