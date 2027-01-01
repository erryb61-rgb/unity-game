Shader "FujiBoxing/EdgeFeedback"
{
    Properties { _Color("Peripheral tint",Color)=(1,.73,.24,0) _EdgeWidth("Edge width",Float)=.045 }
    SubShader
    {
        Tags { "Queue"="Overlay+100" "RenderType"="Transparent" }
        ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;float _EdgeWidth;
            v2f vert(appdata v){v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float distance=min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y));
                float edge=1-smoothstep(0,_EdgeWidth,distance);
                return fixed4(_Color.rgb,_Color.a*edge);
            }
            ENDCG
        }
    }
}
