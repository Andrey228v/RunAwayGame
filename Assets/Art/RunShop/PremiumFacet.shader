Shader "RunAway/PremiumFacet"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float3 pos:POSITION; half3 normal:NORMAL; half4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; half3 tint:COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.pos = TransformObjectToHClip(v.pos);
                half3 n = TransformObjectToWorldNormal(v.normal);
                half diffuse = saturate(dot(n,half3(.39,.84,.37)));
                half rim = 1 - abs(dot(n,GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(v.pos))));
                half3 c = v.color.rgb * (.74 + .34 * diffuse) + .09 * rim * rim;
                o.tint = lerp(v.color.rgb, c, v.color.a);
                #ifndef UNITY_COLORSPACE_GAMMA
                o.tint *= o.tint;
                #endif
                return o;
            }
            half4 frag(Output i):SV_Target { return half4(i.tint,1); }
            ENDHLSL
        }
    }
}