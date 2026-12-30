Shader "Advanced Imposters/Facade"
{
    Properties
    {
        [NoScaleOffset] _Pigment("Color and coverage", 2DArray) = "" {}
        [NoScaleOffset] _Normals("Normals and depth", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset] _SliceMap("Slice map", 2D) = "black" {}
        [HideInInspector] _Mapped("Shared slices", Float) = 0
        [HideInInspector] _FacadeCenter("Shell center", Vector) = (0,0,0,0)
        [HideInInspector] _FacadeSize("Projected shell size", Vector) = (0,0,0,0)
        _Cutoff("Coverage",Range(0.01,0.99)) = 0.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True" }
        Cull Back
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
        #endif
        TEXTURE2D_ARRAY(_Pigment);
        SAMPLER(sampler_Pigment);
        TEXTURE2D_ARRAY(_Normals);
        SAMPLER(sampler_Normals);
        float3 _LightDirection;
        float3 _LightPosition;
        CBUFFER_START(UnityPerMaterial)
            float4 _FacadeCenter;
            float4 _FacadeSize;
            float _Cutoff;
            float _Mapped;
        CBUFFER_END
        #include "ImpostorSlices.hlsl"
        #include "ImpostorView.hlsl"

        struct Input
        {
            float3 vertex : POSITION;
            float3 normal : NORMAL;
            float3 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Output
        {
            float4 positionCS : SV_POSITION;
            float4 coord : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            half fog : TEXCOORD2;
            half2 rotation : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        Output ProjectFacade(Input input, float3 eye, bool belowRoof)
        {
            Output o;
            UNITY_TRANSFER_INSTANCE_ID(input,o);
            float3 uv = input.uv;
            float2 rotation = float2(1.0,0.0);
            if (_FacadeSize.y > 0.0 && belowRoof && uv.z < 3.5)
            {
                float2 corner = (input.vertex.xz-_FacadeCenter.xz)/_FacadeSize.xz;
                uv.z = ImpostorFacadeView(corner,input.normal.xz,eye.xz/_FacadeSize.xz,uv.x,rotation);
            }
            o.rotation = rotation;
            o.coord = float4(uv.xy,ImpostorSlices(uv.z));
            o.positionWS = TransformObjectToWorld(input.vertex);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.fog = ComputeFogFactor(o.positionCS.z);
            return o;
        }

        Output Vertex(Input input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            float3 eye = TransformWorldToObject(GetCameraPositionWS())-_FacadeCenter.xyz;
            if (unity_OrthoParams.w > 0.5)
            {
                eye = TransformWorldToObjectDir(UNITY_MATRIX_V[2].xyz,false);
                return ProjectFacade(input,eye,eye.y <= 0.0);
            }
            return ProjectFacade(input,eye,eye.y <= 0.5*_FacadeSize.y);
        }

        Output ShadowVertex(Input input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            float3 light = _LightDirection;
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 eye = TransformWorldToObject(_LightPosition)-_FacadeCenter.xyz;
                Output o = ProjectFacade(input,eye,eye.y <= 0.5*_FacadeSize.y);
                light = normalize(_LightPosition-o.positionWS);
            #else
                float3 eye = TransformWorldToObjectDir(light,false);
                Output o = ProjectFacade(input,eye,eye.y <= 0.0);
            #endif
            float3 normal = TransformObjectToWorldNormal(input.normal);
            o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS,normal,light));
            o.positionCS = ApplyShadowClamping(o.positionCS);
            return o;
        }

        half3 ReadFacade(Output input)
        {
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
            half4 dye = SAMPLE_TEXTURE2D_ARRAY(_Pigment,sampler_Pigment,input.coord.xy,input.coord.z);
            clip(dye.a-_Cutoff);
            return dye.rgb;
        }

        half4 Depth(Output input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            ReadFacade(input);
            return 0;
        }

        float3 FacadeNormalWS(Output input)
        {
            half3 normal = SAMPLE_TEXTURE2D_ARRAY(_Normals,sampler_Normals,input.coord.xy,input.coord.w).xyz*2.0-1.0;
            normal.xz = normal.xz*input.rotation.x+half2(normal.z,-normal.x)*input.rotation.y;
            return TransformObjectToWorldNormal(normal);
        }

        half4 Forward(Output input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            half3 dye = ReadFacade(input);
            half3 normal = FacadeNormalWS(input);
            Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
            half3 light = max(0.0,SampleSH(normal))+sun.color*sun.shadowAttenuation*saturate(dot(normal,sun.direction));
            return half4(MixFog(dye*light,input.fog),1.0);
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma vertex Vertex
            #pragma fragment Forward
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma vertex Vertex
            #pragma fragment Depth
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma vertex Vertex
            #pragma fragment DepthNormals

            half4 DepthNormals(Output input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                ReadFacade(input);
                float3 normalWS = FacadeNormalWS(input);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(normalWS);
                    return half4(PackFloat2To888(saturate(oct*0.5+0.5)),0.0);
                #else
                    return half4(normalWS,0.0);
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma vertex ShadowVertex
            #pragma fragment Depth
            ENDHLSL
        }
    }
}
