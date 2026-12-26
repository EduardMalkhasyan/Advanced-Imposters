Shader "Hidden/Advanced Imposters/Capture"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex BakeVertex
            #pragma fragment Capture
            #include "ImpostorCapture.hlsl"
            TEXTURE2D(_BakeMap);
            SAMPLER(sampler_BakeMap);
            float4 _BakeMap_ST;
            half4 _BakeTint;
            half _BakeCutoff;

            half4 Capture(BakeOutput input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BakeMap,sampler_BakeMap,input.uv.xy*_BakeMap_ST.xy+_BakeMap_ST.zw)*_BakeTint;
                clip(c.a-_BakeCutoff);
                return BakePixel(input,c.rgb);
            }
            ENDHLSL
        }
    }
}
