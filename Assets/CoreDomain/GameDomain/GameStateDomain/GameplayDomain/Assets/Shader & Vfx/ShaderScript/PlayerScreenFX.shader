Shader "Hidden/PlayerScreenFX"
{
    Properties
    {
        [Header(Sangue na Tela)]
        _BloodColor     ("Cor do Sangue Fresco", Color) = (0.55, 0.02, 0.03, 1)
        _BloodDarkColor ("Cor do Sangue Secando", Color) = (0.18, 0.01, 0.01, 1)
        _BloodOpacity   ("Opacidade do Sangue", Range(0, 1)) = 0.9
        _DripSpeed      ("Velocidade do Escorrer", Range(0, 3)) = 0.6
        _DripCount      ("Escorridos por Mancha", Range(0, 5)) = 3
        _Droplets       ("Gotas em Volta de Cada Mancha", Range(0, 16)) = 9
        _HitFlashColor  ("Cor do Flash de Dano / Vida Baixa", Color) = (0.6, 0.0, 0.0, 1)
 
        [Header(Sanidade)]
        _BlurRadius          ("Desfoque Maximo (pixels)", Range(0, 20)) = 8
        _ChromaticAberration ("Aberracao Cromatica", Range(0, 0.03)) = 0.008
        _DoubleVision        ("Visao Dupla", Range(0, 0.05)) = 0.015
        _WarpStrength        ("Distorcao Ondulante", Range(0, 0.05)) = 0.012
        _Desaturate          ("Perda de Cor", Range(0, 1)) = 0.75
        _SanityTint          ("Cor da Borda Escura", Color) = (0.03, 0.0, 0.05, 1)
        _VeinColor           ("Cor das Veias", Color) = (0.06, 0.0, 0.02, 1)
 
        [Header(Morte)]
        _DeathColor    ("Cor da Borda ao Morrer", Color) = (0.08, 0.0, 0.0, 1)
        _DeathTint     ("Tom da Imagem ao Morrer", Color) = (1.0, 0.35, 0.3, 1)
        _DeathTunnel   ("Suavidade do Tunel", Range(0.1, 1.5)) = 0.55
 
        [Header(Inimigo Te Vendo)]
        _WatchSuspicious ("Cor Desconfiado", Color) = (1, 0.75, 0.15, 1)
        _WatchAlert      ("Cor Alerta (te viu)", Color) = (1, 0.08, 0.05, 1)
        _WatchArcWidth   ("Largura do Arco (radianos)", Range(0.1, 1.5)) = 0.45
        _WatchEdge       ("Espessura na Borda", Range(0.05, 0.5)) = 0.2
    }
 
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
 
        Pass
        {
            Name "PlayerScreenFX"
 
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
 
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 
            TEXTURE2D_X(_BlitTexture);
 
            float4 _BloodColor, _BloodDarkColor, _HitFlashColor;
            float  _BloodOpacity, _DripSpeed, _DripCount, _Droplets;
            float  _BlurRadius, _ChromaticAberration, _DoubleVision, _WarpStrength, _Desaturate;
            float4 _SanityTint, _VeinColor;
            float4 _WatchSuspicious, _WatchAlert;
            float4 _DeathColor, _DeathTint;
            float  _DeathTunnel;
            float  _WatchArcWidth, _WatchEdge;
 
            // ---- globais por camera (PlayerScreenEffects.cs) ----
            #define MAX_SPLATS 6
            #define MAX_WATCHERS 4
            float4 _PFX_SplatA[MAX_SPLATS];      // xy = centro (uv), z = tamanho, w = rotacao
            float4 _PFX_SplatB[MAX_SPLATS];      // x = seed, y = idade (s), z = forca 0..1
            float  _PFX_SplatCount;
            float  _PFX_HitFlash;                // 0..1 flash vermelho do golpe
            float  _PFX_LowHealth;               // 0..1 vida baixa (pulsa)
            float  _PFX_Insanity;                // 0 = normal, 1 = sanidade zerada
            float  _PFX_Death;                   // 0 = vivo, 1 = morte completa (tela preta)
            float4 _PFX_Watchers[MAX_WATCHERS];  // x = angulo na tela (rad), y = deteccao 0..1, z = alerta 0/1
            float  _PFX_WatcherCount;
 
            struct Attributes { uint vertexID : SV_VertexID; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 texcoord   : TEXCOORD0;
            };
 
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                o.texcoord   = GetFullScreenTriangleTexCoord(input.vertexID);
                return o;
            }
 
            // ---------- ruido ----------
            float hash11(float p) { return frac(sin(p * 127.1 + 31.7) * 43758.5453123); }
 
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
 
            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), u.x), u.y);
            }
 
            float fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 3; k++) { v += a * vnoise(p); p = p * 2.03 + 11.7; a *= 0.5; }
                return v / 0.875;
            }
 
            float smax(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (a - b) / k);
                return lerp(b, a, h) + k * h * (1.0 - h);
            }
 
            float3 SampleScene(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }
 
            // ---------- sanidade ----------
            float3 SanityPass(float2 uv, float ins, float t, float aspect)
            {
                float2 c = uv - 0.5;
 
                // distorcao ondulante
                float2 warp = float2(sin(uv.y * 11.0 + t * 1.7), cos(uv.x * 9.0 + t * 1.3));
                warp += (float2(vnoise(uv * 3.0 + t * 0.25), vnoise(uv * 3.0 + 17.0 - t * 0.2)) - 0.5) * 2.0;
                uv += warp * _WarpStrength * ins;
 
                float2 px     = 1.0 / _ScreenParams.xy;
                float  radius = _BlurRadius * ins;
                float2 caDir  = c * _ChromaticAberration * ins * 2.0;
                float2 ghost  = float2(sin(t * 0.9), cos(t * 0.7)) * _DoubleVision * ins;
                float  ghostW = 0.35 * saturate(ins * 1.5);
 
                // desfoque em disco + aberracao cromatica + visao dupla
                float3 acc = 0;
                const int TAPS = 10;
                [unroll]
                for (int k = 0; k < TAPS; k++)
                {
                    float  a = k * 2.39996;
                    float  r = sqrt((k + 0.5) / TAPS) * radius;
                    float2 u = uv + float2(cos(a), sin(a)) * r * px;
                    float3 s;
                    s.r = SampleScene(u + caDir).r;
                    s.g = SampleScene(u).g;
                    s.b = SampleScene(u - caDir).b;
                    acc += lerp(s, SampleScene(u + ghost), ghostW);
                }
                float3 col = acc / TAPS;
 
                // perda de cor
                float lum = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(col, lum.xxx, _Desaturate * ins);
 
                // borda escura "respirando"
                float2 vc = c * 2.0;
                float vig = smoothstep(0.35, 1.35, length(vc));
                float breathe = 0.8 + 0.2 * sin(t * 1.6);
                col = lerp(col, _SanityTint.rgb, saturate(vig * ins * 0.95 * breathe));
 
                // veias/rachaduras escuras vindo das bordas (so com sanidade bem baixa)
                float2 p = c * float2(aspect, 1.0);
                float ang = atan2(p.y, p.x);
                float rad = length(vc);
                float n = fbm(float2(ang * 3.0, rad * 3.0 - t * 0.08));
                float veins = (1.0 - smoothstep(0.02, 0.06, abs(n - 0.5))) * smoothstep(0.55, 1.3, rad);
                col = lerp(col, _VeinColor.rgb, veins * saturate(ins * 2.0 - 0.9) * 0.85);
 
                // piscadas de escuridao ocasionais
                float flick = step(0.96, hash11(floor(t * 10.0))) * saturate(ins * 3.0 - 2.0);
                col *= 1.0 - flick * 0.55;
 
                return col;
            }
 
            // ---------- sangue (mancha 2D chapada) ----------
            float3 BloodPass(float3 col, float2 uv, float aspect)
            {
                int count = (int)_PFX_SplatCount;
                float density = saturate(_Droplets / 16.0);
 
                [loop]
                for (int i = 0; i < MAX_SPLATS; i++)
                {
                    if (i >= count) break;
                    float4 A = _PFX_SplatA[i];
                    float4 B = _PFX_SplatB[i];
                    float strength = B.z;
                    if (strength <= 0.001) continue;
 
                    float size = max(A.z, 0.01);
                    float seed = B.x;
                    float age  = B.y;
                    float2 so  = float2(seed * 1.37, seed * 2.11);
 
                    float2 d = (uv - A.xy) * float2(aspect, 1.0);
                    float cs = cos(A.w), sn = sin(A.w);
                    float2 q = float2(d.x * cs - d.y * sn, d.x * sn + d.y * cs) / size;
 
                    // forma principal: mancha torta, deformada por ruido (sem simetria, sem "petalas")
                    float2 warp = float2(fbm(q * 1.8 + so), fbm(q * 1.8 + so + 7.3)) - 0.5;
                    float2 qw = q + warp * 0.55;
                    float r = length(qw * float2(1.0, 0.8 + hash11(seed) * 0.4));
                    float field = 0.5 - r + (fbm(qw * 3.5 + so * 1.7) - 0.5) * 0.25;
 
                    // manchas menores grudadas na principal
                    [loop]
                    for (int k = 0; k < 4; k++)
                    {
                        float h1 = hash11(seed * 13.0 + k * 3.1);
                        float h2 = hash11(seed * 7.0 + k * 5.3);
                        float h3 = hash11(seed * 3.0 + k * 8.9);
                        float2 c2 = (float2(h1, h2) - 0.5) * 0.95;
                        float rad = 0.07 + h3 * 0.13;
                        field = max(field, rad - length(qw - c2) + (vnoise(q * 7.0 + k + seed) - 0.5) * 0.05);
                    }
 
                    // respingo: gotinhas espalhadas, mais densas perto da mancha, alongadas pra fora
                    float2 g = q * 9.0;
                    float2 cell = floor(g);
                    [unroll]
                    for (int y = -1; y <= 1; y++)
                    {
                        [unroll]
                        for (int x = -1; x <= 1; x++)
                        {
                            float2 cid = cell + float2(x, y);
                            float2 pq  = (cid + float2(hash21(cid + seed * 3.7), hash21(cid + seed * 5.9))) / 9.0;
                            float dc   = length(pq);
                            float keep = step(hash21(cid + seed * 13.1), density * 0.55 * saturate(1.6 - dc * 1.15)) * step(dc, 1.35);
                            float rad  = (0.008 + hash21(cid + seed * 9.3) * 0.028) * saturate(1.5 - dc * 0.8);
                            float2 dir = pq / max(dc, 1e-3);
                            float2 dp  = q - pq;
                            float ell  = length(float2(dot(dp, dir) * 0.55, dot(dp, float2(-dir.y, dir.x))));
                            field = max(field, (rad - ell) - (1.0 - keep) * 10.0);
                        }
                    }
 
                    // escorridos: sempre pra baixo da tela (sem rotacao)
                    float2 qd = d / size;
                    [loop]
                    for (int j = 0; j < 5; j++)
                    {
                        if (j >= (int)_DripCount) break;
                        float h1 = hash11(seed * 5.0 + j * 7.7);
                        float h2 = hash11(seed * 9.0 + j * 3.3);
                        float h3 = hash11(seed * 2.0 + j * 9.1);
 
                        float x0 = (h1 - 0.5) * 0.6;
                        float y0 = -0.15 - h2 * 0.15;
                        float grow = 1.0 - exp(-age * _DripSpeed * (0.4 + h3 * 0.8));
                        float len = (0.3 + h2 * 1.2) * grow;
                        float w = 0.022 + h3 * 0.025;
 
                        float2 pq = qd - float2(sin(qd.y * 7.0 + seed) * 0.015, 0.0);
                        float2 a0 = float2(x0, y0);
                        float2 a1 = float2(x0, y0 - len);
                        float tt = saturate((a0.y - pq.y) / max(len, 1e-3));
                        float dist = length(pq - lerp(a0, a1, tt));
                        field = max(field, lerp(w, w * 0.7, tt) - dist);
                        field = max(field, w * 1.3 - length(pq - a1)); // gotinha na ponta
                    }
 
                    // ---- cor chapada (2D) ----
                    float aa = max(fwidth(field), 1e-4);
                    float a = smoothstep(-aa, aa, field);
 
                    float3 bc = lerp(_BloodColor.rgb, _BloodDarkColor.rgb, saturate(age / 8.0));
                    bc *= lerp(0.88, 1.08, fbm(q * 5.0 + so * 2.3));          // variacao leve de tom
                    float rim = 1.0 - smoothstep(0.0, 0.04, field);
                    bc = lerp(bc, bc * 0.6, rim * 0.6);                        // borda um pouco mais escura
 
                    a *= strength * _BloodOpacity * lerp(0.85, 1.0, rim);
                    col = lerp(col, bc, a);
                }
                return col;
            }
 
            // ---------- inimigo te vendo ----------
            float3 WatchPass(float3 col, float2 uv, float aspect, float t)
            {
                int count = (int)_PFX_WatcherCount;
                float2 c = uv - 0.5;
                float edge = max(abs(c.x), abs(c.y)) * 2.0;           // 0 no centro, 1 na borda
                float edgeMask = smoothstep(1.0 - _WatchEdge, 1.0, edge);
                float pa = atan2(c.y, c.x * aspect);
 
                [loop]
                for (int i = 0; i < MAX_WATCHERS; i++)
                {
                    if (i >= count) break;
                    float4 w = _PFX_Watchers[i];
                    float amount = saturate(w.y);
                    if (amount <= 0.001) continue;
 
                    float da = abs(pa - w.x);
                    da = min(da, 6.2832 - da);
                    float arc = smoothstep(_WatchArcWidth, 0.0, da) * edgeMask;
 
                    float alert = w.z;
                    float pulse = lerp(0.85 + 0.15 * sin(t * 4.0), 0.7 + 0.3 * sin(t * 12.0), alert);
                    float3 wc = lerp(_WatchSuspicious.rgb, _WatchAlert.rgb, max(alert, amount * 0.5));
                    col = lerp(col, wc, saturate(arc * amount * pulse * 0.8));
                }
                return col;
            }
 
            half4 Frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float t = _Time.y;
                float aspect = _ScreenParams.x / _ScreenParams.y;
 
                float death = saturate(_PFX_Death);
                float ins = saturate(max(_PFX_Insanity, death * 0.6)); // morrendo: a visao embaca
                float3 col = ins > 0.001 ? SanityPass(uv, ins, t, aspect) : SampleScene(uv);
 
                if (_PFX_SplatCount > 0.5) col = BloodPass(col, uv, aspect);
 
                // flash do golpe + vida baixa (batimento)
                float hit = saturate(_PFX_HitFlash);
                float low = saturate(_PFX_LowHealth);
                if (hit + low > 0.001)
                {
                    float vig = smoothstep(0.55, 1.35, length((uv - 0.5) * 2.0));
                    float beat = pow(abs(sin(t * 3.2)), 8.0);
                    float red = vig * (hit * 0.9 + low * (0.45 + 0.35 * beat));
                    col = lerp(col, _HitFlashColor.rgb, saturate(red));
                }
 
                if (_PFX_WatcherCount > 0.5 && death < 0.3) col = WatchPass(col, uv, aspect, t);
 
                // ---------- morte ----------
                if (death > 0.001)
                {
                    // a cor vai sumindo e fica cinza-avermelhada
                    float lum = dot(col, float3(0.299, 0.587, 0.114));
                    col = lerp(col, lum * _DeathTint.rgb * 1.2, smoothstep(0.0, 0.5, death));
 
                    // visao em tunel fechando, pulsando com um batimento cada vez mais fraco
                    float r = length((uv - 0.5) * float2(aspect, 1.0)) * 2.0 / max(aspect, 1.0);
                    float beat = pow(abs(sin(t * 1.7)), 12.0) * (1.0 - death);
                    float radius = lerp(1.6, -0.2, smoothstep(0.05, 0.9, death)) + beat * 0.12;
                    float tunnel = smoothstep(radius, radius - _DeathTunnel, r);
                    col = lerp(_DeathColor.rgb, col, tunnel);
 
                    // no fim apaga tudo
                    col *= 1.0 - smoothstep(0.8, 1.0, death);
                }
 
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
 