Shader "FujiBoxing/V51 Micro Shell"
{
    Properties { _Boost("Edge emission",Range(0,3))=1.5 }
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest LEqual Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            half _Boost;
            struct appdata { float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;fixed4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata input)
            {
                v2f output;UNITY_SETUP_INSTANCE_ID(input);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position=UnityObjectToClipPos(input.vertex);output.world=mul(unity_ObjectToWorld,input.vertex).xyz;
                output.normal=UnityObjectToWorldNormal(input.normal);output.uv=input.uv;output.color=input.color;return output;
            }
            half4 frag(v2f input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 n=normalize(input.normal),v=normalize(UnityWorldSpaceViewDir(input.world));
                float rim=pow(1-saturate(abs(dot(n,v))),2.0);
                float edge=smoothstep(.34,.49,max(abs(input.uv.x-.5),abs(input.uv.y-.5)));
                float glint=pow(saturate(dot(n,normalize(v+UNITY_MATRIX_V[1].xyz*.50-UNITY_MATRIX_V[0].xyz*.35))),32);
                float3 color=input.color.rgb*(.50+rim*.55+edge*_Boost*.45)+lerp(input.color.rgb,float3(.85,.95,1),.55)*glint*.40;
                float alpha=input.color.a*(.45+edge*.40+rim*.15);
                return half4(color,alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
