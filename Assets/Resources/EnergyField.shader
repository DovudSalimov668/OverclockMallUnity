// A dome of energy: clear in the middle, bright at the edge and where it touches the floor, the walls and the table.
Shader "Overclock Mall/Energy Field"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.1, 0.75, 1, 1)
        _Power ("Power", Range(0, 1)) = 1
        _Hit ("Hit", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Power, _Hit;
            CBUFFER_END

            struct Input { float4 place : POSITION; float3 normal : NORMAL; };
            struct Output { float4 screen : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; float up : TEXCOORD2; };

            Output Vert(Input input)
            {
                Output output;
                output.world = TransformObjectToWorld(input.place.xyz);
                output.screen = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.up = input.place.y * 2; // 0 at the floor, 1 at the top
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                half facing = abs(dot(normalize(input.normal), normalize(GetWorldSpaceViewDir(input.world))));
                float behind = LinearEyeDepth(LoadSceneDepth(uint2(input.screen.xy)), _ZBufferParams);
                half touch = saturate(1 - abs(behind - input.screen.w) * 4);
                half wave = pow(saturate(sin(input.up * 14 - _Time.y * 2.5)), 12) * 0.10; // rings that climb up
                half strength = pow(1 - facing, 3) * 0.45 + touch * touch * 0.9 + wave + 0.02 + _Hit * 0.35;
                strength *= saturate((_Power * 1.15 - input.up) * 8); // it grows out of the floor
                return half4(_Color.rgb * strength * _Color.a, 1);
            }
            ENDHLSL
        }
    }
}
