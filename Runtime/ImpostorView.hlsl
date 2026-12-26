#ifndef ADVANCED_IMPOSTERS_VIEW
#define ADVANCED_IMPOSTERS_VIEW

float3 ImpostorForward(float3 direction)
{
    direction.z += dot(direction.xz,direction.xz) < 0.00000001 ? 0.0001 : 0.0;
    return normalize(direction);
}

float ImpostorAngle(float3 forward, float views)
{
    return frac(atan2(forward.x,forward.z)*0.1591549431)*views;
}

float3 ImpostorRight(float3 forward)
{
    return normalize(float3(forward.z,0.0,-forward.x));
}

float3 ImpostorCameraRay(float3 center)
{
    float3 ray = TransformObjectToWorld(center)-GetCameraPositionWS();
    return ImpostorForward(TransformWorldToObjectDir(lerp(ray,-UNITY_MATRIX_V[2].xyz,unity_OrthoParams.w),false));
}
#endif
