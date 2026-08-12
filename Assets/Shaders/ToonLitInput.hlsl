#ifndef CLOCKTOWER_TOON_LIT_INPUT_INCLUDED
#define CLOCKTOWER_TOON_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Every material property lives in this one CBUFFER so the SRP Batcher stays happy.
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float4 _EmissionMap_ST;
    half4  _BaseColor;
    half4  _ShadeColor;
    half4  _SpecularColor;
    half4  _RimColor;
    half4  _EmissionColor;
    half4  _OutlineColor;
    half   _RampSteps;
    half   _RampSmoothness;
    half   _RampOffset;
    half   _GIStrength;
    half   _SpecularSize;
    half   _SpecularSmoothness;
    half   _RimSize;
    half   _RimSmoothness;
    half   _RimLightMask;
    half   _OutlineWidth;
    half   _Cutoff;
CBUFFER_END

TEXTURE2D(_BaseMap);     SAMPLER(sampler_BaseMap);
TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

// Quantises a 0..1 lighting term into _RampSteps hard bands. smoothness widens the
// transition either side of each band edge, so 0 gives razor steps and 1 nearly
// dissolves back into smooth lambert.
half ToonBand(half value, half steps, half smoothness)
{
    steps = max(steps, 1.0h);
    half scaled = saturate(value) * steps;
    half lower  = floor(scaled);
    half f      = scaled - lower;
    half edge   = max(smoothness * 0.5h, 1e-4h);
    return saturate((lower + smoothstep(0.5h - edge, 0.5h + edge, f)) / steps);
}

// Banded N.L for one light, folding its shadow and distance attenuation in *before*
// the quantise so shadow edges get stepped too rather than fading smoothly.
half ToonLightBand(Light light, half3 normalWS)
{
    half ndl   = dot(normalWS, light.direction);
    half atten = light.shadowAttenuation * light.distanceAttenuation;
    return ToonBand(saturate(ndl + _RampOffset) * atten, _RampSteps, _RampSmoothness);
}

// Stepped Blinn-Phong highlight. Masked by the light band so highlights never
// float on top of a surface that is meant to be in shadow.
half3 ToonSpecular(Light light, half3 normalWS, half3 viewDirWS, half lightBand)
{
    half3 halfVec = SafeNormalize(light.direction + viewDirWS);
    half  ndh     = saturate(dot(normalWS, halfVec));

    // _SpecularSize 0..1 maps to a wide..tight exponent.
    half exponent = exp2(lerp(3.0h, 11.0h, 1.0h - saturate(_SpecularSize)));
    half raw      = pow(ndh, exponent);
    half edge     = max(_SpecularSmoothness * 0.5h, 1e-4h);
    half spec     = smoothstep(0.5h - edge, 0.5h + edge, raw);

    return spec * lightBand * _SpecularColor.rgb * light.color;
}

#endif
