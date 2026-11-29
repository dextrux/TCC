Shader "Custom/LocalVolumetricFog"
{
    Properties
    {
        [Header(Aparencia)]
        _Color("Cor da neblina", Color) = (0.85, 0.88, 0.92, 1)
        _Density("Densidade", Range(0, 5)) = 0.35
        _AmbientIntensity("Luz ambiente", Range(0, 2)) = 0.6

        [Header(Formato do volume)]
        [Enum(Caixa, 0, Torus, 1)] _Shape("Formato", Float) = 0
        _EdgeFade("Suavizar bordas (caixa)", Range(0.001, 0.5)) = 0.2
        _HeightFade("Dissipar no topo", Range(0, 1)) = 0.7
        _TorusRadius("Torus - raio ate o centro do anel (m)", Float) = 6
        _TorusThickness("Torus - espessura do anel (m)", Float) = 2
        _TorusSoftness("Torus - suavidade da borda", Range(0.01, 1)) = 0.6

        [Header(Ruido procedural)]
        _NoiseScale("Escala do ruido", Float) = 0.15
        _NoiseStrength("Forca do ruido", Range(0, 1)) = 0.8
        _DensityThreshold("Corte (buracos)", Range(0, 0.95)) = 0.3
        _Wind("Vento (m/s, xyz)", Vector) = (0.6, 0.05, 0.25, 0)

        [Header(Luz principal sol ou lua)]
        [HDR]_LightTint("Cor da luz na neblina", Color) = (1, 1, 1, 1)
        _LightIntensity("Intensidade luz principal (0 desliga)", Range(0, 10)) = 1
        _Anisotropy("Brilho contra o sol", Range(-0.9, 0.9)) = 0.5

        [Header(Luzes locais tocha lamparina lanterna)]
        [Toggle(_FOG_LOCAL_LIGHTS)] _LocalLights("Usar Point e Spot Lights", Float) = 1
        _LocalLightIntensity("Intensidade luzes locais", Range(0, 20)) = 3
        _LocalAnisotropy("Brilho contra a luz local", Range(-0.9, 0.9)) = 0.3

        [Header(Qualidade)]
        [IntRange]_Steps("Passos", Range(8, 128)) = 40
        _Jitter("Jitter (anti-banding)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "LocalVolumetricFog"
            Tags { "LightMode" = "UniversalForward" }

            // Cor pré-multiplicada; só faces de trás (funciona com a câmera dentro do volume);
            // ZTest Always porque o corte por objetos é feito manualmente com o depth.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma shader_feature_local _FOG_LOCAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4  _Color;
                float  _Density;
                float  _AmbientIntensity;
                float  _Shape;
                float  _EdgeFade;
                float  _HeightFade;
                float  _TorusRadius;
                float  _TorusThickness;
                float  _TorusSoftness;
                float  _NoiseScale;
                float  _NoiseStrength;
                float  _DensityThreshold;
                float4 _Wind;
                half4  _LightTint;
                float  _LightIntensity;
                float  _Anisotropy;
                float  _LocalLightIntensity;
                float  _LocalAnisotropy;
                float  _Steps;
                float  _Jitter;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }


            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                float n000 = Hash13(i);
                float n100 = Hash13(i + float3(1, 0, 0));
                float n010 = Hash13(i + float3(0, 1, 0));
                float n110 = Hash13(i + float3(1, 1, 0));
                float n001 = Hash13(i + float3(0, 0, 1));
                float n101 = Hash13(i + float3(1, 0, 1));
                float n011 = Hash13(i + float3(0, 1, 1));
                float n111 = Hash13(i + float3(1, 1, 1));

                return lerp(
                    lerp(lerp(n000, n100, u.x), lerp(n010, n110, u.x), u.y),
                    lerp(lerp(n001, n101, u.x), lerp(n011, n111, u.x), u.y),
                    u.z);
            }

            float Fbm(float3 p)
            {
                float v = 0.0;
                float a = 0.5;
                [unroll]
                for (int o = 0; o < 3; o++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.02 + 17.3;
                    a *= 0.5;
                }
                return v / 0.875;
            }

            float InterleavedNoise(float2 pixel, float frame)
            {
                pixel += 5.588238 * frame;
                return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
            }


            // Henyey-Greenstein multiplicada por 4*PI (isotrópico = 1).
            float Phase(float cosTheta, float g)
            {
                float g2 = g * g;
                return (1.0 - g2) / pow(max(1.0 + g2 - 2.0 * g * cosTheta, 1e-4), 1.5);
            }

            float ShapeMask(float3 pOS, float3 objScale)
            {
                if (_Shape > 0.5)
                {
                    float3 p = pOS * objScale;
                    float2 q = float2(length(p.xz) - _TorusRadius, p.y);
                    float  d = length(q) - _TorusThickness;          // < 0 dentro do anel
                    float  fade = max(_TorusThickness * _TorusSoftness, 1e-3);
                    return smoothstep(0.0, fade, -d);
                }
                float3 b = 0.5 - abs(pOS);
                return smoothstep(0.0, _EdgeFade, min(b.x, min(b.y, b.z)));
            }

            float SampleDensity(float3 pWS, float3 pOS, float3 objScale)
            {
                float edge = ShapeMask(pOS, objScale);
                if (edge <= 0.0) return 0.0;

                // Mais denso embaixo, dissipando para o topo
                float h = saturate(pOS.y + 0.5);
                float height = lerp(1.0, 1.0 - smoothstep(0.0, 1.0, h), _HeightFade);

                // Ruído em espaço de mundo + vento
                float n = Fbm((pWS + _Wind.xyz * _Time.y) * _NoiseScale);
                float shaped = saturate((n - _DensityThreshold) / max(1.0 - _DensityThreshold, 1e-3));
                float noise = lerp(1.0, shaped, _NoiseStrength);

                return _Density * edge * height * noise;
            }

            #if defined(_FOG_LOCAL_LIGHTS) && (defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS) || defined(_CLUSTER_LIGHT_LOOP))
                #define FOG_HAS_LOCAL_LIGHTS 1
            #endif

            // Soma Point e Spot Lights que atingem este ponto (Forward e Forward+).
            float3 LocalLights(float3 pWS, float3 rayDirWS, float2 screenUV)
            {
                float3 sum = 0.0;
            #if defined(FOG_HAS_LOCAL_LIGHTS)
                InputData inputData = (InputData)0;   // os macros de loop usam esse nome
                inputData.positionWS = pWS;
                inputData.normalizedScreenSpaceUV = screenUV;

                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, pWS, half4(1, 1, 1, 1));
                    // Limita o 1/d² perto da chama para não estourar em branco
                    float atten = min(light.distanceAttenuation, 4.0) * light.shadowAttenuation;
                    float ph    = Phase(dot(rayDirWS, light.direction), _LocalAnisotropy);
                    sum += light.color * atten * ph;
                LIGHT_LOOP_END
                sum *= _LocalLightIntensity;
            #endif
                return sum;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 camPosWS = GetCameraPositionWS();
                float3 rayDirWS = normalize(i.positionWS - camPosWS);

                // Raio no espaço do objeto. A direção NÃO é normalizada,
                // assim o parâmetro t vale igual nos dois espaços.
                float3 roOS = TransformWorldToObject(camPosWS);
                float3 rdOS = TransformWorldToObjectDir(rayDirWS, false);

                // Interseção raio x caixa [-0.5, 0.5]
                float3 invRd  = 1.0 / rdOS;
                float3 t0     = (-0.5 - roOS) * invRd;
                float3 t1     = ( 0.5 - roOS) * invRd;
                float3 tMin3  = min(t0, t1);
                float3 tMax3  = max(t0, t1);
                float  tEnter = max(max(tMin3.x, tMin3.y), tMin3.z);
                float  tExit  = min(min(tMax3.x, tMax3.y), tMax3.z);

                // Para o raio onde há geometria opaca
                float2 screenUV = i.positionCS.xy / _ScaledScreenParams.xy;
                float  rawDepth = SampleSceneDepth(screenUV);
                float3 camFwd   = -UNITY_MATRIX_V[2].xyz;
                float  sceneDist = LinearEyeDepth(rawDepth, _ZBufferParams) / max(dot(rayDirWS, camFwd), 1e-4);

                float tNear = max(tEnter, 0.0);
                float tFar  = min(tExit, sceneDist);
                if (tFar <= tNear) return half4(0, 0, 0, 0);

                int   steps    = max((int)_Steps, 1);
                float stepSize = (tFar - tNear) / steps;
                float frame    = fmod(floor(_Time.y * 60.0), 64.0);
                float t        = tNear + stepSize * _Jitter * InterleavedNoise(i.positionCS.xy, frame);

                // Termos constantes ao longo do raio
                float3 lightDir = _MainLightPosition.xyz;
                float  phase    = Phase(dot(rayDirWS, lightDir), _Anisotropy);
                half3  ambient  = SampleSH(half3(0, 1, 0)) * _AmbientIntensity;

                float3 objScale = float3(length(UNITY_MATRIX_M._m00_m10_m20),
                                         length(UNITY_MATRIX_M._m01_m11_m21),
                                         length(UNITY_MATRIX_M._m02_m12_m22));

                float  transmittance = 1.0;
                float3 scattered     = 0.0;

                [loop]
                for (int s = 0; s < steps; s++)
                {
                    float3 pWS = camPosWS + rayDirWS * t;
                    float3 pOS = roOS + rdOS * t;

                    float density = SampleDensity(pWS, pOS, objScale);
                    if (density > 0.0005)
                    {
                        float3 sun = 0.0;
                        if (_LightIntensity > 0.0)
                        {
                            float4 shadowCoord = TransformWorldToShadowCoord(pWS);
                            Light  light       = GetMainLight(shadowCoord, pWS, half4(1, 1, 1, 1));
                            sun = light.color * _LightTint.rgb * _LightIntensity
                                * phase * light.shadowAttenuation;
                        }

                        float3 local = LocalLights(pWS, rayDirWS, screenUV);

                        // Integração com conservação de energia (Beer-Lambert)
                        float stepT = exp(-density * stepSize);
                        scattered     += transmittance * (sun + local + ambient) * _Color.rgb * (1.0 - stepT);
                        transmittance *= stepT;

                        if (transmittance < 0.01) break;
                    }
                    t += stepSize;
                }

                return half4(scattered, 1.0 - transmittance);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
