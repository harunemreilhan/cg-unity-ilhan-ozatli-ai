Shader "Showroom/CarPaint_LambertBlinnPhongFresnel"
{
    Properties
    {
        _BaseColor ("Paint Base Color", Color) = (0.78, 0.06, 0.10, 1)
        _SpecColor ("Specular Clearcoat Color", Color) = (1, 0.98, 0.95, 1)
        _FresnelColor ("Fresnel Rim Color", Color) = (1, 0.45, 0.35, 1)
        _AmbientColor ("Ambient Tint", Color) = (0.14, 0.16, 0.22, 1)
        _Shininess ("Blinn-Phong Shininess", Range(8, 256)) = 96
        _SpecStrength ("Specular Strength", Range(0, 3)) = 1.35
        _FresnelPower ("Fresnel Power", Range(1, 8)) = 3.2
        _FresnelStrength ("Fresnel Strength", Range(0, 2)) = 0.75
        _BumpMap ("Micro-Flake Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 0.35
        _ShadingMode ("Shading Mode (0=PerPixel, 1=Gouraud, 2=Flat)", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float4 tangentWS   : TEXCOORD2;
                float2 uv          : TEXCOORD3;
                float3 gouraudCol  : TEXCOORD4;
                float4 shadowCoord : TEXCOORD5;
            };

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _SpecColor;
                float4 _FresnelColor;
                float4 _AmbientColor;
                float4 _BumpMap_ST;
                float _Shininess;
                float _SpecStrength;
                float _FresnelPower;
                float _FresnelStrength;
                float _BumpScale;
                float _ShadingMode;
            CBUFFER_END

            // Hand-written Lambert diffuse + Blinn-Phong specular + Fresnel clearcoat lighting model
            float3 EvaluateCarPaintLighting(float3 N, float3 L, float3 V, float3 lightCol, float shadowAtten)
            {
                // 1. Lambert Diffuse: max(0, dot(N, L))
                float ndotl = saturate(dot(N, L));
                float3 diffuse = _BaseColor.rgb * lightCol * ndotl * shadowAtten;

                // 2. Blinn-Phong Specular: pow(max(0, dot(N, H)), shininess)
                float3 H = normalize(L + V);
                float ndoth = saturate(dot(N, H));
                float specTerm = pow(ndoth, _Shininess) * _SpecStrength;
                float3 specular = _SpecColor.rgb * lightCol * specTerm * shadowAtten;

                // 3. Secondary broad metallic flake sheen
                float sheenTerm = pow(ndoth, max(4.0, _Shininess * 0.15)) * 0.28;
                float3 sheen = _BaseColor.rgb * lightCol * sheenTerm * shadowAtten;

                // 4. Fresnel Rim (Schlick-style approximation) for automotive clearcoat
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower) * _FresnelStrength;
                float3 rim = lerp(_BaseColor.rgb, _FresnelColor.rgb, 0.65) * fresnel;

                // 5. Hemisphere Ambient + Environment Sky Reflection approximation
                float hemi = N.y * 0.5 + 0.5;
                float3 ambient = _BaseColor.rgb * lerp(_AmbientColor.rgb * 0.55, _AmbientColor.rgb * 1.45, hemi);

                // Crisp studio clearcoat environment reflection from Poly Haven HDRI / Reflection Probe
                float3 R = reflect(-V, N);
                float3 envCol = GlossyEnvironmentReflection(R, 0.08, 1.0);
                float3 clearcoatEnv = envCol * (0.28 + 0.65 * fresnel);

                return ambient + diffuse + sheen + specular + rim + clearcoatEnv;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normalize(normInputs.normalWS);
                OUT.tangentWS = float4(normalize(normInputs.tangentWS), IN.tangentOS.w);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BumpMap);
                OUT.shadowCoord = GetShadowCoord(posInputs);

                // Pre-compute Gouraud-like per-vertex lighting for ShadingMode == 1 comparison
                Light mainLight = GetMainLight();
                float3 V = normalize(GetWorldSpaceViewDir(posInputs.positionWS));
                OUT.gouraudCol = EvaluateCarPaintLighting(OUT.normalWS, normalize(mainLight.direction), V, mainLight.color, 1.0);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Mode 1: Gouraud-like per-vertex interpolated shading
                if (_ShadingMode > 0.5 && _ShadingMode < 1.5)
                {
                    return half4(IN.gouraudCol, 1.0);
                }

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 N;

                // Mode 2: Flat shading using screen-space partial derivatives (ddx / ddy)
                if (_ShadingMode >= 1.5)
                {
                    float3 dpdx = ddx(IN.positionWS);
                    float3 dpdy = ddy(IN.positionWS);
                    N = normalize(cross(dpdy, dpdx));
                }
                else
                {
                    // Mode 0: Per-pixel normal-mapped Blinn-Phong + Fresnel shading
                    float3 nWS = normalize(IN.normalWS);
                    float3 tWS = normalize(IN.tangentWS.xyz);
                    float3 bWS = normalize(cross(nWS, tWS) * IN.tangentWS.w);
                    float3x3 TBN = float3x3(tWS, bWS, nWS);

                    float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv * 10.0), _BumpScale);
                    N = normalize(mul(normalTS, TBN));
                }

                Light mainLight = GetMainLight(IN.shadowCoord);
                float3 col = EvaluateCarPaintLighting(N, normalize(mainLight.direction), V, mainLight.color, mainLight.shadowAttenuation);

                // Add a crisp warm showroom key fill contribution from overhead studio direction
                float3 studioDir = normalize(float3(-0.35, 0.88, -0.32));
                col += EvaluateCarPaintLighting(N, studioDir, V, float3(0.42, 0.48, 0.58), 1.0) * 0.45;

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // ShadowCaster pass so the car casts crisp real-time shadows onto the turntable and marble floor
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return OUT;
            }

            half4 ShadowPassFragment(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
