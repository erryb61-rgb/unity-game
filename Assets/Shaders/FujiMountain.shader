Shader "Fuji/VolcanicSnow" {
 Properties {_MainTex("Rock",2D)="white"{} _BumpMap("Rock normal",2D)="bump"{} }
 SubShader {Tags {"RenderType"="Opaque"} LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap;
 struct Input {float3 worldPos;float3 worldNormal; INTERNAL_DATA};
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 void surf(Input IN,inout SurfaceOutputStandard o){
 float3 p=IN.worldPos;float angle=atan2(p.z-1100,p.x);float grooves=sin(angle*61+sin(angle*19)*2)*.5+.5;
 float snowBoundary=199+noise(p.xz*.018)*20+noise(float2(angle*9,2))*42-pow(noise(float2(angle*55,7)),3)*105;
 float snow=smoothstep(snowBoundary-4,snowBoundary+10,p.y);
 fixed3 scan=tex2D(_MainTex,p.xz*.024).rgb;
 float grey=dot(scan,float3(.22,.67,.11));
 fixed3 rock=grey*float3(.37,.43,.53);
 float grain=noise(p.xz*.27)*.22+.78;
 o.Albedo=lerp(rock*grain,float3(.90,.94,.97)*grain,snow);
 o.Normal=UnpackNormal(tex2D(_BumpMap,p.xz*.028));
 o.Smoothness=lerp(.05,.17,snow);o.Occlusion=.9;
 }
 ENDCG
 } Fallback "Diffuse"
}
