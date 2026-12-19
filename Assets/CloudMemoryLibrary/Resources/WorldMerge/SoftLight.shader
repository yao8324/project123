Shader "CloudMemory/SoftLight"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            V vert(float3 p:POSITION, half4 tint:COLOR, float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.uv=uv*2-1;
                o.color=tint;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float mask=saturate(1-dot(i.uv,i.uv));
                return half4(i.color.rgb,i.color.a*mask*mask);
            }
            ENDHLSL
        }
    }
}
