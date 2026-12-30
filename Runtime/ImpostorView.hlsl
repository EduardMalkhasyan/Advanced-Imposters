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

float ImpostorFacadeView(float2 corner, float2 outward, float2 eye, out float u, out float2 rotation)
{
    float2 across = float2(-eye.y,eye.x);
    u = 0.5+dot(corner,across)/max(0.0001,abs(across.x)+abs(across.y));
    bool alongX = abs(eye.x) > abs(eye.y);
    float2 axis = alongX ? float2(sign(eye.x),0.0) : float2(0.0,sign(eye.y));
    rotation = float2(dot(axis,outward),dot(axis,float2(-outward.y,outward.x)));
    return alongX ? (eye.x > 0.0 ? 3.0 : 1.0) : (eye.y > 0.0 ? 2.0 : 0.0);
}
#endif
