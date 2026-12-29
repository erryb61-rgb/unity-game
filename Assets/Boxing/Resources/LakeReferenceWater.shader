Shader "FujiBoxing/ReferenceWater"
{
    Properties
    {
        _DeepColor ("Deep Water", Color) = (0.022,0.105,0.16,1)
        _ShallowColor ("Shallow Water", Color) = (0.12,0.28,0.25,1)
        _ReflectionTex ("Planar Reflection", 2D) = "gray" {}
        _WaveStrength ("Ripple Strength", Range(0,1)) = 0.32
        _ReflectionStrength ("Reflection Strength", Range(0,1)) = 0.8
        _WaterDepth ("Absorption Depth", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Opaque" "IgnoreProjector"="True" }
        LOD 300
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZWrite On
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _ReflectionTex;
            float4 _ReflectionTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _DeepColor, _ShallowColor;
            float _WaveStrength, _ReflectionStrength, _WaterDepth;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 screen : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screen = ComputeScreenPos(o.pos);
                o.eyeDepth = -UnityObjectToViewPos(v.vertex).z;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float2 RippleGradient(float2 p)
            {
                float t = _Time.y;
                float2 g = 0;
                g += float2(0.85,0.53) * cos(dot(p,float2(0.85,0.53))*2.8 + t*1.15) * 0.45;
                g += float2(-0.38,0.92) * cos(dot(p,float2(-0.38,0.92))*5.7 - t*1.55) * 0.24;
                g += float2(0.97,-0.21) * cos(dot(p,float2(0.97,-0.21))*11.4 + t*2.05) * 0.13;
                g += float2(-0.72,-0.69) * cos(dot(p,float2(-0.72,-0.69))*20.6 - t*2.4) * 0.07;
                return g;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 ripple = RippleGradient(i.world.xz);
                float3 normal = normalize(float3(-ripple.x * _WaveStrength, 1.0, -ripple.y * _WaveStrength));
                float3 view = normalize(_WorldSpaceCameraPos.xyz - i.world);
                float facing = saturate(dot(normal, view));
                float fresnel = 0.06 + 0.94 * pow(1.0 - facing, 4.0);

                float2 uv = i.screen.xy / i.screen.w;
                float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen)));
                float depth = max(0.0, sceneDepth - i.eyeDepth);
                float deep = saturate(1.0 - exp(-depth / max(_WaterDepth, 0.1)));
                float3 bodyColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, deep);

                float2 reflectUv = uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_ReflectionTex_TexelSize.y < 0.0) reflectUv.y = 1.0 - reflectUv.y;
                #endif
                reflectUv += ripple * (0.0014 + (1.0 - facing)*0.0025) * _WaveStrength;
                float2 blur = float2(0.0007, 0.0012);
                float3 reflection = tex2D(_ReflectionTex, saturate(reflectUv)).rgb * .50;
                reflection += (tex2D(_ReflectionTex, saturate(reflectUv + blur)).rgb + tex2D(_ReflectionTex, saturate(reflectUv - blur)).rgb) * .25;
                float reflectionAmount = _ReflectionStrength * lerp(0.14, 0.72, fresnel);
                float3 color = lerp(bodyColor, reflection, reflectionAmount);
                color += float3(.035,.065,.095) * fresnel;

                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 halfDir = normalize(lightDir + view);
                float highlight = pow(saturate(dot(normal, halfDir)), 360.0);
                color += _LightColor0.rgb * highlight * 0.30;
                float shoreline = 1.0 - smoothstep(0.0,0.48,depth);
                float shoreNoise = sin(i.world.x*8.0 + ripple.x*6.0) * sin(i.world.z*7.0 + _Time.y);
                color = lerp(color, float3(0.29,0.35,0.29), shoreline * (0.12 + shoreNoise*0.025));
                float4 result = float4(color,1.0);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }
    Fallback Off
}
