Shader "OrbitCourse/SpaceSkybox"
{
    Properties
    {
        _Background ("Background", Color) = (0.0007, 0.001, 0.003, 1)
        _Brightness ("Star brightness", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            CBUFFER_START(UnityPerMaterial)
                float4 _Background;
                float _Brightness;
            CBUFFER_END
            float Hash(float3 value)
            {
                return frac(sin(dot(value, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = TransformObjectToWorldDir(input.positionOS.xyz);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float3 axis = abs(direction);
                float2 uv;
                float face;
                if (axis.x >= axis.y && axis.x >= axis.z)
                {
                    uv = direction.yz / axis.x;
                    face = direction.x > 0 ? 0 : 1;
                }
                else if (axis.y >= axis.z)
                {
                    uv = direction.xz / axis.y;
                    face = direction.y > 0 ? 2 : 3;
                }
                else
                {
                    uv = direction.xy / axis.z;
                    face = direction.z > 0 ? 4 : 5;
                }
                float2 grid = (uv * 0.5 + 0.5) * 700;
                float3 cell = float3(floor(grid), face);
                float seed = Hash(cell);
                float2 center = 0.2 + 0.6 * float2(Hash(cell + 17), Hash(cell + 39));
                float radius = lerp(0.06, 0.18, Hash(cell + 61));
                float distance = length(frac(grid) - center);
                float aa = max(length(fwidth(grid)) * 0.35, 0.01);
                float disk = 1 - smoothstep(max(0, radius - aa), radius + aa, distance);
                // Limit the brightness of stars smaller than a screen pixel.
                float coverage = saturate(radius * radius / max(aa * aa, 0.0001));
                float star = step(0.9985, seed) * disk * coverage;
                float3 tint = lerp(float3(0.65, 0.8, 1), float3(1, 0.88, 0.68), Hash(cell + 89));
                float brightness = lerp(0.65, 2.2, Hash(cell + 103));
                return half4(_Background.rgb + tint * star * brightness * _Brightness, 1);
            }
            ENDHLSL
        }
    }
}
