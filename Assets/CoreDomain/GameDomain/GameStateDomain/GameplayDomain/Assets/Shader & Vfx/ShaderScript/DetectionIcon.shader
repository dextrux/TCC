Shader "Custom/DetectionIcon"
{
    // Icone de olho em cima do inimigo, sempre virado pra camera.
    // _Awareness (0..1): o olho abre e o anel em volta enche. _Alert = 1: vermelho pulsando.
    // Os dois valores vem do script EnemyVision.
    Properties
    {
        _SuspiciousColor ("Cor Desconfiado", Color) = (1, 0.78, 0.15, 1)
        _AlertColor      ("Cor Alerta", Color) = (1, 0.1, 0.05, 1)
        _BackColor       ("Cor do Fundo do Anel", Color) = (0, 0, 0, 0.45)
        _Glow           ("Brilho (> 1 brilha com Bloom)", Range(0.5, 4)) = 1.5
        _MinScreenSize   ("Tamanho Minimo de Longe", Range(0, 0.1)) = 0.025

        [HideInInspector] _Awareness ("Awareness", Range(0, 1)) = 0
        [HideInInspector] _Alert ("Alert", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _SuspiciousColor, _AlertColor, _BackColor;
            float  _Glow, _MinScreenSize;
            float  _Awareness, _Alert;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings o;
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float scale = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));

                // de longe nao fica pequeno demais
                float dist = distance(_WorldSpaceCameraPos, center);
                scale = max(scale, dist * _MinScreenSize);

                // pulso quando em alerta
                scale *= 1.0 + _Alert * 0.12 * sin(_Time.y * 10.0);

                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up    = UNITY_MATRIX_V[1].xyz;
                float3 pos = center + (right * IN.positionOS.x + up * IN.positionOS.y) * scale;

                o.positionCS = TransformWorldToHClip(pos);
                o.uv = IN.uv;
                return o;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float r = length(p);
                float aw = saturate(_Awareness);
                float3 col = lerp(_SuspiciousColor.rgb, _AlertColor.rgb, max(_Alert, smoothstep(0.6, 1.0, aw) * 0.6));

                // ---- anel de progresso (enche no sentido horario a partir do topo) ----
                float ring = smoothstep(0.98, 0.93, r) * smoothstep(0.78, 0.83, r);
                float a01 = frac(atan2(p.x, p.y) / 6.2832 + 1.0);
                float filled = step(a01, aw);
                float4 outCol = float4(_BackColor.rgb, _BackColor.a * ring);
                outCol = lerp(outCol, float4(col * _Glow, 1.0), filled * ring);

                // ---- olho (amendoa) ----
                float2 e = p / 0.66;
                float lid = 0.48 * (1.0 - e.x * e.x);          // altura da borda do olho
                float inside = step(abs(e.x), 1.0);
                float outline = inside * (1.0 - smoothstep(0.06, 0.11, abs(abs(e.y) - lid)));
                float open = saturate(aw * 1.4);                // olho abrindo
                float eyeWhite = inside * step(abs(e.y), lid * open);

                float iris = 1.0 - smoothstep(0.30, 0.34, length(e));
                float pupil = 1.0 - smoothstep(0.12, 0.16, length(e));

                float3 eyeCol = lerp(float3(1, 1, 1), col, iris);
                eyeCol = lerp(eyeCol, float3(0.05, 0.02, 0.02), pupil);

                float eyeA = max(outline, eyeWhite);
                float3 eyeRgb = lerp(eyeCol, col * _Glow, outline * (1.0 - eyeWhite * 0.5));

                outCol.rgb = lerp(outCol.rgb, eyeRgb, eyeA);
                outCol.a = max(outCol.a, eyeA);

                // fundo escuro dentro do anel pra ler bem em qualquer cenario
                float disc = smoothstep(0.82, 0.78, r) * 0.35;
                outCol.a = max(outCol.a, disc);
                outCol.rgb = lerp(outCol.rgb, float3(0, 0, 0), disc * (1.0 - eyeA));

                return half4(outCol.rgb, outCol.a);
            }
            ENDHLSL
        }
    }
}
