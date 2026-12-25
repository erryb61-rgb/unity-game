Shader "Fuji/LayeredGround" {
 Properties { _MainTex("Grass and Soil",2D)="white"{} _BumpMap("Grass Normal",2D)="bump"{} _RockTex("Rock",2D)="white"{} _RockNormal("Rock Normal",2D)="bump"{} _Color("Tint",Color)=(0.7,0.85,0.6,1) }
 SubShader { Tags { "RenderType"="Opaque" } LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex,_BumpMap,_RockTex,_RockNormal;
 fixed4 _Color;
 struct Input {float3 worldPos;float3 worldNormal; INTERNAL_DATA};
 void surf(Input IN,inout SurfaceOutputStandard o){
 float2 uv=IN.worldPos.xz*.13; float noise=sin(IN.worldPos.x*.071+sin(IN.worldPos.z*.03))*sin(IN.worldPos.z*.047)*.5+.5;
 float rock=saturate((1-WorldNormalVector(IN,float3(0,0,1)).y)*3+.15*noise);
 fixed3 scan=tex2D(_MainTex,uv).rgb;
 float luminance=dot(scan,float3(.22,.67,.11));
 fixed3 grass=lerp(scan*_Color.rgb,luminance*float3(.47,.78,.32),.63);
 fixed3 stone=tex2D(_RockTex,IN.worldPos.xz*.19).rgb;
 float woodland=smoothstep(178,232,IN.worldPos.z)*.30+smoothstep(178,245,-IN.worldPos.x)*.25;
 o.Albedo=lerp(grass,stone,rock)*lerp(.72,1.12,noise)*(1-woodland);
 o.Normal=lerp(UnpackNormal(tex2D(_BumpMap,uv)),UnpackNormal(tex2D(_RockNormal,IN.worldPos.xz*.19)),rock);
 o.Smoothness=.08; o.Occlusion=.92; }
 ENDCG
 } Fallback "Diffuse"
}
