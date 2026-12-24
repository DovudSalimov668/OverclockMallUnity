// A ghost made of light: bright at the edges, thin in the middle. It adds its color to what is behind it.
Shader "Overclock Mall/Afterimage"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0, 1, 1, 1)
        _Edge ("Edge", Range(0.5, 6)) = 1.8
        _Fill ("Fill", Range(0, 1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Edge, _Fill;
            CBUFFER_END

            struct Input { float4 place : POSITION; float3 normal : NORMAL; };
            struct Output { float4 screen : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; };

            Output Vert(Input input)
            {
                Output output;
                output.world = TransformObjectToWorld(input.place.xyz);
                output.screen = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                half facing = saturate(dot(normalize(input.normal), normalize(GetWorldSpaceViewDir(input.world))));
                half strength = pow(1 - facing, _Edge) + _Fill;
                strength *= 0.85 + 0.15 * sin(input.world.y * 160); // fine lines, as on an old screen
                return half4(_Color.rgb * strength * _Color.a, 1);
            }
            ENDHLSL
        }
    }
}
