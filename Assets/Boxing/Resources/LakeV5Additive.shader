Shader "FujiBoxing/V5 Additive"
{
    Properties { _MainTex("Procedural soft point or diamond",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth comparison",Float)=4 }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha One ZWrite Off ZTest [_ZTest] Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;float4 _MainTex_ST;half4 _Color;
            v2f vert(appdata input)
            {
                v2f output;UNITY_SETUP_INSTANCE_ID(input);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position=UnityObjectToClipPos(input.vertex);output.uv=TRANSFORM_TEX(input.uv,_MainTex);output.color=input.color;return output;
            }
            half4 frag(v2f input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 source=tex2D(_MainTex,input.uv);
                return half4(source.rgb*_Color.rgb*input.color.rgb,source.a*_Color.a*input.color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
