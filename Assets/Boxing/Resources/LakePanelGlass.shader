Shader "FujiBoxing/PanelGlass"
{
    Properties
    {
        _Color ("Glass tint", Color) = (.28,.43,.62,.12)
        _EdgeColor ("Pearl edge", Color) = (.7,.86,1,.2)
        _Plate ("Slate plate", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color, _EdgeColor; float _Plate;
            v2f vert(appdata v) { v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=saturate(i.uv);
                float edge=min(min(uv.x,1-uv.x),min(uv.y,1-uv.y));
                float rim=pow(saturate(1-edge*30),3);
                float upper=pow(uv.y,3);
                float reflection=exp(-pow((uv.y-(.83+.11*uv.x))*26,2));
                float diagonal=exp(-pow((uv.x*.22+uv.y-.90)*12,2));
                float3 tint=_Color.rgb*lerp(.69,1.18,uv.y);
                tint+=_EdgeColor.rgb*(rim*.22+reflection*.13+diagonal*.025)*(1-_Plate*.65);
                float alpha=_Color.a+rim*_EdgeColor.a+upper*.022+reflection*.023;
                alpha=lerp(alpha,_Color.a+rim*.08+upper*.04,_Plate);
                return fixed4(tint,saturate(alpha));
            }
            ENDCG
        }
    }
}
