Shader "ClockTower/Toon Outline Fullscreen"
{
    Properties
    {
        _OutlineColor("Outline Color", Color) = (0.05, 0.05, 0.07, 1)
        _Thickness("Thickness (pixels)", Range(0.5, 6)) = 1.2

        // Depth edges: a line appears where the surface drops away to something
        // behind it. Touching / joined geometry has continuous depth, so no seam.
        _DepthThreshold("Depth Sensitivity", Range(0.001, 3)) = 0.25

        // Surfaces seen at a grazing angle (floors, long walls) naturally have a
        // huge depth gradient. These raise the threshold there so they don't
        // dissolve into false lines.
        _GrazingBias("Grazing Angle Bias", Range(0, 0.999)) = 0.5
        _GrazingScale("Grazing Compensation", Range(0, 20)) = 7

        // Interior creases from normal changes. 0 keeps joined shapes seamless,
        // which is the default look; raise it if you want some inner definition.
        _NormalThreshold("Interior Crease Amount", Range(0, 2)) = 0

        _MaxDistance("Fade Out Distance", Float) = 120
        _FadeRange("Fade Range", Float) = 30
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "ToonOutlineFullscreen"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            half4  _OutlineColor;
            float  _Thickness;
            float  _DepthThreshold;
            float  _GrazingBias;
            float  _GrazingScale;
            float  _NormalThreshold;
            float  _MaxDistance;
            float  _FadeRange;

            half4 Frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float2 uv    = IN.texcoord;
                half4  source = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float2 texel = (_ScreenParams.zw - 1.0) * _Thickness;

                // Roberts cross: two diagonal pairs across a small square.
                float2 uvTR = uv + float2( texel.x,  texel.y);
                float2 uvBL = uv + float2(-texel.x, -texel.y);
                float2 uvTL = uv + float2(-texel.x,  texel.y);
                float2 uvBR = uv + float2( texel.x, -texel.y);

                float rawC  = SampleSceneDepth(uv);
                float dC    = LinearEyeDepth(rawC, _ZBufferParams);
                float dTR   = LinearEyeDepth(SampleSceneDepth(uvTR), _ZBufferParams);
                float dBL   = LinearEyeDepth(SampleSceneDepth(uvBL), _ZBufferParams);
                float dTL   = LinearEyeDepth(SampleSceneDepth(uvTL), _ZBufferParams);
                float dBR   = LinearEyeDepth(SampleSceneDepth(uvBR), _ZBufferParams);

                float diff0 = dTR - dBL;
                float diff1 = dTL - dBR;
                float edgeDepth = sqrt(diff0 * diff0 + diff1 * diff1);

                // Raise the bar on surfaces that are nearly edge-on to the camera,
                // otherwise every receding floor plane reads as an edge.
                float3 normalWS = SampleSceneNormals(uv);
                float3 posWS    = ComputeWorldSpacePosition(uv, rawC, UNITY_MATRIX_I_VP);
                float3 viewDir  = normalize(posWS - _WorldSpaceCameraPos);
                float  NdotV    = saturate(dot(normalWS, -viewDir));

                float grazing = saturate((NdotV - _GrazingBias) / max(1.0 - _GrazingBias, 1e-4));
                grazing = (1.0 - grazing) * _GrazingScale + 1.0;

                float threshold = _DepthThreshold * dC * grazing;
                float depthEdge = smoothstep(threshold, threshold * 2.0, edgeDepth);

                // Optional interior creases from normal discontinuity.
                float normalEdge = 0.0;
                if (_NormalThreshold > 0.0)
                {
                    float3 nTR = SampleSceneNormals(uvTR);
                    float3 nBL = SampleSceneNormals(uvBL);
                    float3 nTL = SampleSceneNormals(uvTL);
                    float3 nBR = SampleSceneNormals(uvBR);

                    float3 nd0 = nTR - nBL;
                    float3 nd1 = nTL - nBR;
                    float  ne  = sqrt(dot(nd0, nd0) + dot(nd1, nd1));
                    normalEdge = smoothstep(_NormalThreshold, _NormalThreshold * 2.0, ne);
                }

                float edge = saturate(max(depthEdge, normalEdge));

                // Skybox carries no useful depth - keep lines off it.
                edge *= step(dC, _ProjectionParams.z - 1.0);

                // Ease lines out with distance so far geometry doesn't turn to noise.
                float fade = 1.0 - saturate((dC - _MaxDistance) / max(_FadeRange, 1e-4));
                edge *= fade;

                return half4(lerp(source.rgb, _OutlineColor.rgb, edge * _OutlineColor.a), source.a);
            }
            ENDHLSL
        }
    }
}
