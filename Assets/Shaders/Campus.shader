// For the campus. The mesh brings a color for every corner, the picture lies on top of it. Furniture is
// drawn many times with one mesh: where the mesh has alpha 1, the color of the single chair is mixed in.
Shader "Overclock Mall/Campus"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        _BaseMap("Picture", 2D) = "white" {}
        [NoScaleOffset] _BumpMap("Bumps", 2D) = "bump" {}
        _BumpScale("Bump strength", Range(0, 2)) = 1
        _Smoothness("Smoothness", Range(0, 1)) = 0.4
        _Metallic("Metal", Range(0, 1)) = 0
        [NoScaleOffset] _EmissionMap("Its own light", 2D) = "white" {}
        [HDR] _EmissionColor("Its own light, color", Color) = (0, 0, 0, 1)
        _Cutoff("Holes where the picture is clearer than this", Range(0, 1)) = 0
        _Sway("How far the wind moves it", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Hidden side", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half _BumpScale, _Smoothness, _Metallic, _Cutoff;
            float _Sway;
        CBUFFER_END

        TEXTURE2D(_BaseMap);     SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);     SAMPLER(sampler_BumpMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        UNITY_INSTANCING_BUFFER_START(PerThing)
            UNITY_DEFINE_INSTANCED_PROP(half4, _Tint)
        UNITY_INSTANCING_BUFFER_END(PerThing)

        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            half3 normalWS : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        // The higher up, the more the wind moves it.
        float3 InTheWind(float3 local)
        {
            float3 world = TransformObjectToWorld(local);
            float swing = sin(_Time.y * 1.5 + world.x * 0.6 + world.z * 0.4 + local.y * 0.8) * _Sway * max(local.y, 0);
            return world + float3(swing, 0, swing * 0.6);
        }

        Varyings Vertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionWS = InTheWind(input.position.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normal);
            half3 paint = input.color.rgb;
            #ifdef UNITY_INSTANCING_ENABLED
                half4 tint = UNITY_ACCESS_INSTANCED_PROP(PerThing, _Tint);
                paint = lerp(paint, paint * tint.rgb, tint.a * input.color.a);
            #endif
            output.color = half4(pow(abs(paint), 2.2), 1);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            return output;
        }

        void CutHoles(Varyings input)
        {
            if (_Cutoff > 0) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff);
        }

        half3 BumpyNormal(Varyings input)
        {
            half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
            // Which way the picture runs over the surface comes from the neighboring pixels, so the meshes don't have to store it.
            float3 dx = ddx(input.positionWS), dy = ddy(input.positionWS), normal = normalize(input.normalWS);
            float2 ux = ddx(input.uv), uy = ddy(input.uv);
            float3 a = cross(dy, normal), b = cross(normal, dx);
            float3 right = a * ux.x + b * uy.x, up = a * ux.y + b * uy.y;
            float size = max(dot(right, right), dot(up, up));
            if (size < 1e-20) return normal;
            size = rsqrt(size);
            return normalize(right * size * bump.x + up * size * bump.y + normal * bump.z);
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
                CutHoles(input);
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * input.color.rgb * _BaseColor.rgb;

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
                surface.albedo = color;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb * input.color.rgb;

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

            Varyings ShadowVertex(Attributes input)
            {
                Varyings output = Vertex(input);
                float3 position = output.positionWS, normal = TransformObjectToWorldNormal(input.normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - position);
                #else
                    float3 toLight = _LightDirection;
                #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, normal, toLight)));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target { CutHoles(input); return 0; }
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
            half Fragment(Varyings input) : SV_Target { CutHoles(input); return input.positionCS.z; }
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
            half4 Fragment(Varyings input) : SV_Target { CutHoles(input); return half4(PackNormalWSToTexture(normalize(input.normalWS)), 0); }
            ENDHLSL
        }
    }
}
