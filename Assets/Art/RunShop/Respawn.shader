Shader "RunAway/Respawn"
{
    Properties { _Phase ("Phase", Range(0,1)) = .44 }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Phase;
            struct Input { float3 pos:POSITION; half4 color:COLOR; float4 center:TEXCOORD0; float4 drift:TEXCOORD1; };
            struct Output { float4 pos:SV_POSITION; half4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float t = saturate(_Phase);
                float3 local = v.pos - v.center.xyz;
                float s,c;
                sincos(t * v.center.w,s,c);
                local.xy = mul(float2x2(c,-s,s,c),local.xy);
                float3 p = v.center.xyz + v.drift.xyz * t;
                p.y += v.drift.w * t * (1-t);
                o.pos = TransformObjectToHClip(p + local * saturate((1-t)*3));
                o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb *= o.color.rgb;
                #endif
                o.color.a *= saturate((1-t)*4) * saturate((t+.04)*7);
                return o;
            }
            half4 frag(Output i):SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
