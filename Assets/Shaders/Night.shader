Shader "Neon City/Horizon" {
 SubShader {
    Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
    Cull Off ZWrite Off
    Pass {
      CGPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      float _Skyline;
      struct outputSky { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
      outputSky vert(appdata_base v) {
          outputSky o;
          o.pos = UnityObjectToClipPos(v.vertex);
          o.dir = v.vertex.xyz;
          return o;
      }
      float dice(float p) { return frac(sin(p * 459.713)*1025.258); }
      half4 frag(outputSky i):SV_Target {
          float3 d=normalize(i.dir);
          float2 uv=float2(atan2(d.x,d.z),d.y);
          float3 violet=lerp(float3(0.18,0.09,0.46),float3(0.47,0.075,0.28),_Skyline);
          float3 c=lerp(float3(0.004,0.006,0.035),violet,exp(-abs(d.y)*6.4));
          float2 star=floor(uv*260);
          c += step(0.994,dice(star.x*392+star.y))*step(length(frac(uv*260)-0.5),0.21)*0.62;
          float2 disc=uv-float2(0.23,0.116);
          float r=length(disc);
          c += float3(0.74,0.16,0.16)*exp(-r*13);
          if (r<0.09 && (disc.y>0 || frac(uv.y*85)>0.27))
              c=lerp(float3(0.98,0.11,0.24),float3(1,0.81,0.29),saturate(0.5 + disc.y*5.6));
          // Distant two-dimensional skyline artwork on the skybox only.
          for(int k=0;k<3;k++) {
              float u=uv.x*(34-8*k)+k*77;
              float H=dice(floor(u))*0.20-0.025-0.058*k;
              H += 0.019*step(0.34,frac(u))*step(frac(u),0.66);
              if (d.y < H) {
                  float2 pane=float2(u*6,uv.y*131);
                  float lamp=step(0.78,dice(floor(pane.x)+floor(pane.y)*31));
                  lamp*=step(frac(pane.x),0.46)*step(frac(pane.y),0.37);
                  c=violet*(0.42-0.14*k)+float3(0.007,0.011,0.042)+lamp*lerp(float3(0.14,0.48,0.81),float3(0.9,0.18,0.31),_Skyline)*0.53;
              }
          }
          c=lerp(c,float3(0.008,0.01,0.043),smoothstep(0.06,0.54,-d.y));
          return half4(c,1);
      }
      ENDCG
    }
 }
}
