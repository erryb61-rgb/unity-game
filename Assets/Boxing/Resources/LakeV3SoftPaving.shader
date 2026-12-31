Shader "FujiBoxing/V3 Soft Paving"
{
    Properties
    {
        _MainTex("Approved stone scan",2D)="white"{}
        _BumpMap("Approved stone normal",2D)="bump"{}
        _Color("Stone group tint",Color)=(.72,.74,.73,1)
        _TextureContrast("Scan crack contrast",Range(0,1))=.46
        _BumpScale("Normal strength",Range(0,1))=.15
        _Glossiness("Smoothness",Range(0,1))=.20
    }
    SubShader
    {
        Tags{"RenderType"="Opaque"} LOD 200
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows vertex:vert
        sampler2D _MainTex,_BumpMap;float4 _Color;
        half _TextureContrast,_BumpScale,_Glossiness;
        struct Input{float2 uv_MainTex;float3 localPos;};
        void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.localPos=v.vertex.xyz;}
        float hash21(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float3 scan=tex2D(_MainTex,i.uv_MainTex).rgb;
            float row=floor((i.localPos.z+1.45)/.64+.5);
            float shift=fmod(abs(row),2)<.5?.06:-.06;
            float column=floor((i.localPos.x-shift+3.24)/.72+.5);
            float variation=lerp(.91,1.09,hash21(float2(column,row)));
            float3 softened=lerp(float3(.51,.50,.48),scan,_TextureContrast);
            o.Albedo=softened*_Color.rgb*variation;
            float3 normal=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));normal.xy*=_BumpScale;normal.z=sqrt(saturate(1-dot(normal.xy,normal.xy)));o.Normal=normal;
            o.Smoothness=_Glossiness;o.Occlusion=.98;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
