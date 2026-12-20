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

            float2 Rotate(float2 p, float angle)
            {
                float s,c;
                sincos(angle,s,c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // ReadingGlove.fbx uses local Z down the sleeve and 100x scale.
                // Both mitts and their embroidery share the same wrist space.
                float3 p = float3(input.pos.x, -input.pos.z, input.pos.y) * 100;
                // Curl around a proximal and a distal joint in the model's palm plane.
                // The thumb opposes the fingers. The index releases first on a page turn.
                float tip = 1 - smoothstep(-.025,.034,p.x);
                float thumb = tip * (1-smoothstep(.003,.028,p.z));
                float fingers = smoothstep(.024,.045,p.z) * (1-smoothstep(.0,.046,p.x));
                float index = smoothstep(.014,.064,p.y);
                float distal = 1-smoothstep(-.016,.009,p.x);
                float lift = saturate(_Grip.x), width = saturate(_Grip.y), turn = saturate(_Grip.z);
                float release = saturate(lift*(.73+.27*index)+turn*index*.42);
                float proximal = thumb*(lift*.236+turn*.09) + fingers*(.206-.36*width-.137*release);
                float joint = distal*(thumb*(.147*lift+.13*turn) + fingers*(.14-.265*width-.105*release));
                float2 hinge = float2(.038,lerp(.052,-.008,1-smoothstep(.003,.028,p.z)));
                float2 knuckle = float2(-.003,lerp(.057,-.019,1-smoothstep(.003,.028,p.z)));
                float2 bent = hinge + Rotate(p.xz-hinge,proximal);
                bent += Rotate(p.xz-knuckle,proximal+joint) - Rotate(p.xz-knuckle,proximal);
                float3 bend = float3(bent.x-p.x,0,bent.y-p.z);
                bend += thumb*float3(.003*lift-.005*turn,.008*lift+.012*turn,-.003*lift);
                bend += fingers*float3(.005*release,.008*index*turn,-.004+.011*width+.003*release);
                // Leave the fingertips on the back board rather than cutting through it.
                bend.z = lerp(bend.z,max(.032-p.z,bend.z),fingers);
                float3 mapped = input.pos + float3(bend.x,bend.z,-bend.y) * .01;
                o.pos = TransformObjectToHClip(mapped);
                float3 normal = input.normal;
                normal.xy = Rotate(normal.xy,proximal+joint);
                float3 n = TransformObjectToWorldNormal(normal);
                float3 v = GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(mapped));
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
