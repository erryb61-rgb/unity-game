Shader "FujiBoxing/V51 Holy"
{
    Properties { _Color("Bounded gold tint",Color)=(1,.7,.2,.1) _Mode("Column / feather / ring",Float)=0 [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth comparison",Float)=4 }
    SubShader
    {
        Tags { "Queue"="Transparent+23" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One ZWrite Off ZTest [_ZTest] Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            half4 _Color;float _Mode;
            struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata input)
            {
                v2f output;UNITY_SETUP_INSTANCE_ID(input);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position=UnityObjectToClipPos(input.vertex);output.uv=input.uv;output.color=input.color;return output;
            }
            half4 frag(v2f input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float u=abs(input.uv.x-.5)*2,v=input.uv.y,shape=1;
                float3 color=_Color.rgb*input.color.rgb;
                if(_Mode<.5)
                {
                    shape=pow(saturate(1-u),1.65)*smoothstep(0,.14,v)*(1-smoothstep(.76,1,v));
                    color*=.82+.18*pow(saturate(1-u),8);
                }
                else if(_Mode<1.5)
                {
                    float shaft=pow(saturate(1-u),19);
                    float barb=.67+.33*saturate(sin((v-u*.14)*72));
                    shape=smoothstep(0,.055,v)*(1-smoothstep(.92,1,v))*barb;
                    color=lerp(color,float3(1,.97,.78),shaft*.76);
                }
                else shape=pow(saturate(1-abs(input.uv.y-.5)*2),1.3);
                return half4(color,_Color.a*input.color.a*shape);
            }
            ENDCG
        }
    }
    Fallback Off
}
