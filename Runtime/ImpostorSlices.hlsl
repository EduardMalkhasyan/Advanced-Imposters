#ifndef ADVANCED_IMPOSTERS_SLICES
#define ADVANCED_IMPOSTERS_SLICES

TEXTURE2D(_SliceMap);

float2 ImpostorSlices(float slice)
{
    UNITY_BRANCH
    if (_Mapped > 0.5)
    {
        float2 pair = LOAD_TEXTURE2D(_SliceMap,int2((int)round(slice),0)).rg;
        return round(pair*255.0);
    }

    return slice.xx;
}

#endif
