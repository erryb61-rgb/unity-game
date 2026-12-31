Shader "FujiBoxing/Pale Layered Phlox"
{
    Properties
    {
        _MainTex("Existing phlox cutout",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _Pink("Soft pink petals",Color)=(.98,.75,.81,1)
        _Ivory("Pink-white petals",Color)=(1,.94,.93,1)
        _PaleMix("Pale petal palette",Range(0,1))=.69
        _Saturation("Texture saturation",Range(0,1))=.2
        _Density("Flower coverage",Range(0,1))=.74
        _Lift("Low irregular mounds",Float)=.065
        _Origin("Foreground origin",Vector)=(0,0,0,0)
        _FrameRight("Foreground right",Vector)=(1,0,0,0)
        _FrameForward("Foreground forward",Vector)=(0,0,1,0)
        _Wind("Breeze",Float)=.004
        _ReplaceNear("Replace near flat meadow",Float)=0
        _Cutoff("Cutoff",Range(0,1))=.43
    }
    SubShader
    {
        Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert alphatest:_Cutoff
        sampler2D _MainTex;
        fixed4 _Color,_Pink,_Ivory;
        float4 _Origin,_FrameRight,_FrameForward;
        half _PaleMix,_Saturation,_Density,_Lift,_Wind,_ReplaceNear;
        struct Input { float2 uv_MainTex;float3 worldPos;fixed4 color:COLOR; };
        float hash21(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float noise21(float2 p)
        {
            float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
            return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
        }
        void vert(inout appdata_full v)
        {
            float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
            float nearFade=1-smoothstep(10,40,distance(w.xz,_Origin.xz));
            v.vertex.y+=noise21(w.xz*1.2+17)*_Lift*nearFade;
            v.vertex.x+=sin(w.z*.8+w.x*.4+_Time.y)*_Wind;
        }
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            fixed4 source=tex2D(_MainTex,i.uv_MainTex);
            float l=dot(source.rgb,float3(.2126,.7152,.0722));
            float patch=noise21(i.worldPos.xz*.67+11);
            float fine=noise21(i.worldPos.xz*2.6+29);
            float nearFade=1-smoothstep(10,40,distance(i.worldPos.xz,_Origin.xz));
            float3 pale=lerp(_Pink.rgb,_Ivory.rgb,smoothstep(.23,.76,patch));
            // Keep the original photograph's dark flower centres and petal shading;
            // only the hue changes. Flattening luminance would create white paint.
            pale*=max(.10,saturate(l*1.35));
            float3 original=lerp(l.xxx,source.rgb,_Saturation);
            float petalMask=saturate((source.r-source.g*.95)*5)*saturate((source.b-source.g*.8)*6);
            // Keep photographed foliage dark/green instead of painting the full cushion pink.
            o.Albedo=lerp(original,pale,_PaleMix*petalMask)*_Color.rgb*i.color.rgb;
            float gap=saturate((patch*.72+fine*.28-(1-_Density)*nearFade)*6);
            float3 offset=i.worldPos-_Origin.xyz;
            float localX=dot(offset,_FrameRight.xyz),localZ=dot(offset,_FrameForward.xyz);
            float replacement=saturate(min(10.9-abs(localX),min(localZ+1.6,11.8-localZ)));
            o.Alpha=source.a*gap*(1-_ReplaceNear*replacement);
            o.Smoothness=.12;o.Occlusion=.95;
        }
        ENDCG
    }
    Fallback "Transparent/Cutout/Diffuse"
}
