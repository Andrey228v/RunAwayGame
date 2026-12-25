Shader "RunAway/Golden Pickup"
{
    Properties
    {
        _Speed ("Spin (radians per second)", Float) = 1.65
        _Lift ("Bob amplitude", Float) = 0.18
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Speed, _Lift;
            CBUFFER_END
            struct Vertex { float3 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 pos:SV_POSITION; half3 color:COLOR; half fog:TEXCOORD0; };
            Output vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float phase = dot(GetObjectToWorldMatrix()._m03_m23, float2(.07,.09));
                float a = _Time.y * _Speed;
                float2x2 spin = float2x2(cos(a), -sin(a), sin(a), cos(a));
                v.pos.xz = mul(spin, v.pos.xz);
                v.pos.y += _Lift * sin(_Time.y * 2.45 + phase);
                v.normal.xz = mul(spin, v.normal.xz);
                float3 n = TransformObjectToWorldNormal(v.normal);
                half light = .76 + .46 * abs(dot(n, half3(.43,.78,-.45)));
                half shine = pow(saturate(abs(dot(n, half3(.556,.34,.758)))), 18);
                Output o;
                o.pos = TransformObjectToHClip(v.pos);
                o.color = v.color.rgb * light + shine * half3(.65,.52,.24) * v.color.r;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(Output i):SV_Target { return half4(MixFog(i.color,i.fog),1); }
            ENDHLSL
        }
    }
}