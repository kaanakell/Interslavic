Shader "Interslavic/Stylized Water"
{
    Properties
    {
        [Header(Color)]
        _ShallowColor ("Shallow Color", Color) = (0.30, 0.80, 0.85, 0.45)
        _DeepColor ("Deep Color", Color) = (0.02, 0.20, 0.38, 0.92)
        _DepthMaxDistance ("Depth For Full Deep Color", Float) = 3

        [Header(Waves)]
        _WaveHeight ("Wave Height", Range(0, 1)) = 0.12
        _WaveLength ("Wave Length", Float) = 6
        _WaveSpeed ("Wave Speed", Float) = 0.8

        [Header(Ripples)]
        _RippleScale ("Ripple Scale", Float) = 4
        _RippleSpeed ("Ripple Speed", Float) = 0.25
        _RippleStrength ("Ripple Strength", Range(0, 2)) = 0.8

        [Header(Light)]
        _SpecularSharpness ("Specular Sharpness", Range(8, 512)) = 160
        _SpecularStrength ("Specular Strength", Range(0, 3)) = 1
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _FresnelColor ("Sky Tint", Color) = (0.70, 0.88, 1.00, 1)

        [Header(Foam)]
        _FoamColor ("Foam Color", Color) = (1, 1, 1, 1)
        _FoamDistance ("Foam Distance", Range(0.01, 2)) = 0.45
        _FoamScale ("Foam Noise Scale", Float) = 7
        _FoamSpeed ("Foam Speed", Float) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float _DepthMaxDistance;
                float _WaveHeight;
                float _WaveLength;
                float _WaveSpeed;
                float _RippleScale;
                float _RippleSpeed;
                float _RippleStrength;
                float _SpecularSharpness;
                float _SpecularStrength;
                float _FresnelPower;
                float4 _FresnelColor;
                float4 _FoamColor;
                float _FoamDistance;
                float _FoamScale;
                float _FoamSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                half fogFactor    : TEXCOORD2;
            };

            // ---------------- Noise ----------------
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // ---------------- Waves (vertex) ----------------
            float WaveHeightAt(float2 p)
            {
                float t = _Time.y * _WaveSpeed;
                float k = 6.2831853 / max(_WaveLength, 0.01);

                float h = sin(dot(p, float2(1.0, 0.3)) * k + t);
                h += 0.6 * sin(dot(p, float2(-0.4, 1.0)) * k * 1.7 + t * 1.3);
                h += 0.3 * sin(dot(p, float2(0.7, 0.7)) * k * 2.9 + t * 1.9);

                return h * _WaveHeight / 1.9;
            }

            // ---------------- Ripples (fragment normal) ----------------
            float RippleHeight(float2 p)
            {
                float t = _Time.y * _RippleSpeed;
                float a = ValueNoise(p * _RippleScale + float2(t, t * 0.7));
                float b = ValueNoise(p * _RippleScale * 2.1 - float2(t * 0.8, t * 1.1));
                return a * 0.6 + b * 0.4;
            }

            float3 RippleNormal(float2 p)
            {
                const float e = 0.05;
                float h0 = RippleHeight(p);
                float hx = RippleHeight(p + float2(e, 0.0));
                float hz = RippleHeight(p + float2(0.0, e));

                float2 grad = float2(hx - h0, hz - h0) / e;
                return normalize(float3(-grad.x * _RippleStrength * 0.25,
                                        1.0,
                                        -grad.y * _RippleStrength * 0.25));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                positionWS.y += WaveHeightAt(positionWS.xz);

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // ---- Water depth under this pixel ----
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float surfaceEyeDepth = input.screenPos.w;
                float depthDiff = max(0.0, sceneEyeDepth - surfaceEyeDepth);

                float depthT = saturate(depthDiff / max(_DepthMaxDistance, 0.01));
                float4 col = lerp(_ShallowColor, _DeepColor, depthT);

                // ---- Lighting ----
                float3 N = RippleNormal(input.positionWS.xz);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);

                float spec = pow(saturate(dot(N, H)), _SpecularSharpness) * _SpecularStrength;
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);

                col.rgb = lerp(col.rgb, _FresnelColor.rgb, fresnel * 0.6);
                col.rgb += mainLight.color * spec;
                col.a = saturate(col.a + fresnel * 0.3 + spec);

                // Soft edge where the surface touches geometry.
                col.a *= saturate(depthDiff * 10.0);

                // ---- Shore foam ----
                float pulse = 0.85 + 0.15 * sin(_Time.y * 1.5 + input.positionWS.x * 0.5);
                float foamMask = saturate(1.0 - depthDiff / max(_FoamDistance * pulse, 0.001));
                float foamNoise = ValueNoise(input.positionWS.xz * _FoamScale + _Time.y * _FoamSpeed);
                float foam = saturate((foamMask - foamNoise * 0.6) * 6.0);

                col.rgb = lerp(col.rgb, _FoamColor.rgb, foam);
                col.a = max(col.a, foam * _FoamColor.a);

                col.rgb = MixFog(col.rgb, input.fogFactor);

                return half4(col);
            }
            ENDHLSL
        }
    }
}
