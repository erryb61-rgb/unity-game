Shader "FujiBoxing/V4 Quiet Spring Clouds"
{
    Properties { _Color("Cloud light",Color)=(.92,.96,1,.17) }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" }
        ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            float hash21(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise21(float2 p){float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash21(k),hash21(k+float2(1,0)),f.x),lerp(hash21(k+float2(0,1)),hash21(k+1),f.x),f.y);}
            v2f vert(appdata v){v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float2 sample=i.uv*4.4+i.world.xz*.004;
                float coarse=noise21(sample+7),fine=noise21(sample*2.9+31);
                float2 q=(i.uv-.5)*2+float2(noise21(sample+19)-.5,coarse-.5)*.34;
                float2 a=(q-float2(-.43,-.10))*float2(2.6,2.8);
                float2 b=(q-float2(.00,.13))*float2(2.4,2.2);
                float2 c=(q-float2(.43,-.03))*float2(2.8,2.9);
                float2 d=(q-float2(-.03,-.17))*float2(1.8,4.0);
                float density=.58*exp(-dot(a,a))+.85*exp(-dot(b,b))+.53*exp(-dot(c,c))+.27*exp(-dot(d,d));
                // Continuous density instead of a saturated oval: fine broken wisps remain
                // translucent even through the thickest lobe, with distinct world-space warp.
                float alpha=(1-exp(-density*.76))*(.26+.47*coarse+.27*fine);
                float border=smoothstep(0,.13,i.uv.x)*smoothstep(0,.13,1-i.uv.x)*smoothstep(0,.17,i.uv.y)*smoothstep(0,.17,1-i.uv.y);
                return fixed4(_Color.rgb,alpha*border*_Color.a);
            }
            ENDCG
        }
    }
}
