// a flat colored ring around an object that also shows through walls
Shader "Clockwork Heist/Outline"
{
    Properties
    {
        _Color ("Color", Color) = (0.55, 0.82, 1, 1)
        _RimWidth ("Rim Width", Range(0, 1)) = 0.45
        _MinAngle ("Min Size", Float) = 0.012
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+100" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }

            // drawn over everything so walls never hide it
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _RimWidth;
                float _MinAngle;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 toCameraWS : TEXCOORD1;
            };

            // grows the mesh with distance so far away it still covers a few screen pixels
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float size = max(length(positionWS - center), 0.0001);
                float wanted = distance(center, GetCameraPositionWS()) * _MinAngle;
                positionWS = center + (positionWS - center) * max(1, wanted / size);

                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.toCameraWS = GetCameraPositionWS() - positionWS;
                return output;
            }

            // only the part near the edge as seen from the camera shows so it reads as a ring
            half4 Frag(Varyings input) : SV_Target
            {
                float facing = saturate(dot(normalize(input.normalWS), normalize(input.toCameraWS)));
                clip(_RimWidth - facing);
                return _Color;
            }
            ENDHLSL
        }
    }
}