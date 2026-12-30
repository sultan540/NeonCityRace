Shader "Neon City/Plasma" {
 SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Blend SrcAlpha OneMinusSrcAlpha
    ZWrite Off Cull Off
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct particleOut { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
        particleOut vert(appdata_full v) {
            particleOut o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.color=v.color;
            o.uv=v.texcoord.xy;
            return o;
        }
        half4 frag(particleOut i):SV_Target {
            float d=length(i.uv*2-1);
            return half4(i.color.rgb*1.36,i.color.a*(1-smoothstep(0.16,1,d)));
        }
        ENDCG
    }
 }
}
