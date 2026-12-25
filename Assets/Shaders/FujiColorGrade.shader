Shader "Fuji/ColorGrade"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Grade;
            float _Bloom;

            float3 Tonemap(float3 x)
            {
                return saturate((x*(2.51*x+0.03))/(x*(2.43*x+0.59)+0.14));
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float3 color = tex2D(_MainTex,i.uv).rgb;
                float3 glow = 0;
                float2 texel = abs(_MainTex_TexelSize.xy);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(3,3)).rgb-1.1);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(-3,3)).rgb-1.1);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(3,-3)).rgb-1.1);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(-3,-3)).rgb-1.1);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(8,0)).rgb-1.1);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(-8,0)).rgb-1.1);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(0,8)).rgb-1.1);
                glow += max(0,tex2D(_MainTex,i.uv+texel*float2(0,-8)).rgb-1.1);
                color = Tonemap(max(0,color+glow*(_Bloom*0.125))*_Grade.x);
                float luminance = dot(color,float3(0.2126,0.7152,0.0722));
                color = lerp(luminance.xxx,color,_Grade.z);
                color = (color-0.18)*_Grade.y+0.18;
                float2 centered = (i.uv-0.5)*2;
                float vignette = 1.0-_Grade.w*smoothstep(0.35,1.45,dot(centered,centered));
                color *= vignette;
                return float4(saturate(color),1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
