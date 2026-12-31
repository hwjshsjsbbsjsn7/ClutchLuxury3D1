Shader "ClutchLuxury3D/URP/PlanarWetAsphalt"
{
    Properties
    {
        _BaseMap ("Asphalt Albedo", 2D) = "gray" {}
        _BaseColor ("Asphalt Tint", Color) = (0.14, 0.16, 0.2, 1)
        _DrySmoothness ("Dry Smoothness", Range(0, 1)) = 0.22
        _WetSmoothness ("Wet Puddle Smoothness", Range(0, 1)) = 0.96
        _PuddleScale ("Puddle Noise Scale", Range(0.02, 1.0)) = 0.14
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 250

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float _RoadWetness; // Driven globally by DynamicWeatherController

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _DrySmoothness;
                half _WetSmoothness;
                half _PuddleScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                float2 pUV = IN.positionWS.xz * _PuddleScale;
                half puddleMask = saturate((sin(pUV.x) * cos(pUV.y) * 0.5h + 0.5h) * _RoadWetness * 1.4h);

                // Darken wet asphalt realistically
                albedo *= lerp(1.0h, 0.42h, puddleMask);

                // Animated raindrop ripple perturbation
                float3 N = normalize(IN.normalWS);
                half ripple = sin(length(frac(IN.positionWS.xz * 0.8h) - 0.5h) * 28.0h - _Time.y * 8.0h) * 0.03h * puddleMask;
                N = normalize(N + float3(ripple, 0.0h, ripple));

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(N, normalize(mainLight.direction)));
                half smoothness = lerp(_DrySmoothness, _WetSmoothness, puddleMask);

                float3 R = reflect(-V, N);
                half3 envRefl = GlossyEnvironmentReflection(R, 1.0h - smoothness, 1.0h);
                half fresnel = pow(1.0h - saturate(dot(N, V)), 4.0h);

                half3 color = albedo * (SampleSH(N) * 0.5h + mainLight.color * NdotL) + envRefl * lerp(0.05h, 0.95h, fresnel) * puddleMask;
                color = MixFog(color, IN.fogCoord);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
