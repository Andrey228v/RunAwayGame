Shader "RunAway/RunnerTrail"
{
    Properties
    {
        [MainTexture] _BaseMap("Pattern", 2D) = "white" {}
        [Enum(Lightning,0,Glitch,1,Rainbow,2)] _Effect("Effect", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _Effect;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                float wave = abs(frac(uv.x * 1.6 - t * 1.7) * 2 - 1);
                half gain = 1;
                if (_Effect < .5)
                {
                    float tick = floor(t * 11);
                    uv.y += (frac(tick * .618) - .5) * .075 * uv.x;
                    gain = .87h + .48h * wave;
                }
                else if (_Effect < 1.5)
                {
                    float row = floor(uv.y * 13);
                    float offset = frac(row * .713 + floor(t * 9) * .381);
                    uv.x += (offset - .5) * .14 * step(.66, offset);
                }
                else
                {
                    uv.y += .035 * (wave - .5);
                    gain = .94h + .22h * wave;
                }
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * i.color;
                c.rgb *= gain;
                return c;
            }
            ENDHLSL
        }
    }
}