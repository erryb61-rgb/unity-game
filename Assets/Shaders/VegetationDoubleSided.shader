Shader "Fuji/Vegetation Double Sided"
{
    Properties
    {
        _MainTex ("Foliage and petal texture", 2D) = "white" {}
        _Color ("Natural tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.36
        _Wind ("Breeze", Range(0,0.3)) = 0.07
        _Translucency ("Leaf transmission", Range(0,0.3)) = 0.075
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        LOD 200
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert alphatest:_Cutoff
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Wind;
        half _Translucency;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void vert(inout appdata_full v)
        {
            float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
            float sway = sin(w.x*0.19+w.z*0.13+_Time.y*1.1) + 0.4*sin(w.z*0.61+_Time.y*1.9);
            v.vertex.x += sway * _Wind * v.color.a;
            v.vertex.z += cos(w.x*0.21+_Time.y*1.3) * _Wind * 0.35 * v.color.a;
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb * IN.color.rgb;
            o.Metallic = 0;
            o.Smoothness = 0.10;
            o.Occlusion = 1;
            o.Emission = c.rgb * IN.color.rgb * _Translucency;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
