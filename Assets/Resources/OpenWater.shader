Shader "RunAway/Open Water"
{
    Properties { _MainTex ("Water", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_ST;
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 ray:TEXCOORD1; half fog:TEXCOORD2; };
            Output vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Output o;
                float3 world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(world);
                o.uv = TRANSFORM_TEX(uv,_MainTex);
                o.fog = ComputeFogFactor(o.pos.z);
                o.ray = world - _WorldSpaceCameraPos;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float2 flow = _Time.y * float2(.018, .011);
                half3 ripples = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv + flow).rgb;
                float2 crossUV = i.uv.yx * 1.37 - flow.yx + .026 * (ripples.rg - .5);
                half3 crossWave = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,crossUV).rgb;
                half3 water = lerp(ripples,crossWave,.36h);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                return half4(MixFog(water,i.fog),1);
                #else
                half3 horizon = half3(.827,.925,.98);
                #ifndef UNITY_COLORSPACE_GAMMA
                horizon = half3(.651,.838,.955);
                #endif
                float distance = length(i.ray);
                horizon += half3(.095,.075,.04)*smoothstep(0,.55,-i.ray.y/max(distance,.01));
                return half4(lerp(water,horizon,smoothstep(420,1560,distance)),1);
                #endif
            }
            ENDHLSL
        }
    }
}
