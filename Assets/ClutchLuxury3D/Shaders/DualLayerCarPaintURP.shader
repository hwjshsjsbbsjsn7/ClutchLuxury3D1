Shader "ClutchLuxury3D/URP/DualLayerCarPaint"
{
    Properties
    {
        _BaseColor ("Base Paint Color", Color) = (0.05, 0.18, 0.43, 1)
        _FlakeColor ("Metallic Flake Tint", Color) = (0.65, 0.85, 1.0, 1)
        _ChameleonColor ("Chameleon / Pearl Shift Color", Color) = (0.62, 0.15, 0.88, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0.78
        _Smoothness ("Base Smoothness", Range(0, 1)) = 0.88
        _ClearCoatStrength ("Dual-Layer Clear Coat", Range(0, 1)) = 1.0
        _ClearCoatSmoothness ("Clear Coat Gloss", Range(0, 1)) = 0.96
        _ChameleonStrength ("Pearl / Chameleon Shift", Range(0, 1)) = 0.25
        _FlakeDensity ("Micro Flake Scale", Range(20, 200)) = 95
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FlakeColor;
                half4 _ChameleonColor;
                half _Metallic;
                half _Smoothness;
                half _ClearCoatStrength;
                half _ClearCoatSmoothness;
                half _ChameleonStrength;
                half _FlakeDensity;
            CBUFFER_END

            half HashFlake(float3 p)
            {
                p = frac(p * 0.3183099h + 0.1h);
                p *= 17.0h;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float NdotV = saturate(dot(N, V));

                // Fresnel-driven Pearlescent / Chameleon coat shift
                half fresnel = pow(1.0h - NdotV, 3.2h);
                half3 baseAlbedo = lerp(_BaseColor.rgb, _ChameleonColor.rgb, fresnel * _ChameleonStrength);

                // Procedural metallic paint micro-flakes
                half flake = step(0.84h, HashFlake(floor(IN.positionWS * _FlakeDensity)));
                baseAlbedo = lerp(baseAlbedo, _FlakeColor.rgb, flake * _Metallic * 0.22h);

                // Main directional light + Clear Coat specular lobe
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                half NdotL = saturate(dot(N, L));
                half NdotH = saturate(dot(N, H));

                half baseSpecPow = lerp(16.0h, 180.0h, _Smoothness);
                half clearCoatPow = lerp(64.0h, 512.0h, _ClearCoatSmoothness);

                half3 diffuse = baseAlbedo * (1.0h - _Metallic * 0.65h) * mainLight.color * NdotL;
                half3 baseSpec = lerp(half3(0.04h, 0.04h, 0.04h), baseAlbedo, _Metallic) * pow(NdotH, baseSpecPow) * mainLight.color;
                half3 clearCoatSpec = half3(1.0h, 1.0h, 1.0h) * pow(NdotH, clearCoatPow) * _ClearCoatStrength * mainLight.color;

                // Environment reflection probe sampling for photorealistic clear-coat
                float3 R = reflect(-V, N);
                half3 envRefl = GlossyEnvironmentReflection(R, 1.0h - _ClearCoatSmoothness, 1.0h);
                half3 clearCoatEnv = envRefl * lerp(0.08h, 0.95h, fresnel) * _ClearCoatStrength;

                half3 ambient = SampleSH(N) * baseAlbedo * 0.45h;
                half3 color = ambient + diffuse + baseSpec + clearCoatSpec + clearCoatEnv;
                color = MixFog(color, IN.fogCoord);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
