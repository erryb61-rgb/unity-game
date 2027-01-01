Shader "FujiBoxing/EnergySphere"
{
    Properties
    {
        _Color ("Energy color", Color) = (0.1,0.4,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite On
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            half4 _Color;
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
                float facing=saturate(dot(n,v));
                float fresnel=pow(1-facing,2.7);
                float softRim=pow(1-facing,3.8);
                float rim=pow(1-facing,8.0);
                float3 cameraRight=UNITY_MATRIX_V[0].xyz;
                float3 cameraUp=UNITY_MATRIX_V[1].xyz;
                // Broad sky reflections, a small highlight and a darker lower reflection
                // describe a luminous glass shell without an expensive per-object GrabPass.
                float3 reflectionLobe=normalize(v*.80+cameraUp*.61-cameraRight*.52);
                float keyLight=saturate(dot(n,normalize(v*.68+cameraUp*.62-cameraRight*.46)));
                float broad=pow(saturate(dot(n,reflectionLobe)),20);
                float glint=pow(saturate(dot(n,reflectionLobe)),88);
                float lowerReflection=pow(saturate(dot(n,normalize(v*.40-cameraUp*.92))),12);
                float skyBand=pow(saturate(dot(n,normalize(v*.23+cameraUp*.97))),7);
                // Larger cells remain readable at the normal first-person training distance.
                float2 p=i.uv*float2(19,10);
                float2 period=float2(1,1.73205);
                float2 a=frac(p/period)*period-period*.5;
                float2 b=frac((p-period*.5)/period)*period-period*.5;
                float2 gv=dot(a,a)<dot(b,b)?a:b;
                float dist=max(dot(abs(gv),float2(.5,.866025)),abs(gv.x));
                float aa=max(fwidth(dist),.006);
                float cell=1-smoothstep(.006,.006+aa,abs(dist-.5));
                cell*=smoothstep(.10,.45,facing);
                float3 tint=pow(max(_Color.rgb,float3(.001,.001,.001)),1.12);
                // A curved light-to-shadow hemisphere, rather than a uniformly
                // filled disc, keeps the original hue while making depth legible.
                float3 body=tint*(.25+.43*keyLight+.11*facing+.20*fresnel);
                body*=1-lowerReflection*.22;
                body+=tint*cell*.13+float3(.15,.23,.31)*cell*.030;
                body+=float3(.34,.55,.76)*skyBand*.07;
                // View-relative upper-left softbox plus its small glossy core.
                body+=lerp(tint,float3(.92,.97,1),.78)*(broad*.34+glint*.66);
                // Soft shoulder and thin bright silhouette both remain confined
                // to the sphere's existing mesh; no diameter or halo expansion.
                body+=lerp(tint,float3(.82,.96,1),.48)*(softRim*.34+rim*.58);
                float alpha=lerp(.94,.99,saturate(fresnel*1.35))*_Color.a;
                return half4(body,alpha);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
