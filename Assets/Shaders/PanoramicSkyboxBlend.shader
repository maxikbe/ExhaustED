Shader "Custom/CubemapSkyboxBlend"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (0.5, 0.5, 0.5, 1)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _DayTex ("Day Skybox (Cubemap)", Cube) = "grey" {}
        [NoScaleOffset] _NightTex ("Night Skybox (Cubemap)", Cube) = "black" {}
        _Blend ("Day to Night Blend", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            samplerCUBE _DayTex;
            samplerCUBE _NightTex;
            half4 _DayTex_HDR;
            half4 _NightTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            half _Blend;

            float3 RotateAroundYInDegrees(float3 vertex, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float sina, cosa;
                sincos(alpha, sina, cosa);
                float2x2 m = float2x2(cosa, -sina, sina, cosa);
                return float3(mul(m, vertex.xz), vertex.y).xzy;
            }

            struct appdata_t
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);
                o.vertex = UnityObjectToClipPos(rotated);
                o.texcoord = v.vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half4 dayTex = texCUBE(_DayTex, i.texcoord);
                half4 nightTex = texCUBE(_NightTex, i.texcoord);

                half3 dayCol = DecodeHDR(dayTex, _DayTex_HDR);
                half3 nightCol = DecodeHDR(nightTex, _NightTex_HDR);

                half3 blended = lerp(dayCol, nightCol, _Blend);
                blended *= _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure;

                return half4(blended, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}