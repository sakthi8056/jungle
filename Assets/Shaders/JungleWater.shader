Shader "JungleQuest/TropicalWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.14, 0.56, 0.52, 0.78)
        _DeepColor ("Deep Color", Color) = (0.04, 0.24, 0.28, 0.92)
        _FoamColor ("Foam Color", Color) = (0.85, 0.95, 0.94, 0.85)
        _BumpMap ("Ripple Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0.0, 2.0)) = 0.65
        _WaveSpeed ("Wave Speed", Vector) = (0.05, 0.12, -0.04, 0.09)
        _Tiling ("Ripple Tiling", Float) = 6.0
        _SpecularPower ("Specular Power", Range(8.0, 128.0)) = 48.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float4 _WaveSpeed;
                float _NormalStrength;
                float _Tiling;
                float _SpecularPower;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 wp = TransformObjectToWorld(IN.positionOS.xyz);
                wp.y += sin(wp.x * 0.7 + _Time.y * 1.4) * 0.05 + cos(wp.z * 0.6 + _Time.y * 1.1) * 0.04;

                OUT.worldPos = wp;
                OUT.positionCS = TransformWorldToHClip(wp);
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv * _Tiling;
                OUT.fogCoord = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv1 = IN.uv + _WaveSpeed.xy * _Time.y;
                float2 uv2 = IN.uv * 1.35 + _WaveSpeed.zw * _Time.y;

                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv1), _NormalStrength);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv2), _NormalStrength * 0.7);
                half3 normalWS = normalize(half3(n1.x + n2.x, 1.0, n1.y + n2.y));

                float3 viewDir = normalize(GetCameraPositionWS() - IN.worldPos);
                float fresnel = pow(saturate(1.0 - dot(viewDir, normalWS)), 3.0);

                half4 baseCol = lerp(_DeepColor, _ShallowColor, saturate(fresnel * 1.2 + 0.25));

                Light mainLight = GetMainLight();
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(normalWS, halfVec)), _SpecularPower) * 0.85;
                float ndl = saturate(dot(normalWS, mainLight.direction) * 0.5 + 0.5);

                float foamWave = smoothstep(0.62, 0.92, sin(IN.worldPos.x * 1.8 + IN.worldPos.z * 1.2 + _Time.y * 2.2) * 0.5 + 0.5);
                half3 color = baseCol.rgb * (mainLight.color * ndl * 0.85 + 0.35);
                color = lerp(color, _FoamColor.rgb, foamWave * 0.16);
                color += mainLight.color * spec;
                color = MixFog(color, IN.fogCoord);

                return half4(color, lerp(_DeepColor.a, _ShallowColor.a, fresnel));
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
