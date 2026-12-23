// For all items, robots and shots. One material draws everything: the third number of the texture
// coordinate says which of 16 surfaces it is (steel, rubber, computer chips, ...), the color of the
// mesh tints it, and its alpha channel says how much it glows (1 = not at all).
Shader "Overclock Mall/Item"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Colors("Colors", 2DArray) = "white" {}
        [NoScaleOffset] _Bumps("Bumps", 2DArray) = "bump" {}
        [NoScaleOffset] _Masks("Metal (red) and smoothness (alpha)", 2DArray) = "white" {}
        _BumpStrength("Bump strength", Range(0, 2)) = 1
        _MetalStrength("Metal strength", Range(0, 1)) = 0.8
        [HDR] _EmissionColor("Its own light", Color) = (0, 0, 0, 1)
        _Glow("How bright LEDs are", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half _BumpStrength;
            half _MetalStrength;
            half _Glow;
        CBUFFER_END

        TEXTURE2D_ARRAY(_Colors); SAMPLER(sampler_Colors);
        TEXTURE2D_ARRAY(_Bumps);  SAMPLER(sampler_Bumps);
        TEXTURE2D_ARRAY(_Masks);  SAMPLER(sampler_Masks);

        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            float4 tangent : TANGENT;
            half4 color : COLOR;
            float3 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            float3 uv : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            half3 normalWS : TEXCOORD2;
            half4 tangentWS : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionWS = TransformObjectToWorld(input.position.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normal);
            output.tangentWS = half4(TransformObjectToWorldDir(input.tangent.xyz), input.tangent.w * GetOddNegativeScale());
            output.color = input.color;
            output.uv = input.uv;
            return output;
        }

        half3 BumpyNormal(Varyings input)
        {
            half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D_ARRAY(_Bumps, sampler_Bumps, input.uv.xy, round(input.uv.z)), _BumpStrength);
            half3 side = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
            return normalize(TransformTangentToWorld(bump, half3x3(input.tangentWS.xyz, side, input.normalWS)));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float layer = round(input.uv.z);
                half4 mask = SAMPLE_TEXTURE2D_ARRAY(_Masks, sampler_Masks, input.uv.xy, layer);
                half3 color = SAMPLE_TEXTURE2D_ARRAY(_Colors, sampler_Colors, input.uv.xy, layer).rgb * input.color.rgb * _BaseColor.rgb;
                half glow = 1 - input.color.a;

                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.positionCS = input.positionCS;
                data.normalWS = BumpyNormal(input);
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                data.bakedGI = SampleSH(data.normalWS);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1, 1, 1, 1);
                data.preExposureMultiplier = GetPreExposureMultiplier();

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = color * (1 - glow);
                surface.metallic = mask.r * _MetalStrength;
                surface.smoothness = mask.a;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = color * _EmissionColor.rgb + _EmissionColor.rgb * 0.35 + input.color.rgb * glow * _Glow;

                // The seven switches: specular setup, highlights, premultiplied alpha, clear coat, shadows, transparent, reflections.
                half3 lit = UniversalFragmentPBR(data, surface, false, true, false, false, true, false, true).rgb;
                return half4(BlendDistanceFog(lit, input.positionCS), 1);
            }
            ENDHLSL
        }

        // Draws the shadow.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection, _LightPosition;

            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 position = TransformObjectToWorld(input.position.xyz), normal = TransformObjectToWorldNormal(input.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - position);
                #else
                    float3 toLight = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, normal, toLight)));
            }

            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }

        // Only how far away it is.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            half Fragment(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        // The same with the direction of the surface, for soft shadows in corners.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            half4 Fragment(Varyings input) : SV_Target { return half4(PackNormalWSToTexture(normalize(input.normalWS)), 0); }
            ENDHLSL
        }
    }
}
