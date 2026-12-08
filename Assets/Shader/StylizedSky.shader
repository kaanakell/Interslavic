Shader "Interslavic/Stylized Sky"
{
    // Procedural skybox with drifting clouds and a sun that follows your Directional Light.
    // Assign a material using it under Window > Rendering > Lighting > Environment > Skybox Material.
    Properties
    {
        [Header(Sky)]
        _ZenithColor ("Zenith Color", Color) = (0.18, 0.40, 0.78, 1)
        _HorizonColor ("Horizon Color (match your fog)", Color) = (0.72, 0.80, 0.86, 1)
        _GradientPower ("Gradient Power", Range(0.1, 4)) = 0.6

        [Header(Sun)]
        _SunColor ("Sun Color", Color) = (1.0, 0.95, 0.80, 1)
        _SunSharpness ("Sun Sharpness", Range(50, 5000)) = 1500
        _SunStrength ("Sun Strength", Range(0, 5)) = 2

        [Header(Clouds)]
        _CloudColor ("Cloud Light Color", Color) = (1, 1, 1, 1)
        _CloudShadowColor ("Cloud Shadow Color", Color) = (0.62, 0.68, 0.78, 1)
        _CloudScale ("Cloud Scale", Float) = 1.2
        _Coverage ("Coverage (higher = fewer clouds)", Range(0, 1)) = 0.5
        _Softness ("Edge Softness", Range(0.01, 0.6)) = 0.25
        _CloudOpacity ("Cloud Opacity", Range(0, 1)) = 0.95
        _CloudSpeed ("Cloud Speed", Float) = 0.01
        _CloudDirection ("Cloud Direction (xy)", Vector) = (1, 0.3, 0, 0)
        _HorizonBias ("Horizon Bias", Range(0.05, 1)) = 0.3
        _HorizonFade ("Horizon Fade", Range(0.01, 0.6)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "Sky"
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _HorizonColor;
                float _GradientPower;
                float4 _SunColor;
                float _SunSharpness;
                float _SunStrength;
                float4 _CloudColor;
                float4 _CloudShadowColor;
                float _CloudScale;
                float _Coverage;
                float _Softness;
                float _CloudOpacity;
                float _CloudSpeed;
                float4 _CloudDirection;
                float _HorizonBias;
                float _HorizonFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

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

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.03 + 17.1;
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                float up = saturate(d.y);

                // Sky gradient.
                float3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, _GradientPower));

                // Sun follows the main directional light.
                Light sun = GetMainLight();
                float3 sd = normalize(sun.direction);
                float sunDot = saturate(dot(d, sd));
                sky += _SunColor.rgb * (pow(sunDot, _SunSharpness) * _SunStrength + pow(sunDot, 8.0) * 0.1);

                // Clouds on a flat plane projected onto the dome.
                float2 uv = d.xz / (max(d.y, 0.0) + _HorizonBias) * _CloudScale
                          + _CloudDirection.xy * (_Time.y * _CloudSpeed);

                float n = Fbm(uv);
                float cloud = smoothstep(_Coverage, _Coverage + _Softness, n);

                // Cheap lighting: compare the noise with a sample shifted toward the sun.
                float2 sunOffset = normalize(sd.xz + 0.0001) * 0.08;
                float lit = saturate(0.5 + (n - Fbm(uv + sunOffset)) * 4.0);
                float3 cloudCol = lerp(_CloudShadowColor.rgb, _CloudColor.rgb, lit);

                // Fade clouds out toward the horizon so they melt into the fog colour.
                cloud *= smoothstep(0.0, _HorizonFade, d.y);

                float3 col = lerp(sky, cloudCol, cloud * _CloudOpacity);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
