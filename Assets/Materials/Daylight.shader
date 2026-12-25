Shader "RunAway/Daylight"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (.827,.925,.98,1)
        _Zenith ("Zenith", Color) = (.49,.795,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Horizon, _Zenith;
            struct Varyings { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
            Varyings vert(float3 p:POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.dir = p;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 d = normalize(i.dir);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(0,.84,d.y));
                sky += half3(.095,.075,.04) * smoothstep(0,.55,-d.y);
                half sun = saturate(dot(d,normalize(float3(.45,.45,.72))));
                sky += half3(1,.87,.61) * (smoothstep(.85,1.0,sun)*.23 + smoothstep(.994,.995,sun));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}