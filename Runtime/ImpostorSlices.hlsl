#ifndef ADVANCED_IMPOSTERS_SLICES
#define ADVANCED_IMPOSTERS_SLICES

TEXTURE2D(_SliceMap);

float2 ImpostorSlices(float slice)
{
    float2 result = slice.xx;
    UNITY_BRANCH
    if (_Mapped > 0.5)
    {
        float2 pair = LOAD_TEXTURE2D(_SliceMap,int2((int)round(slice),0)).rg;
        result = round(pair*255.0);
    }

    return result;
}

#endif
