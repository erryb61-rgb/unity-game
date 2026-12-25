Shader "FujiBoxing/EnergySphere"
{
    Properties
    {
        _Color ("Energy color", Color) = (0.1,0.4,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+15" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            fixed4 _Color;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);o.uv=v.uv;return o;
            }
            half4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.normal),v=normalize(UnityWorldSpaceViewDir(i.world));
                float3 light=normalize(UnityWorldSpaceLightDir(i.world));
                float lambert=saturate(dot(n,light));
                float facing=saturate(dot(n,v));float fresnel=pow(1-facing,2.9);
                float3 halfDir=normalize(light+v);
                float spec=pow(saturate(dot(n,halfDir)),68);
                // A fine honeycomb follows the actual sphere UVs and catches the rim light.
                float2 p=i.uv*float2(27,14);
                float2 period=float2(1,1.73205);
                float2 a=fmod(p,period)-period*.5;
                float2 b=fmod(p-period*.5,period)-period*.5;
                float2 gv=dot(a,a)<dot(b,b)?a:b;
                float dist=max(dot(abs(gv),float2(.5,.866025)),abs(gv.x));
                float cell=smoothstep(.452,.482,dist);
                float3 base=_Color.rgb*(.23+.70*lambert);
                base+=_Color.rgb*(fresnel*1.30+cell*.105);
                base+=float3(.74,.88,1)*(fresnel*.29+spec*1.25);
                base+=_Color.rgb*.12*pow(facing,4);
                return half4(base,1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
