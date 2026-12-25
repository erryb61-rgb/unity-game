Shader "Fuji/Foliage" {
 Properties { _MainTex("Foliage RGBA",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _Cutoff("Alpha Cutoff",Range(0,1))=.36 }
 SubShader { Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"} Cull Off LOD 200
 CGPROGRAM
 #pragma surface surf Standard alphatest:_Cutoff addshadow fullforwardshadows vertex:vert
 #pragma target 3.0
 sampler2D _MainTex;fixed4 _Color;
 struct Input{float2 uv_MainTex;float3 worldPos;};
 void vert(inout appdata_full v){float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;v.vertex.x+=sin(_Time.y*.8+w.x*.11+w.z*.13)*.025*v.texcoord.y;}
 void surf(Input IN,inout SurfaceOutputStandard o){fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;o.Albedo=c.rgb;o.Alpha=c.a;o.Smoothness=.07;o.Occlusion=.9;o.Emission=c.rgb*.045;}
 ENDCG
 } Fallback "Transparent/Cutout/Diffuse"
}
