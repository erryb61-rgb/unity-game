Shader "FujiBoxing/V4 Soft Fuji Atmosphere"
{
    Properties
    {
        _MainTex("Approved rock scan",2D)="white"{}
        _BumpMap("Approved rock normal",2D)="bump"{}
        _RockColor("Blue volcanic rock",Color)=(.22,.32,.46,1)
        _LowerRock("Lower blue gray",Color)=(.25,.34,.45,1)
        _SnowColor("Sunlit snow",Color)=(.88,.93,.98,1)
        _SnowLevel("Approved snow line",Float)=185
        _HazeColor("Local distant haze",Color)=(.61,.74,.87,1)
        _HazeStrength("Local haze",Range(0,.3))=.15
        _SnowFeather("Snow boundary softness",Float)=26
        _FootHaze("Low mountain mist",Range(0,.4))=.21
    }
    SubShader
    {
        Tags{"RenderType"="Opaque"} LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex,_BumpMap;float4 _RockColor,_LowerRock,_SnowColor,_HazeColor;float _SnowLevel,_HazeStrength,_SnowFeather,_FootHaze;
        struct Input{float3 worldPos;float3 worldNormal;INTERNAL_DATA};
        float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float3 p=i.worldPos;float angle=atan2(p.z-1100,p.x);
            float channels=noise(float2(angle*12,7));
            float boundary=_SnowLevel+noise(p.xz*.007)*17+noise(float2(angle*4,3))*24-pow(channels,2.3)*51;
            float snow=smoothstep(boundary-_SnowFeather,boundary+_SnowFeather,p.y),grain=.84+noise(p.xz*.11)*.16;
            float3 scan=tex2D(_MainTex,p.xz*.015).rgb;float detail=lerp(.83,1.12,dot(scan,float3(.22,.67,.11)));
            float elevation=smoothstep(45,_SnowLevel+12,p.y);
            float3 rock=lerp(_LowerRock.rgb,_RockColor.rgb,elevation)*detail;
            float3 baseColor=lerp(rock,_SnowColor.rgb*grain,snow);
            float3 normal=UnpackNormal(tex2D(_BumpMap,p.xz*.022));normal.xy*=.28;normal.z=sqrt(saturate(1-dot(normal.xy,normal.xy)));o.Normal=normal;
            float3 worldNormal=normalize(WorldNormalVector(i,normal));
            float edge=pow(1-saturate(dot(worldNormal,normalize(_WorldSpaceCameraPos-p))),3);
            float foot=1-smoothstep(18,105,p.y);
            float haze=_HazeStrength*((1-elevation)*.8+edge*.55)+_FootHaze*foot;
            o.Albedo=lerp(baseColor,_HazeColor.rgb,saturate(haze));
            o.Smoothness=lerp(.08,.19,snow);o.Occlusion=.96;
            o.Emission=lerp(_RockColor.rgb*.035,_SnowColor.rgb*.012,snow)+_HazeColor.rgb*edge*_HazeStrength*.16;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
