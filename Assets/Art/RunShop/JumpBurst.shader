Shader "RunAway/JumpBurst"
{
    Properties { _Age ("Age", Range(0,1)) = 0.3 }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Age;
            struct Input { float3 pos:POSITION; half4 color:COLOR; float3 center:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; half4 color:COLOR; };
            Output vert(Input v)
            {
                Output o;
                float left = 1 - saturate(_Age);
                float3 p = v.center;
                p.xz *= 1 - .86 * left * left;
                p.y *= 1 - .86 * left;
                p += (v.pos - v.center) * min(1, left * 2);
                o.pos = TransformObjectToHClip(p);
                o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb *= o.color.rgb;
                #endif
                o.color.a *= saturate(left * 2.5);
                return o;
            }
            half4 frag(Output i):SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
