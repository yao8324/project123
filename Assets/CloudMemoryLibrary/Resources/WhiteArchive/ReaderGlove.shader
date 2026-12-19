Shader "CloudMemory/Reader glove"
{
    Properties
    {
        _Tone ("Cloth", Color) = (0.48,0.58,0.59,1)
        _Grip ("Thumb lift / grip width / turn", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tone, _Grip;
            CBUFFER_END
            struct Attributes { float3 pos:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos:SV_POSITION; half3 color:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // ReadingGlove.fbx uses local Z down the sleeve and 100x scale.
                // Both mitts and their embroidery share the same wrist space.
                float3 p = float3(input.pos.x, -input.pos.z, input.pos.y) * 100;
                float tip = 1 - smoothstep(-.023,.033,p.x);
                float thumb = tip * (1-smoothstep(.003,.028,p.z));
                float fingers = smoothstep(.024,.045,p.z) * (1-smoothstep(.0,.046,p.x));
                float index = smoothstep(.02,.062,p.y);
                float lift = _Grip.x, width = _Grip.y, turn = _Grip.z;
                float3 bend = thumb * float3(.009*lift-.006*turn, .008*lift+.012*turn, -.017*lift-.008*turn);
                bend += fingers * float3(.006*lift, .006*index*turn, -.015+.032*width+.009*lift+.006*index*turn);
                o.pos = TransformObjectToHClip(input.pos + float3(bend.x,bend.z,-bend.y) * .01);

                float3 n = TransformObjectToWorldNormal(input.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(input.pos));
                half light = .78 + .37*dot(n,half3(-.34,.76,-.55)) + .10*saturate(n.y);
                half rim = 1-saturate(dot(n,v));
                o.color = _Tone.rgb * light + half3(.17,.15,.11) * rim*rim*rim;
                return o;
            }
            half4 Frag(Varyings input):SV_Target { return half4(input.color,1); }
            ENDHLSL
        }
    }
}
