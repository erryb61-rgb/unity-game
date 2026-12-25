Shader "Hidden/FujiBoxing/SoftBloom"
{
    Properties { _MainTex("Source",2D)="white"{} _BloomTex("Bloom",2D)="black"{} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex,_BloomTex;float4 _BlurDirection;
        half4 extract(v2f_img i):SV_Target {half3 c=tex2D(_MainTex,i.uv).rgb;half l=max(c.r,max(c.g,c.b));return half4(c*saturate((l-.82)*3),1);}
        half4 blur(v2f_img i):SV_Target {float2 d=_BlurDirection.xy*2.2;half4 c=tex2D(_MainTex,i.uv)*.227027;c+=(tex2D(_MainTex,i.uv+d*1.384615)+tex2D(_MainTex,i.uv-d*1.384615))*.316216;c+=(tex2D(_MainTex,i.uv+d*3.230769)+tex2D(_MainTex,i.uv-d*3.230769))*.070270;return c;}
        half4 composite(v2f_img i):SV_Target {half4 c=tex2D(_MainTex,i.uv);c.rgb+=tex2D(_BloomTex,i.uv).rgb*.28;return c;}
        ENDCG
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment extract
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment composite
            ENDCG }
    }
}
