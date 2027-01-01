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
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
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
            float hash21(float2 p)
            {
                p=frac(p*float2(123.34,345.45));p+=dot(p,p+34.345);return frac(p.x*p.y);
            }
            half4 frag(v2f i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n=normalize(i.normal),v=normalize(UnityWorldSpaceViewDir(i.world));
                float facing=saturate(dot(n,v));
                float fresnel=pow(1-facing,2.35);
                float softRim=pow(1-facing,3.2);
                float rim=pow(1-facing,7.0);
                float3 cameraRight=UNITY_MATRIX_V[0].xyz;
                float3 cameraUp=UNITY_MATRIX_V[1].xyz;
                float2 curved=float2(dot(n,cameraRight),dot(n,cameraUp));
                float top=saturate(curved.y*.55+.5);
                float3 tint=max(_Color.rgb,float3(.001,.001,.001));

                // A small elongated softbox and separate pin glint replace the old
                // round white patch. Both are view-relative and keep the base hue.
                float2 highlight=curved-float2(-.37,.49);
                float2 stretched=float2(highlight.x*.965+highlight.y*.262,-highlight.x*.262+highlight.y*.965)/float2(.245,.052);
                float reflection=exp(-dot(stretched,stretched)*1.65)*smoothstep(.28,.62,facing);
                float pin=exp(-dot((curved-float2(-.49,.54))/.026,(curved-float2(-.49,.54))/.026)*2.0);
                float lower=exp(-pow((curved.y+.54)/.085,2))*smoothstep(.08,.65,facing);
                float skyBand=pow(saturate(curved.y*.50+.50),5);

                // Low-amplitude flowing volume cues suggest an inner nebula while
                // leaving the middle transparent enough to read the real landscape.
                float time=_Time.y*.20;
                float flow=sin(curved.x*10.0+curved.y*5.5+sin(curved.y*8.0-time)*1.5+time);
                float cloud=sin(curved.y*11.0-curved.x*4.4+sin(curved.x*6.0+time*.7)*1.6-time*.65);
                float nebula=pow(saturate(flow*.26+cloud*.23+.36),2.2)*smoothstep(.12,.75,facing);
                float core=exp(-dot(curved-float2(.10,-.08),curved-float2(.10,-.08))*11.0)*facing;
                float2 starUv=i.uv*float2(26,14);
                float2 starCell=floor(starUv),starLocal=frac(starUv);
                float seed=hash21(starCell),seedY=hash21(starCell+19.19);
                float2 starOffset=starLocal-(float2(seed,seedY)*.6+.2);
                float starDistance=length(starOffset);
                float starAa=max(fwidth(starDistance),.018);
                float stars=(1-smoothstep(.035,.035+starAa,starDistance))*step(.966,seed)*facing;
                stars*=.78+.22*sin(seed*23.0+_Time.y*.7);

                // The previous honeycomb is retained only as a faint dark etching.
                float2 p=i.uv*float2(19,10);
                float2 period=float2(1,1.73205);
                float2 a=frac(p/period)*period-period*.5;
                float2 b=frac((p-period*.5)/period)*period-period*.5;
                float2 gv=dot(a,a)<dot(b,b)?a:b;
                float dist=max(dot(abs(gv),float2(.5,.866025)),abs(gv.x));
                float aa=max(fwidth(dist),.006);
                float cell=1-smoothstep(.006,.006+aa,abs(dist-.5));
                cell*=smoothstep(.10,.45,facing);
                float3 body=tint*(.39+top*.28+nebula*.42+core*.12);
                body*=1-cell*.055;
                body+=tint*skyBand*.085;
                body+=lerp(tint,float3(.36,.52,.63),.18)*lower*.16;
                body+=lerp(tint,float3(.95,.98,1),.63)*(reflection*.46+pin*.42);
                body+=lerp(tint,float3(.84,.96,1),.34)*stars*.72;
                // Bright, strongly colored edges preserve red/blue/green identity.
                // The existing pooled atmosphere quad provides the faint outer glow.
                body+=lerp(tint,float3(.74,.91,1),.17)*(softRim*.34+rim*.72);
                float alpha=saturate(.28+nebula*.075+core*.045+fresnel*.64+reflection*.12+pin*.17)*_Color.a;
                return half4(body,alpha);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
