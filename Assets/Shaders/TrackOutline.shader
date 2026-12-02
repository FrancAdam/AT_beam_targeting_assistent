Shader "Custom/TrackOutline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 0.92, 0.1, 1)
        _Thickness ("Thickness (world units)", Float) = 0.03
        [Toggle] _PositionBased ("Expand From Center (for cubes)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" }

        Pass
        {
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float _Thickness;
                float _PositionBased;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                float3 centerDirWS = normalize(TransformObjectToWorldDir(IN.positionOS.xyz));
                float3 dir = normalize(lerp(normalWS, centerDirWS, _PositionBased));

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz) + dir * _Thickness;
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}