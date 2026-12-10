Shader "Showroom/HologramDissolve"
{
    Properties
    {
        _HoloColor ("Hologram Color", Color) = (0.05, 0.82, 1.0, 1)
        _EdgeColor ("Dissolve Edge Glow", Color) = (1.0, 0.35, 0.08, 1)
        _FresnelPower ("Fresnel Rim Power", Range(0.5, 6.0)) = 2.2
        _ScanlineFreq ("Scanline Frequency", Range(10, 180)) = 75.0
        _ScanlineSpeed ("Scanline Speed", Range(-10, 10)) = 2.8
        _DissolveAmount ("Dissolve Amount", Range(0, 1)) = 0.0
        _EdgeWidth ("Dissolve Edge Width", Range(0.01, 0.2)) = 0.07
        _NoiseScale ("3D Noise Scale", Range(1, 20)) = 5.5
        _Alpha ("Base Opacity", Range(0.1, 1.0)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "HologramForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _HoloColor;
                float4 _EdgeColor;
                float _FresnelPower;
                float _ScanlineFreq;
                float _ScanlineSpeed;
                float _DissolveAmount;
                float _EdgeWidth;
                float _NoiseScale;
                float _Alpha;
            CBUFFER_END

            // Procedural 3D value noise for smooth dissolve pattern (no external texture needed)
            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = hash31(i + float3(0,0,0));
                float n100 = hash31(i + float3(1,0,0));
                float n010 = hash31(i + float3(0,1,0));
                float n110 = hash31(i + float3(1,1,0));
                float n001 = hash31(i + float3(0,0,1));
                float n101 = hash31(i + float3(1,0,1));
                float n011 = hash31(i + float3(0,1,1));
                float n111 = hash31(i + float3(1,1,1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);
                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                // Subtle holographic glitch micro-shimmer on vertices
                float glitch = sin(_Time.y * 18.0 + posWS.y * 24.0) * 0.0025 * saturate(_DissolveAmount + 0.25);
                posWS.x += glitch;

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float n = noise3D(IN.positionWS * _NoiseScale);
                float dissolveDelta = n - _DissolveAmount;
                clip(dissolveDelta);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Fresnel edge intensity
                float fresnel = pow(1.0 - abs(dot(N, V)), _FresnelPower);

                // Animated horizontal scanlines
                float scan = 0.65 + 0.35 * sin(IN.positionWS.y * _ScanlineFreq - _Time.y * _ScanlineSpeed * 6.2831);

                // Dissolve glowing edge band
                float edgeMask = 1.0 - smoothstep(0.0, _EdgeWidth, dissolveDelta);
                edgeMask *= step(0.001, _DissolveAmount);

                float3 holo = _HoloColor.rgb * (0.45 + 1.85 * fresnel) * scan;
                float3 finalCol = lerp(holo, _EdgeColor.rgb * 3.0, edgeMask);
                float finalAlpha = saturate(_Alpha * (0.35 + fresnel * 0.9) * scan + edgeMask);

                return half4(finalCol, finalAlpha);
            }
            ENDHLSL
        }
    }
}
