// =========================================================================
// BlackAndWhiteWithExclusions.fx
// =========================================================================

sampler TextureSampler : register(s0);

float intensity = 1.0;

float4 BlackAndWhite(float4 color, float bwIntensity)
{
    float grey = dot(color.rgb, float3(0.299, 0.587, 0.114));
    float3 finalColor = lerp(color.rgb, float3(grey, grey, grey), bwIntensity);
    return float4(finalColor, color.a);
}

float4 PixelShaderFunction(float4 pos : SV_POSITION, float4 color : COLOR0, float2 texCoord : TEXCOORD0) : SV_TARGET0
{
    float4 texColor = tex2D(TextureSampler, texCoord) * color;

    // 1. Detección de paleta de sangre
    bool isBlood = (texColor.r > texColor.g * 2.5) &&
                   (texColor.r > texColor.b * 2.5) &&
                   (texColor.r >= 0.10 && texColor.r <= 0.75);

    // 2. Detección de orbe celeste (RGB base ~ 0.31, 0.64, 0.72)
    bool isOrbCyan = (texColor.b > 0.15) &&
                     (texColor.b > texColor.r * 1.45) &&
                     (texColor.g > texColor.r * 1.30) &&
                     (texColor.b >= texColor.g * 0.90);

    if (isBlood || isOrbCyan)
    {
        return texColor;
    }

    float bwIntensity = saturate(intensity);
    return BlackAndWhite(texColor, bwIntensity);
}

technique BlackAndWhiteTechnique
{
    pass P0
    {
        PixelShader = compile ps_4_0_level_9_1 PixelShaderFunction();
    }
}