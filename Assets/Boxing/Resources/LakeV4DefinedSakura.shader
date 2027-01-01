Shader "FujiBoxing/V4 Defined Sakura"
{
    Properties
    {
        _MainTex("Approved sakura cutout",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _PinkShadow("Deeper pink layer",Color)=(.86,.43,.58,1)
        _PinkLight("Sunlit pink layer",Color)=(1,.78,.86,1)
        _Cutoff("Alpha cutoff",Range(0,1))=.45
    }
    SubShader
    {
        Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"} Cull Off LOD 200
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard alphatest:_Cutoff addshadow fullforwardshadows vertex:vert
        sampler2D _MainTex;fixed4 _Color,_PinkShadow,_PinkLight;
        struct Input{float2 uv_MainTex;float3 worldPos;};
        void vert(inout appdata_full v){float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;v.vertex.x+=sin(_Time.y*.8+w.x*.11+w.z*.13)*.025*v.texcoord.y;}
        float hash21(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float noise21(float2 p){float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash21(k),hash21(k+float2(1,0)),f.x),lerp(hash21(k+float2(0,1)),hash21(k+1),f.x),f.y);}
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            fixed4 source=tex2D(_MainTex,i.uv_MainTex);
            float layer=smoothstep(.32,.67,noise21(i.worldPos.xz*.48+i.worldPos.y*.055));
            float3 pink=lerp(_PinkShadow.rgb,_PinkLight.rgb,layer);
            float luminance=dot(source.rgb,float3(.2126,.7152,.0722));
            o.Albedo=lerp(source.rgb, pink*lerp(.66,1.03,saturate((luminance-.08)*1.16)),.76)*_Color.rgb;
            o.Alpha=smoothstep(.25,.66,source.a)*_Color.a;o.Smoothness=.07;o.Occlusion=.92;o.Emission=o.Albedo*.014;
        }
        ENDCG
    }
    Fallback "Transparent/Cutout/Diffuse"
}
