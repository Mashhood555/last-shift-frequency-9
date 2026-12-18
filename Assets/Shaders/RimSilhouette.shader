// Dark, readable figure: soft warm key from the desk lamp plus a warm and a cool
// edge light. Unlit, so it never competes for URP's per-object light limit.
Shader "LastShift/RimSilhouette"
{
    Properties
    {
        _BaseColor ("Base", Color) = (0.05, 0.045, 0.045, 1)
        _KeyColor ("Lamp Fill", Color) = (0.12, 0.07, 0.035, 1)
        _WarmRim ("Warm Rim", Color) = (0.85, 0.45, 0.18, 1)
        _CoolRim ("Window Rim", Color) = (0.22, 0.38, 0.62, 1)
        _RimPower ("Rim Tightness", Range(1, 8)) = 3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _KeyColor, _WarmRim, _CoolRim;
                float _RimPower;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));
                float rim = pow(1.0 - saturate(dot(n, v)), _RimPower);

                float key = saturate(dot(n, normalize(float3(0.35, 0.6, 0.7))));
                float warmSide = saturate(dot(n, normalize(float3(0.8, 0.5, 0.35))) + 0.25);
                float coolSide = saturate(dot(n, normalize(float3(-0.8, 0.35, 0.5))) + 0.15);

                half3 col = _BaseColor.rgb + _KeyColor.rgb * key
                          + _WarmRim.rgb * rim * warmSide
                          + _CoolRim.rgb * rim * coolSide;

                return half4(MixFog(col, input.fog), 1.0);
            }
            ENDHLSL
        }
    }
}
