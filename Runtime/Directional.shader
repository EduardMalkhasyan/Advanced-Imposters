Shader "Advanced Imposters/Directional"
{
    Properties
    {
        [NoScaleOffset] _Pigment("Color and coverage", 2DArray) = "" {}
        [NoScaleOffset] _Normals("Normals and depth", 2DArray) = "" {}
        [HideInInspector] _Center("Center",Vector) = (0,0,0,0)
        [HideInInspector] _Layout("Layout",Vector) = (1,1,1,0)
        [HideInInspector] _Span("Span",Vector) = (1,1,1,0)
        [HideInInspector][NoScaleOffset] _SliceMap("Slice map", 2D) = "black" {}
        [HideInInspector] _Mapped("Shared slices", Float) = 0
        _Cutoff("Coverage",Range(0.01,0.99)) = 0.4
        _Parallax("Depth reprojection",Range(0,1)) = 0.32
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True" }
        Cull [_Cull]
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
        #endif
        #include "ImpostorView.hlsl"
        TEXTURE2D_ARRAY(_Pigment);
        SAMPLER(sampler_Pigment);
        TEXTURE2D_ARRAY(_Normals);
        SAMPLER(sampler_Normals);
        float3 _LightDirection;
        float3 _LightPosition;
        CBUFFER_START(UnityPerMaterial)
            float4 _Center;
            float4 _Layout;
            float4 _Span;
            float _Cutoff;
            float _Cull;
            float _Parallax;
            float _Mapped;
        CBUFFER_END
        #include "ImpostorSlices.hlsl"
        struct Input
        {
            float3 vertex : POSITION;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Output
        {
            float4 positionCS : SV_POSITION;
            float4 coord : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 slope : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        Output Place(Input input,float3 ray)
        {
            Output o;
            UNITY_TRANSFER_INSTANCE_ID(input,o);
            float angle = ImpostorAngle(ray,_Layout.x);
            float stepIndex = floor(angle+0.5);
            float pitch = asin(saturate(-ray.y));
            float row = floor(pitch*0.6366197724*(_Layout.y-1.0)+0.5);
            float frame = floor(frac(_Time.y*_Layout.w/_Layout.z)*_Layout.z);
            float index = stepIndex >= _Layout.x ? 0.0 : stepIndex;
            o.coord = float4(input.uv,ImpostorSlices(index+_Layout.x*(row+frame*_Layout.y)));
            float3 right = ImpostorRight(ray);
            float3 up = _Layout.y > 1.0 ? cross(ray,right) : float3(0.0,1.0,0.0);
            float3 local = _Center.xyz+right*(input.vertex.x*_Span.x)+up*(input.vertex.y*_Span.y);
            o.positionWS = TransformObjectToWorld(local);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            float dy = _Layout.y > 1.0 ? row*1.570796327/max(1.0,_Layout.y-1.0)-pitch : 0.0;
            float dx = _Layout.x > 1.0 ? (angle-stepIndex)*6.283185307/_Layout.x : 0.0;
            o.slope = float3(clamp(float2(dx*cos(pitch),dy)*_Span.z/_Span.xy,-0.35,0.35)*_Parallax,ComputeFogFactor(o.positionCS.z));
            return o;
        }

        Output Vertex(Input input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            return Place(input,ImpostorCameraRay(_Center.xyz));
        }

        Output ShadowVertex(Input input)
        {
            UNITY_SETUP_INSTANCE_ID(input);
            float3 light = _LightDirection;
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                light = normalize(_LightPosition-TransformObjectToWorld(_Center.xyz));
            #endif
            Output o = Place(input,ImpostorForward(TransformWorldToObjectDir(-light,false)));
            o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS,light,light));
            o.positionCS = ApplyShadowClamping(o.positionCS);
            return o;
        }

        half3 ReadCard(Output input, out half3 normal)
        {
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
            float4 c = input.coord;
            half4 shape = SAMPLE_TEXTURE2D_ARRAY(_Normals,sampler_Normals,c.xy,c.w);
            c.xy += input.slope.xy*(shape.w-0.5)*step(0.001,shape.w);
            half4 dye = SAMPLE_TEXTURE2D_ARRAY(_Pigment,sampler_Pigment,c.xy,c.z);
            clip(dye.a-_Cutoff);
            normal = SAMPLE_TEXTURE2D_ARRAY(_Normals,sampler_Normals,c.xy,c.w).xyz*2.0-1.0;
            return dye.rgb;
        }

        half4 Depth(Output input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            half3 normal;
            ReadCard(input,normal);
            return 0;
        }

        half4 Forward(Output input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            half3 n;
            half3 dye = ReadCard(input,n);
            n = TransformObjectToWorldNormal(n);
            Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
            half3 light = max(0.0,SampleSH(n))+sun.color*sun.shadowAttenuation*saturate(dot(n,sun.direction));
            return half4(MixFog(dye*light,input.slope.z),1.0);
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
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
                half3 normal;
                ReadCard(input,normal);
                float3 normalWS = TransformObjectToWorldNormal(normal);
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
