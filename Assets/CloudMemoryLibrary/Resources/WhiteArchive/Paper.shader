Shader "CloudMemory/White Archive"
{
    Properties
    {
        _Flat ("Flat", Float) = 0
        _Lids ("IRIS blink", Float) = 0
        _Bound ("Bound volume", Float) = 0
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
            #pragma multi_compile_instancing
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Flat, _Bound, _Lids;
            float4 _BaseColor, _EmissionColor;
            CBUFFER_END
            struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos:SV_POSITION; float3 rgb:TEXCOORD0; float2 paper:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                if (_Lids > 0 && input.color.g > .96 && input.color.r < .23) {
                    // In the imported head the front points toward -Y. Keep the
                    // antenna, ear lights and lower mouth fixed while blinking.
                    float3 p = input.pos.xyz * 100;
                    float x = abs(p.x);
                    if (p.y < -.14 && x > .035 && x < .117 && p.z < -.003) {
                        float smile = .003*saturate(1-abs(x-.067)*50);
                        input.pos.z = lerp(input.pos.z, (-.04-smile)*.01, .918*_Lids);
                    }
                }
                o.pos = TransformObjectToHClip(input.pos.xyz);
                float3 normal = TransformObjectToWorldNormal(input.normal);
                float shading = .77 + .2 * dot(normal, float3(.25,.65,-.80));
                o.rgb = lerp(input.color.rgb, _BaseColor.rgb * shading + _EmissionColor.rgb, _Flat);
                o.paper = 0;
                if (_Bound > .5) {
                    float kind = input.color.r;
                    float3 dye = kind < .5 ? _BaseColor.rgb * input.color.g :
                                 kind < 1.5 ? float3(.88,.713,.471) : float3(1,.635,.215);
                    o.rgb = dye * (shading + .08) + _EmissionColor.rgb;
                    o.paper = float2(input.pos.z, kind > .5 && kind < 1.5 ? 1 : 0);
                }
                return o;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float z = input.paper.x;
                float fade = 1 - smoothstep(.017,.06,fwidth(z));
                if (input.paper.y > .5) {
                    float leaf = .95 + fade*(.055*cos(77.57*z) + .025*cos(155.14*z));
                    float crease = 1 - .32*smoothstep(.315,.405,abs(z));
                    input.rgb *= leaf * crease;
                }
                return half4(input.rgb,1);
            }
            ENDHLSL
        }
    }
}
