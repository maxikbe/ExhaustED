Shader "Custom/UnlitTest"
{
    Properties
    {
        [HDR] [MainColor] _BaseColor("Base / Glow Color", Color) = (1, 0.9, 0.2, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _PulseSpeed("Pulse Speed", Float) = 4.0
        _MinIntensity("Min Brightness", Range(0, 5)) = 0.6
        _MaxIntensity("Max Brightness", Range(0, 10)) = 2.5
        _FresnelPower("Edge Shine Sharpness", Range(0.5, 8.0)) = 2.5
        _ShineStrength("Edge Shine Strength", Range(0, 5)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float _PulseSpeed;
                float _MinIntensity;
                float _MaxIntensity;
                float _FresnelPower;
                float _ShineStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                float pulse = sin(_Time.y * _PulseSpeed) * 0.5 + 0.5;
                float intensity = lerp(_MinIntensity, _MaxIntensity, pulse);

                float3 normal = normalize(IN.normalWS);
                float3 viewDir = normalize(IN.viewDirWS);
                float fresnel = pow(1.0 - saturate(dot(normal, viewDir)), _FresnelPower);

                half3 finalColor = (texColor.rgb * intensity) + (_BaseColor.rgb * fresnel * _ShineStrength * intensity);
                return half4(finalColor, texColor.a);
            }
            ENDHLSL
        }
    }
}