Shader "Interslavic/Height Fog"
{
    // Full-screen height fog for URP. Use it with a "Full Screen Pass Renderer Feature".
    // Needs "Depth Texture" enabled in the URP Asset.
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.72, 0.80, 0.86, 1)
        _Density ("Density", Range(0, 0.5)) = 0.04
        _BaseHeight ("Fog Base Height (world Y)", Float) = 0
        _HeightFalloff ("Height Falloff (lower = taller fog)", Range(0.01, 2)) = 0.25
        _MaxDistance ("Max Fog Distance", Float) = 200
        _SkyFog ("Fog On Sky", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "HeightFog"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FogColor;
                float _Density;
                float _BaseHeight;
                float _HeightFalloff;
                float _MaxDistance;
                float _SkyFog;
            CBUFFER_END

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float rawDepth = SampleSceneDepth(uv);
                float3 worldPos = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);

                float3 camPos = _WorldSpaceCameraPos;
                float3 toPos = worldPos - camPos;
                float dist = length(toPos);
                float3 dir = toPos / max(dist, 0.0001);

                #if UNITY_REVERSED_Z
                    bool isSky = rawDepth <= 0.0001;
                #else
                    bool isSky = rawDepth >= 0.9999;
                #endif

                dist = min(dist, _MaxDistance);

                // Density falls off exponentially with height: d(y) = Density * exp(-falloff * (y - base)).
                // The integral along the view ray has a closed form, so no ray marching is needed.
                float b = _HeightFalloff;
                float y0 = clamp(_WorldSpaceCameraPos.y - _BaseHeight, -20.0, 200.0);
                float e0 = exp(-b * y0);
                float k = b * dir.y;

                float integral = abs(k) < 1e-4
                    ? dist
                    : (1.0 - exp(min(-k * dist, 30.0))) / k;

                float fog = 1.0 - exp(-_Density * e0 * integral);
                if (isSky) fog *= _SkyFog;

                return half4(lerp(src.rgb, _FogColor.rgb, saturate(fog)), src.a);
            }
            ENDHLSL
        }
    }
}
