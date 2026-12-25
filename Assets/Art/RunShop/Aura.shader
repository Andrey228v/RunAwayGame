Shader "RunAway/Aura"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 pos:POSITION; half4 color:COLOR; float4 motion:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; half4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float t = _Time.y;
                float phase = t * 3.4 + v.motion.y;
                float wave = sin(phase);
                float s,c;
                sincos(t * v.motion.x, s, c);
                v.pos.xz = mul(float2x2(c,-s,s,c),v.pos.xz);
                v.pos.y += wave*v.motion.z;
                if (v.motion.w > 0)
                {
                    float age = frac(t * v.motion.w + v.motion.y);
                    v.pos.y += age * 5.5;
                    v.color.a *= saturate(5 * min(age,1-age));
                }
                o.pos = TransformObjectToHClip(v.pos);
                o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb *= o.color.rgb;
                #endif
                o.color.rgb *= 1 + .14 * wave;
                return o;
            }
            half4 frag(Output i):SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
