Shader "FujiBoxing/V4 Clustered Fallen Petals"
{
    Properties { _Color("Petal tint",Color)=(1,.92,.95,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" } Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        fixed4 _Color;
        struct Input { fixed4 color:COLOR; };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            o.Albedo=_Color.rgb*i.color.rgb;o.Alpha=1;o.Smoothness=.14;o.Occlusion=.96;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
