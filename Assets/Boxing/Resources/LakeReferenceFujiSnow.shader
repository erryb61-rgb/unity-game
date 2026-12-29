Shader "FujiBoxing/ReferenceFujiSnow"
{
    Properties
    {
        _MainTex("Rock scan",2D)="white"{}
        _BumpMap("Rock normal",2D)="bump"{}
        _RockColor("Blue volcanic rock",Color)=(.22,.32,.46,1)
        _SnowColor("Sunlit snow",Color)=(.88,.93,.98,1)
        _SnowLevel("Snow line",Float)=185
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex,_BumpMap;
        float4 _RockColor,_SnowColor;float _SnowLevel;
        struct Input {float3 worldPos;float3 worldNormal;INTERNAL_DATA};
        float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float angle=atan2(p.z-1100,p.x);
            float channels=noise(float2(angle*18,7));
            float boundary=_SnowLevel+noise(p.xz*.009)*23+noise(float2(angle*5,3))*31-pow(channels,3)*78;
            float snow=smoothstep(boundary-9,boundary+16,p.y);
            float grain=.84+noise(p.xz*.11)*.16;
            float3 scan=tex2D(_MainTex,p.xz*.015).rgb;float luminance=dot(scan,float3(.22,.67,.11));
            float rockDetail=lerp(.83,1.12,luminance);
            o.Albedo=lerp(_RockColor.rgb*rockDetail,_SnowColor.rgb*grain,snow);
            float3 normal=UnpackNormal(tex2D(_BumpMap,p.xz*.022));normal.xy*=.28;normal.z=sqrt(saturate(1-dot(normal.xy,normal.xy)));o.Normal=normal;
            o.Smoothness=lerp(.08,.19,snow);o.Occlusion=.96;
            o.Emission=lerp(_RockColor.rgb*.035,_SnowColor.rgb*.012,snow);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
