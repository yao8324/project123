Shader "CloudMemory/WorldMerge/ShardOutline"
{
    Properties
    {
        _Color ("Outline color", Color) = (0.55, 0.85, 1, 1)
        _Pulse ("Pulse", Range(0, 1)) = 0.3
        _Highlight ("Highlight", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Front ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Pulse, _Highlight;
            CBUFFER_END
            struct A { float4 pos:POSITION; };
            struct V { float4 pos:SV_POSITION; };
            V vert(A a) { V o; o.pos = TransformObjectToHClip(a.pos.xyz); return o; }
            half4 frag(V i) : SV_Target
            {
                float glow = 0.72 + 0.28 * sin(_Time.y * 2.8 + _Pulse * 6.2832);
                float3 col = _Color.rgb * (0.85 * glow + _Highlight * 0.5);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
