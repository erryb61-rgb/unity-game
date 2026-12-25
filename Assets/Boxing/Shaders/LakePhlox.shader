Shader "FujiBoxing/Soft Spring Foliage"
{
    Properties
    {
        _MainTex("Foliage",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _Cutoff("Cutoff",Range(0,1))=.36
        _Wind("Breeze",Float)=.015
        _Saturation("Saturation",Range(0,1))=.53
        _Translucency("Soft Light",Range(0,.2))=.025
    }
    SubShader
    {
        Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert alphatest:_Cutoff
        sampler2D _MainTex;
        fixed4 _Color;
        half _Wind,_Saturation,_Translucency;
        struct Input{float2 uv_MainTex;fixed4 color:COLOR;};
        void vert(inout appdata_full v)
        {
            float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
            v.vertex.x+=sin(w.z*.85+w.x*.42+_Time.y*1.1)*_Wind*v.color.a;
            v.vertex.z+=cos(w.x*.9+_Time.y*.8)*_Wind*.4*v.color.a;
        }
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            fixed4 c=tex2D(_MainTex,i.uv_MainTex)*_Color;
            half l=dot(c.rgb,half3(.2126,.7152,.0722));
            c.rgb=lerp(l.xxx,c.rgb,_Saturation);
            c.rgb=lerp(c.rgb,half3(.91,.78,.85),.07);
            o.Albedo=c.rgb*i.color.rgb;
            o.Alpha=c.a;
            o.Smoothness=.10;
            o.Emission=c.rgb*_Translucency;
        }
        ENDCG
    }
    Fallback "Transparent/Cutout/Diffuse"
}
