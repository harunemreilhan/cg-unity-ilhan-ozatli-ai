Shader "Showroom/VertexWaveBanner"
{
    Properties
    {
        _PrimaryColor ("Banner Primary Color", Color) = (0.08, 0.11, 0.18, 1)
        _AccentColor ("Banner Accent Stripe", Color) = (0.85, 0.12, 0.16, 1)
        _WaveAmplitude ("GPU Wave Amplitude", Range(0, 0.35)) = 0.09
        _WaveFrequency ("Wave Frequency", Range(1, 12)) = 4.2
        _WaveSpeed ("Wave Speed", Range(0, 8)) = 2.4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float waveVal     : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _PrimaryColor;
                float4 _AccentColor;
                float _WaveAmplitude;
                float _WaveFrequency;
                float _WaveSpeed;
            CBUFFER_END

            // Bonus [B] 3.1: Custom GPU vertex-displacement shader (wind ripples on showroom silk banner)
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;

                // Pin top edge (uv.y == 1), allow free wind wave motion toward bottom (uv.y == 0)
                float pinFactor = saturate(1.0 - IN.uv.y);
                float phase = IN.uv.y * _WaveFrequency * 3.14159 - _Time.y * _WaveSpeed + IN.uv.x * 2.5;
                float disp = (sin(phase) * 0.7 + cos(phase * 1.7 + IN.uv.x * 4.0) * 0.3) * _WaveAmplitude * pinFactor;

                posOS.z += disp;

                OUT.positionCS = TransformObjectToHClip(posOS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.waveVal = disp;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Sleek procedural showroom banner stripes
                float stripe = step(0.44, IN.uv.x) * step(IN.uv.x, 0.56);
                float border = step(IN.uv.x, 0.06) + step(0.94, IN.uv.x);
                float3 albedo = lerp(_PrimaryColor.rgb, _AccentColor.rgb, saturate(stripe + border * 0.6));

                // Subtle fabric fold shading from GPU wave displacement
                Light mainLight = GetMainLight();
                float3 N = normalize(IN.normalWS);
                float ndotl = abs(dot(N, normalize(mainLight.direction)));
                float foldShade = 0.75 + 0.25 * (IN.waveVal / max(0.001, _WaveAmplitude));

                float3 col = albedo * (0.35 + 0.65 * ndotl * mainLight.color) * foldShade;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
