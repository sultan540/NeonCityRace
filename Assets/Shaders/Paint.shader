Shader "Neon City/Car Paint" {
 Properties { _MainTex ("Kenney palette",2D) = "white" {} _Color ("Team paint",Color)=(0,0.6,1,1) }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _Color;
        struct carOut { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 view:TEXCOORD1; float2 uv:TEXCOORD2; };
        carOut vert(appdata_base v){
            carOut o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.uv=v.texcoord.xy;
            o.n=UnityObjectToWorldNormal(v.normal);
            o.view=WorldSpaceViewDir(v.vertex);
            return o;
        }
        half4 frag(carOut i):SV_Target {
            float3 col=tex2D(_MainTex,i.uv).rgb;
            float high=max(col.r,max(col.g,col.b)), low=min(col.r,min(col.g,col.b));
            float3 n=normalize(i.n);
            float3 view=normalize(i.view);
            float3 light=normalize(float3(-0.38,0.86,-0.55));
            float coat=step(0.16,high-low)*step(0.15,high);
            float3 baseCol=lerp(col,_Color.rgb*(0.65+high*0.55),coat);
            float fres=pow(1-saturate(dot(n,view)),3);
            float gloss=pow(saturate(dot(n,normalize(light+view))),25);
            return half4(baseCol*(0.43+0.65*saturate(dot(n,light)))+_Color.rgb*fres*0.8 + gloss*0.64 + 0.009,1);
        }
        ENDCG
    }
 }
 Fallback "Diffuse"
}
