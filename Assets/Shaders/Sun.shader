Shader "OrbitCourse/Sun"
{
    Properties { [HDR] _Color ("Sun color", Color) = (3.5, 1.65, 0.12, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // Keep low-poly faces visible while the whole surface emits light.
                half facets = 0.75 + 0.25 * saturate(dot(normalize(input.normalWS), normalize(float3(1, 2, 1))));
                return half4(_Color.rgb * facets, 1);
            }
            ENDHLSL
        }
    }
}
