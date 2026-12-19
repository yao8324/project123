#ifndef CHIME_INK_INCLUDED
#define CHIME_INK_INCLUDED
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
// Grade the picture only. Text, warning colours and the final fade stay outside the print pass.
float3 ChimeInk(float3 rgb,float weight)
{
    float3 c=saturate(rgb);
    #ifndef UNITY_COLORSPACE_GAMMA
    c=LinearToSRGB(c);
    #endif
    float l=dot(c,float3(.299,.587,.114));
    float band=floor(l*7+.5)/7;
    float3 shadow=float3(.078,.093,.122);
    float3 paper=float3(1,.942,.816);
    float3 printColor=lerp(shadow,paper,lerp(l,band,.55)) + (c-l)*.58;
    c=lerp(c,saturate(printColor),weight*smoothstep(0,.085,l));
    #ifndef UNITY_COLORSPACE_GAMMA
    c=SRGBToLinear(c);
    #endif
    return c;
}
#endif
