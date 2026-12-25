Shader "RunAway/Route Light"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 pos:POSITION; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 pos:SV_POSITION; half4 color:COLOR; };
            Output vert(Input i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Output o;
                o.pos = TransformObjectToHClip(i.pos);
                o.color.rgb = lerp(i.color.rgb,half3(1,1,.8),i.color.a*(.22+.22*sin(_Time.y*4)));
                o.color.a = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(Output i):SV_Target { return half4(MixFog(i.color.rgb,i.color.a),1); }
            ENDHLSL
        }
    }
}
