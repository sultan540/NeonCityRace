Shader "Neon City/Track Surface" {
    Properties {
        _Color ("Base", Color) = (0.1,0.16,0.26,1)
        _Kind ("Surface", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Kind, _Skyline;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 local : TEXCOORD1; float3 normal : TEXCOORD2; };
            v2f vert(appdata_base v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.local = v.vertex.xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(41.73,85.6)))*4358.14); }
            float bar(float p,float width) {
                float aa = min(0.15,max(fwidth(p),0.001));
                return 1-smoothstep(width,width+aa,abs(p));
            }
            half4 frag(v2f i) : SV_Target {
                float3 p = i.world;
                float3 local = i.local;
                float3 n = normalize(i.normal);
                float3 accent = lerp(float3(0.04,0.72,1),float3(1,0.045,0.22),_Skyline);
                float3 spare = lerp(float3(0.41,0.13,1),float3(1,0.32,0.045),_Skyline);
                float3 fog = lerp(float3(0.087,0.082,0.29),float3(0.25,0.055,0.18),_Skyline);
                float3 c = _Color.rgb;
                float dist = length(_WorldSpaceCameraPos-p);
                if (_Kind < 1.5) {
                    float edge = 0.5-abs(local.x);
                    float w = length(mul((float3x3)unity_ObjectToWorld,float3(1,0,0)));
                    float band = edge*w;
                    float grid = bar(frac(p.z/4)-0.5,0.003);
                    float lane = bar(frac((p.x-1.75)/3.85+0.5)-0.5,0.009)*step(0.52,frac(p.z/4));
                    c = lerp(float3(0.038,0.055,0.103),float3(0.107,0.139,0.217),_Kind);
                    c += 0.006*hash(floor(p.xz*31));
                    c *= 1-0.36*grid;
                    c += (0.06+0.08*sin(p.z*0.12))*accent*exp(-abs(p.x-1.75)*0.7);
                    c += lane*0.28;
                    c += accent*(0.23*exp(-band*2.3)+bar(band-0.14,0.047));
                    c += spare*bar(band-0.27,0.014);
                    if (n.y < 0.5) c = float3(0.008,0.013,0.041) + accent*(bar(local.y-0.36,0.055) + 0.2*bar(local.y+0.38,0.035));
                    float start = lerp(-17,3,_Skyline);
                    float last = lerp(372,386,_Skyline);
                    float checker = frac(0.5*(floor(p.x*2)+floor(p.z*2)));
                    if (min(abs(p.z-start),abs(p.z-last)) < 0.96 && n.y>0.5)
                        c = lerp(float3(0.008,0.01,0.025),float3(0.94,0.96,1),checker*2);
                    if (_Skyline<0.5 && p.z>230 && p.z<246 && n.y>0.6) {
                        float left = bar(frac((p.x+abs(frac(p.z/3)-0.5)*2)/2)-0.5,0.085);
                        c = lerp(c,float3(1,0.53,0.03),left*0.9);
                    }
                } else if (_Kind < 6.5) {
                    // Painted pickup symbols and high-contrast hazard stripes.
                    float2 uv = float2(frac((p.x-1.75)/2.6+0.5)-0.5,local.z);
                    float a = abs(uv.x);
                    float arrow = bar(frac((uv.y+a*0.72)*2-0.14)-0.5,0.12)*step(a,0.38);
                    float icon = arrow;
                    if (_Kind == 3) icon = max(arrow,bar(uv.x,0.044)*step(abs(uv.y),0.29));
                    if (_Kind == 4) icon = bar(a+abs(uv.y)-0.34,0.061)+bar(uv.x,0.04)*step(abs(uv.y),0.13);
                    if (_Kind == 5) icon = step(0.5,frac((p.x+p.z)*1.15));
                    if (_Kind == 6) icon = bar(length(uv)-0.31,0.046)+bar(uv.y,0.036)*step(a,0.13);
                    float rim = bar(0.5-abs(local.z),0.035);
                    c = c*(0.32 + 0.14*sin(_Time.y*4+p.z)+rim*0.7)+saturate(icon)*(c*0.67+0.38);
                } else if (_Kind == 7) {
                    float2 uv = float2(abs(n.x)>0.6?p.z:p.x,p.y);
                    float2 cell = uv*float2(1.59,1.3);
                    float2 f = abs(frac(cell)-0.5);
                    float lit = step(0.46,hash(floor(cell)));
                    float windows = step(f.x,0.32)*step(f.y,0.29);
                    c = float3(0.012,0.016,0.054) + windows*(0.025+lit*0.5)*lerp(spare,accent,hash(floor(cell*0.25)));
                    c += accent*bar(frac(uv.y*0.12)-0.5,0.008)*0.6;
                } else if (_Kind == 8) {
                    c = accent * (0.74+0.24*cos(p.y*3)) + 0.14;
                } else if (_Kind == 9) {
                    float check = frac((floor(p.x*2)+floor(p.y*2))*0.5);
                    c = lerp(float3(0.01,0.011,0.032),float3(1,0.97,0.9),check*2);
                    c += float3(0.8,0.15,0.04)*step(0.38,abs(local.y));
                } else if (_Kind == 11) {
                    float arc=bar(frac(p.z/3.0)-0.5,0.044);
                    float signWall = step(0.61,abs(n.z));
                    float dash = bar(frac((p.x-abs(local.y)*3)/2.2)-0.5,0.105);
                    float stripes = lerp(arc,dash,signWall);
                    c = float3(0.012,0.022,0.084) + accent*stripes*0.83
                        + spare*(0.22 + bar(abs(local.y)-0.42,0.015))*0.6;
                } else {
                    c *= 0.75+0.22*cos(5*local.z);
                }
                c = lerp(c, fog, smoothstep(34,136,dist));
                return half4(c,1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
