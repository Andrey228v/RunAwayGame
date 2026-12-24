Shader "RunAway/CourseTrim"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Checks ("Finish checks", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Checks;
            CBUFFER_END
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half light:TEXCOORD1; half fog:TEXCOORD2; };
            Varyings Vert(float3 vertex:POSITION, float3 normal:NORMAL)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(vertex);
                o.pos = TransformWorldToHClip(w);
                o.uv = w.zy - float2(-.4,26.34);
                o.light = .76 + dot(TransformObjectToWorldNormal(normal),half3(.14,.37,.13));
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 cell = i.uv / 1.66;
                half checker = frac(dot(floor(cell),float2(.5,.5))) * 2;
                half band = smoothstep(.68,.76,frac(cell.y+cell.x*.44));
                half3 col = _Tint.rgb * (i.light + .14*band + .08*checker);
                if (_Checks > .5)
                {
                    col += half3(.15,.03,.13)*saturate(.5+i.uv.y*.16);
                    if (abs(i.uv.x)>9.96) col = lerp(half3(.02,.012,.08),half3(1,.96,.8),checker);
                }
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
    }
}