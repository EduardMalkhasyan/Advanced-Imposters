#ifndef ADVANCED_IMPOSTERS_CAPTURE
#define ADVANCED_IMPOSTERS_CAPTURE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 _BakeRight;
float4 _BakeUp;
float4 _BakeForward;
float _BakeSurface;

struct BakeInput
{
    float3 vertex : POSITION;
    float3 normal : NORMAL;
    float4 uv : TEXCOORD0;
    float4 color : COLOR;
};

struct BakeOutput
{
    float4 positionCS : SV_POSITION;
    float4 uv : TEXCOORD0;
    float4 surface : TEXCOORD1;
    half4 color : COLOR;
};

BakeOutput BakeVertex(BakeInput input)
{
    BakeOutput result;
    float4 p = float4(TransformObjectToWorld(input.vertex),1.0);
    float d = 0.5 + dot(_BakeForward,p);
    result.positionCS = float4(dot(_BakeRight,p),dot(_BakeUp,p),d,1.0);
    #if UNITY_UV_STARTS_AT_TOP
        result.positionCS.y *= -1.0;
    #endif
    #if UNITY_REVERSED_Z
        result.positionCS.z = 1.0-d;
    #else
        result.positionCS.z = lerp(UNITY_NEAR_CLIP_VALUE,1.0,d);
    #endif
    result.uv = input.uv;
    result.surface = float4(TransformObjectToWorldNormal(input.normal),d);
    result.color = input.color;
    return result;
}

half4 BakePixel(BakeOutput input, half3 dye)
{
    return _BakeSurface > 0.5 ? half4(SafeNormalize(input.surface.xyz)*0.5+0.5,input.surface.w) : half4(dye,1.0);
}
#endif
