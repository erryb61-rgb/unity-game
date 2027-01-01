Shader "FujiBoxing/V5 Shell Shard"
{
    Properties
    {
        _Color("Original ball tint",Color)=(.12,.39,1,1)
        _GoldColor("Warm edge gold",Color)=(1,.71,.20,1)
        _EdgeGold("Gold edge transition",Range(0,1))=0
        _GoldAmount("Whole shard gold",Range(0,1))=0
        _Fade("Lifetime opacity",Range(0,1))=1
        _Emission("Restrained edge emission",Range(0,1))=.12
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite On ZTest LEqual Cull Back
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct appdata { float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;fixed4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            UNITY_INSTANCING_BUFFER_START(ShardProperties)
                UNITY_DEFINE_INSTANCED_PROP(float4,_Color)
                UNITY_DEFINE_INSTANCED_PROP(float4,_GoldColor)
                UNITY_DEFINE_INSTANCED_PROP(float,_EdgeGold)
                UNITY_DEFINE_INSTANCED_PROP(float,_GoldAmount)
                UNITY_DEFINE_INSTANCED_PROP(float,_Fade)
                UNITY_DEFINE_INSTANCED_PROP(float,_Emission)
            UNITY_INSTANCING_BUFFER_END(ShardProperties)
            v2f vert(appdata input)
            {
                v2f output;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,output);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position=UnityObjectToClipPos(input.vertex);output.world=mul(unity_ObjectToWorld,input.vertex).xyz;
                output.normal=UnityObjectToWorldNormal(input.normal);output.uv=input.uv;output.color=input.color;return output;
            }
            half4 frag(v2f input):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 original=UNITY_ACCESS_INSTANCED_PROP(ShardProperties,_Color);
                float4 gold=UNITY_ACCESS_INSTANCED_PROP(ShardProperties,_GoldColor);
                float edge=smoothstep(.57,.97,input.color.a);
                float edgeGold=edge*UNITY_ACCESS_INSTANCED_PROP(ShardProperties,_EdgeGold);
                float wholeGold=UNITY_ACCESS_INSTANCED_PROP(ShardProperties,_GoldAmount);
                float3 tint=lerp(original.rgb,gold.rgb,saturate(max(edgeGold,wholeGold)))*input.color.rgb;
                float3 n=normalize(input.normal),view=normalize(UnityWorldSpaceViewDir(input.world));
                float3 key=normalize(view*.72+UNITY_MATRIX_V[1].xyz*.57-UNITY_MATRIX_V[0].xyz*.42);
                float diffuse=saturate(dot(n,normalize(_WorldSpaceLightPos0.xyz)));
                float face=saturate(dot(n,view)),rim=pow(1-face,3.6);
                float specular=pow(saturate(dot(n,key)),42);
                float3 ambient=max(float3(.14,.17,.21),ShadeSH9(float4(n,1))*.35);
                float3 result=tint*(ambient+.24+diffuse*_LightColor0.rgb*.62);
                result+=lerp(tint,float3(1,.96,.85),.68)*specular*.55;
                result+=lerp(tint,gold.rgb,edgeGold)*(rim*.13+edge*.10);
                result+=gold.rgb*edgeGold*UNITY_ACCESS_INSTANCED_PROP(ShardProperties,_Emission);
                float alpha=original.a*UNITY_ACCESS_INSTANCED_PROP(ShardProperties,_Fade);
                clip(alpha-.003);
                return half4(result,alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
