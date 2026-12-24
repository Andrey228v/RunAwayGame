Shader "RunAway/Hazard"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 pos:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 pos:SV_POSITION; float phase:TEXCOORD0; half3 factors:TEXCOORD1; };
            Output vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                float3 world = TransformObjectToWorld(v.pos);
                half3 normal = TransformObjectToWorldNormal(v.normal);
                o.pos = TransformWorldToHClip(world);
                o.phase = dot(world,float3(.14,.12,.105)) - _Time.y * .38;
                o.factors.x = ComputeFogFactor(o.pos.z);
                o.factors.y = .76 + .24 * saturate(normal.y);
                o.factors.z = .5 + .5 * sin(_Time.y * 3);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float width = max(.01, fwidth(i.phase));
                float d = abs(frac(i.phase) - .5);
                half stripe = 1 - smoothstep(.105-width,.105+width,d);
                stripe = lerp(stripe,.21h,saturate(width*2));
                half3 hot = lerp(half3(1,.19,.012),half3(1,.62,.055),i.factors.z);
                half3 color = lerp(half3(1,.009,.038),hot,stripe) * i.factors.y;
                return half4(MixFog(color,i.factors.x),1);
            }
            ENDHLSL
        }
    }
}
