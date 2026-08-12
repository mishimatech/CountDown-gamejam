Shader "ClockTower/Toon Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor]   _BaseColor("Base Color", Color) = (1, 1, 1, 1)

        [Space(8)][Header(Toon Ramp)][Space(4)]
        _ShadeColor("Shade Color", Color) = (0.38, 0.42, 0.55, 1)
        _RampSteps("Ramp Steps", Range(1, 8)) = 2
        _RampSmoothness("Band Softness", Range(0, 1)) = 0.03
        _RampOffset("Ramp Offset", Range(-1, 1)) = 0
        _GIStrength("Ambient / GI Strength", Range(0, 2)) = 1

        [Space(8)][Header(Specular)][Space(4)]
        [Toggle(_TOON_SPECULAR)] _SpecularEnabled("Enable Specular", Float) = 1
        _SpecularColor("Specular Color", Color) = (1, 1, 1, 1)
        _SpecularSize("Specular Size", Range(0, 1)) = 0.12
        _SpecularSmoothness("Specular Softness", Range(0, 1)) = 0.05

        [Space(8)][Header(Rim Light)][Space(4)]
        [Toggle(_TOON_RIM)] _RimEnabled("Enable Rim", Float) = 1
        [HDR] _RimColor("Rim Color", Color) = (1, 1, 1, 1)
        _RimSize("Rim Size", Range(0, 1)) = 0.72
        _RimSmoothness("Rim Softness", Range(0, 1)) = 0.05
        _RimLightMask("Rim Follows Light", Range(0, 1)) = 1

        [Space(8)][Header(Emission)][Space(4)]
        [Toggle(_EMISSION)] _EmissionEnabled("Enable Emission", Float) = 0
        _EmissionMap("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)

        [Space(8)][Header(Outline)][Space(4)]
        _OutlineColor("Outline Color", Color) = (0.05, 0.05, 0.07, 1)
        _OutlineWidth("Outline Width", Range(0, 10)) = 1.5
        [Toggle(_OUTLINE_WORLDSPACE)] _OutlineWorldSpace("Width in World Units", Float) = 0

        [Space(8)][Header(Surface)][Space(4)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clipping", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 2
        [Toggle(_RECEIVE_SHADOWS_OFF)] _ReceiveShadowsOff("Disable Receive Shadows", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }
        LOD 300

        // ------------------------------------------------------------------
        // Main toon lighting
        // ------------------------------------------------------------------
        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonForwardVertex
            #pragma fragment ToonForwardFragment

            #pragma shader_feature_local _TOON_SPECULAR
            #pragma shader_feature_local _TOON_RIM
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "ToonLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half3  vertexSH   : TEXCOORD3;
                half4  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ToonForwardVertex(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs   normalInputs   = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = positionInputs.positionCS;
                OUT.positionWS = positionInputs.positionWS;
                OUT.normalWS   = normalInputs.normalWS;
                OUT.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.vertexSH   = SampleSHVertex(normalInputs.normalWS);
                OUT.fogFactor.x = ComputeFogFactor(positionInputs.positionCS.z);

                return OUT;
            }

            half4 ToonForwardFragment(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                #if defined(_ALPHATEST_ON)
                    clip(albedo.a - _Cutoff);
                #endif

                half3 normalWS  = NormalizeNormalPerPixel(IN.normalWS);
                half3 viewDirWS = SafeNormalize(GetWorldSpaceViewDir(IN.positionWS));

                // Shadow mask only matters for baked+realtime mixed lighting.
                half4 shadowMask = half4(1, 1, 1, 1);

                float4 shadowCoord = float4(0, 0, 0, 0);
                #if defined(_RECEIVE_SHADOWS_OFF)
                    // leave zeroed - GetMainLight returns full attenuation
                #elif defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    shadowCoord = ComputeScreenPos(IN.positionCS);
                #else
                    shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                // The cluster (Forward+) light loop macro expands to code that reads a
                // local literally named `inputData`, so this must exist and be filled in.
                InputData inputData = (InputData)0;
                inputData.positionWS               = IN.positionWS;
                inputData.normalWS                 = normalWS;
                inputData.viewDirectionWS          = viewDirWS;
                inputData.shadowCoord              = shadowCoord;
                inputData.normalizedScreenSpaceUV  = GetNormalizedScreenSpaceUV(IN.positionCS);

                Light mainLight = GetMainLight(shadowCoord, IN.positionWS, shadowMask);

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    mainLight.color *= aoFactor.directAmbientOcclusion;
                #endif

                half  mainBand  = ToonLightBand(mainLight, normalWS);
                half3 lightSum  = lerp(_ShadeColor.rgb, half3(1, 1, 1), mainBand) * mainLight.color;
                half3 specSum   = half3(0, 0, 0);

                #if defined(_TOON_SPECULAR)
                    specSum += ToonSpecular(mainLight, normalWS, viewDirWS, mainBand);
                #endif

                // Additional punctual lights, each banded on its own then added.
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, shadowMask);
                        half  addBand  = ToonLightBand(addLight, normalWS);
                        lightSum += addBand * addLight.color;
                        #if defined(_TOON_SPECULAR)
                            specSum += ToonSpecular(addLight, normalWS, viewDirWS, addBand);
                        #endif
                    LIGHT_LOOP_END
                #endif

                half3 gi = SampleSHPixel(IN.vertexSH, normalWS) * _GIStrength;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    gi *= aoFactor.indirectAmbientOcclusion;
                #endif

                half3 color = albedo.rgb * (lightSum + gi) + specSum;

                #if defined(_TOON_RIM)
                    half rimRaw  = 1.0h - saturate(dot(viewDirWS, normalWS));
                    half rimEdge = max(_RimSmoothness * 0.5h, 1e-4h);
                    half rim     = smoothstep(_RimSize - rimEdge, _RimSize + rimEdge, rimRaw);
                    rim *= lerp(1.0h, mainBand, _RimLightMask);
                    color += rim * _RimColor.rgb;
                #endif

                #if defined(_EMISSION)
                    color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap,
                                              TRANSFORM_TEX(IN.uv, _EmissionMap)).rgb * _EmissionColor.rgb;
                #endif

                color = MixFog(color, IN.fogFactor.x);
                return half4(color, albedo.a);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Inverted hull outline. SRPDefaultUnlit is rendered by URP for opaque
        // geometry, which lets the outline ride along without a renderer feature.
        // ------------------------------------------------------------------
        Pass
        {
            Name "ToonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ToonOutlineVertex
            #pragma fragment ToonOutlineFragment

            #pragma shader_feature_local _OUTLINE_WORLDSPACE
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "ToonLitInput.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half   fogFactor  : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ToonOutlineVertex(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                // Width 0 means "no outline": collapse the hull so the triangles are
                // degenerate and get discarded, rather than z-fighting the base mesh.
                if (_OutlineWidth <= 0.0001h)
                {
                    OUT.positionCS = float4(0, 0, 0, 0);
                    return OUT;
                }

                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(IN.normalOS);

                #if defined(_OUTLINE_WORLDSPACE)
                    positionWS += normalWS * (_OutlineWidth * 0.01);
                    OUT.positionCS = TransformWorldToHClip(positionWS);
                #else
                    float4 positionCS = TransformWorldToHClip(positionWS);
                    float3 normalCS   = TransformWorldToHClipDir(normalWS);

                    float2 offset = normalize(normalCS.xy);
                    // Keep the line an even pixel width regardless of aspect ratio...
                    offset.x *= _ScreenParams.y * rcp(max(_ScreenParams.x, 1.0));
                    // ...and scale by w so the perspective divide leaves it constant on screen.
                    offset *= _OutlineWidth * 2.0 * rcp(max(_ScreenParams.y, 1.0)) * positionCS.w;

                    positionCS.xy += offset;
                    OUT.positionCS = positionCS;
                #endif

                OUT.uv        = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 ToonOutlineFragment(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                #if defined(_ALPHATEST_ON)
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                #endif

                half3 color = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Shadow casting
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "ToonLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(IN.normalOS);

                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                OUT.positionCS = positionCS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ShadowPassFragment(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                #if defined(_ALPHATEST_ON)
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Depth prepass
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing

            #include "ToonLitInput.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 DepthOnlyFragment(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                #if defined(_ALPHATEST_ON)
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Depth + normals, needed by SSAO and any depth-normal based effect
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing

            #include "ToonLitInput.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVertex(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS   = GetVertexNormalInputs(IN.normalOS).normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 DepthNormalsFragment(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                #if defined(_ALPHATEST_ON)
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                #endif
                return half4(NormalizeNormalPerPixel(IN.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
