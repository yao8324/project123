Shader "CloudMemory/White Archive"
{
    Properties
    {
        _Flat ("Flat", Float) = 0
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _EmissionColor ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Flat;
            float4 _BaseColor, _EmissionColor;
            CBUFFER_END
            struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
            struct Varyings { float4 pos:SV_POSITION; float3 rgb:TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(input.pos.xyz);
                float3 normal = TransformObjectToWorldNormal(input.normal);
                float shading = .77 + .2 * dot(normal, float3(.25,.65,-.80));
                o.rgb = lerp(input.color.rgb, _BaseColor.rgb * shading + _EmissionColor.rgb, _Flat);
                return o;
            }
            half4 Frag(Varyings input):SV_Target { return half4(input.rgb,1); }
            ENDHLSL
        }
    }
}
