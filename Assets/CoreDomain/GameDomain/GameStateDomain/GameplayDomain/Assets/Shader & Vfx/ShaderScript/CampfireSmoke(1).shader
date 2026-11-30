Shader "Custom/CampfireSmoke"
{
    Properties
    {
        [Header(Cor e densidade)]
        _Color("Cor da fumaca", Color) = (0.32, 0.32, 0.34, 1)
        _Density("Densidade", Range(0, 10)) = 2.5

        [Header(Luz)]
        _LightIntensity("Luz da lua ou sol", Range(0, 10)) = 1
        _Ambient("Luz ambiente", Range(0, 3)) = 0.5
        _SelfShadow("Sombra propria (volume)", Range(0, 4)) = 1.5
        [HDR]_FireColor("Brilho do fogo na base", Color) = (1.5, 0.5, 0.12, 1)
        _FireGlowHeight("Altura do brilho do fogo", Range(0.01, 0.5)) = 0.06

        [Header(Formato da coluna)]
        _BaseWidth("Largura na base", Range(0.01, 1)) = 0.1
        _TopWidth("Largura no topo", Range(0.05, 1)) = 0.9
        _Lean("Inclinacao pelo vento", Range(-1, 1)) = 0.4
        _Turbulence("Curvas", Range(0, 1)) = 0.5
        _TopFade("Inicio do sumico no alto", Range(0.1, 0.98)) = 0.8

        [Header(Movimento e textura)]
        _RiseSpeed("Velocidade de subida (m/s)", Float) = 2
        _NoiseScale("Tamanho dos rolos (menor = maiores)", Float) = 0.5
        _NoiseStrength("Fiapos nas bordas", Range(0, 1)) = 0.8
        _Puffs("Bolotas ao longo da coluna", Range(0, 1)) = 0.6

        [Header(Qualidade)]
        [IntRange]_Steps("Passos", Range(8, 96)) = 40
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
            Name "CampfireSmoke"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Density;
                float _LightIntensity;
                float _Ambient;
                float _SelfShadow;
                half4 _FireColor;
                float _FireGlowHeight;
                float _BaseWidth;
                float _TopWidth;
                float _Lean;
                float _Turbulence;
                float _TopFade;
                float _RiseSpeed;
                float _NoiseScale;
                float _NoiseStrength;
                float _Puffs;
                float _Steps;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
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

            // ---------- Ruído procedural ----------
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
                return lerp(
                    lerp(lerp(Hash13(i),                   Hash13(i + float3(1, 0, 0)), u.x),
                         lerp(Hash13(i + float3(0, 1, 0)), Hash13(i + float3(1, 1, 0)), u.x), u.y),
                    lerp(lerp(Hash13(i + float3(0, 0, 1)), Hash13(i + float3(1, 0, 1)), u.x),
                         lerp(Hash13(i + float3(0, 1, 1)), Hash13(i + float3(1, 1, 1)), u.x), u.y),
                    u.z);
            }

            float Fbm(float3 p)
            {
                float v = 0.0, a = 0.5;
                [unroll] for (int o = 0; o < 4; o++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.07 + 11.7;
                    a *= 0.5;
                }
                return v / 0.9375;
            }

            float InterleavedNoise(float2 pixel, float frame)
            {
                pixel += 5.588238 * frame;
                return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
            }

            // ---------- Fumaça ----------
            // pOS: posição no cubo (-0.5..0.5). pWS: posição no mundo. h: altura 0..1.
            float SmokeDensity(float3 pOS, float3 pWS, out float h)
            {
                h = saturate(pOS.y + 0.5);
                float vertical = smoothstep(0.0, 0.02, h) * (1.0 - smoothstep(_TopFade, 1.0, h));
                if (vertical <= 0.0) return 0.0;

                // Tudo "sobe" com o tempo
                float3 rising = pWS - float3(0.0, _RiseSpeed * _Time.y, 0.0);

                // Curvas da coluna (mais fortes no alto)
                float3 sp = rising * 0.12;
                float2 swirl = float2(ValueNoise(sp), ValueNoise(sp + float3(19.3, 0.0, 7.1))) - 0.5;
                float2 center = float2(_Lean * 0.22 * h * h, 0.0) + swirl * _Turbulence * 0.35 * h;

                // Bolotas: o raio aumenta e diminui ao longo da altura, subindo junto
                float puff = ValueNoise(float3(rising.x * 0.05, rising.y * 0.35 * _NoiseScale, rising.z * 0.05));
                float radius = lerp(_BaseWidth, _TopWidth, sqrt(h)) * 0.2;
                radius *= lerp(1.0, lerp(0.55, 1.45, puff), _Puffs);
                radius = max(radius, 1e-3);

                float r01 = length(pOS.xz - center) / radius;   // 0 = centro, 1 = borda
                if (r01 > 1.6) return 0.0;

                // Bordas comidas pelo ruído = fiapos de fumaça
                float n = Fbm(rising * float3(1.0, 0.7, 1.0) * _NoiseScale);
                float body = (1.0 - r01) * 1.6 + (n - 0.5) * 2.2 * _NoiseStrength;
                float shape = smoothstep(0.05, 0.7, body);

                // Mais densa perto do fogo, mais rala no alto
                float thin = lerp(1.0, 0.45, h);

                return _Density * shape * vertical * thin;
            }

            float Phase(float cosTheta, float g)
            {
                float g2 = g * g;
                return (1.0 - g2) / pow(max(1.0 + g2 - 2.0 * g * cosTheta, 1e-4), 1.5);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 camPosWS = GetCameraPositionWS();
                float3 rayDirWS = normalize(i.positionWS - camPosWS);

                float3 roOS = TransformWorldToObject(camPosWS);
                float3 rdOS = TransformWorldToObjectDir(rayDirWS, false); // sem normalizar

                // Entrada e saída do cubo
                float3 invRd = 1.0 / rdOS;
                float3 t0 = (-0.5 - roOS) * invRd;
                float3 t1 = ( 0.5 - roOS) * invRd;
                float3 tmn = min(t0, t1);
                float3 tmx = max(t0, t1);
                float tEnter = max(max(tmn.x, tmn.y), tmn.z);
                float tExit  = min(min(tmx.x, tmx.y), tmx.z);

                // Para em objetos opacos
                float2 screenUV  = i.positionCS.xy / _ScaledScreenParams.xy;
                float  rawDepth  = SampleSceneDepth(screenUV);
                float3 camFwd    = -UNITY_MATRIX_V[2].xyz;
                float  sceneDist = LinearEyeDepth(rawDepth, _ZBufferParams) / max(dot(rayDirWS, camFwd), 1e-4);

                float tNear = max(tEnter, 0.0);
                float tFar  = min(tExit, sceneDist);
                if (tFar <= tNear) return half4(0, 0, 0, 0);

                int   steps    = max((int)_Steps, 1);
                float stepSize = (tFar - tNear) / steps;
                float frame    = fmod(floor(_Time.y * 60.0), 64.0);
                float t        = tNear + stepSize * InterleavedNoise(i.positionCS.xy, frame);

                // Luz
                Light  mainLight = GetMainLight();
                float3 lightDirWS = mainLight.direction;
                float3 lightDirOS = TransformWorldToObjectDir(lightDirWS, false);
                float  ph        = Phase(dot(rayDirWS, lightDirWS), 0.2);
                float3 sun       = mainLight.color * _LightIntensity * ph;
                float3 ambient   = SampleSH(half3(0, 1, 0)) * _Ambient;
                const float shadowDist = 1.0; // metros até a amostra de sombra

                float  transmittance = 1.0;
                float3 color         = 0.0;

                [loop]
                for (int s = 0; s < steps; s++)
                {
                    float3 pWS = camPosWS + rayDirWS * t;
                    float3 pOS = roOS + rdOS * t;

                    float h;
                    float density = SmokeDensity(pOS, pWS, h);
                    if (density > 0.001)
                    {
                        // Sombra própria: quanta fumaça existe entre o ponto e a lua
                        float hs;
                        float occl = SmokeDensity(pOS + lightDirOS * shadowDist, pWS + lightDirWS * shadowDist, hs);
                        float selfShadow = exp(-occl * shadowDist * _SelfShadow);

                        float  stepT = exp(-density * stepSize);
                        float3 lit   = (sun * selfShadow + ambient) * _Color.rgb;
                        float3 fire  = _FireColor.rgb * (1.0 - smoothstep(0.0, _FireGlowHeight, h));

                        color         += transmittance * (lit + fire) * (1.0 - stepT);
                        transmittance *= stepT;
                        if (transmittance < 0.01) break;
                    }
                    t += stepSize;
                }

                return half4(color, 1.0 - transmittance);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
