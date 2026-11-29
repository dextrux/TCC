// =====================================================================
// VFX 03 - BANDEIRA AO VENTO  (Categoria: SHADER DE GEOMETRIA)
// Técnica: deslocamento de vértices no Vertex Shader com ondas seno.
// A normal é recalculada pela derivada analítica da onda, para a
// iluminação acompanhar as dobras. Uma máscara "prende" o lado do mastro.
// Use em uma malha subdividida (ex.: o Plane do Unity).
// =====================================================================
Shader "VFX Pack 1/03 Flag (Vertex Wave)"
{
    Properties
    {
        _MainTex ("Textura (opcional)", 2D) = "white" {}
        _ColorA ("Cor A", Color) = (0.05, 0.45, 0.25, 1)
        _ColorB ("Cor B", Color) = (0.95, 0.8, 0.1, 1)
        _Stripes ("Listras", Float) = 6
        _Amplitude ("Amplitude", Float) = 0.6
        _Frequency ("Frequencia", Float) = 1.1
        _Speed ("Velocidade", Float) = 3
        _SecondaryAmp ("Amplitude Secundaria", Float) = 0.2
        _PinX ("Posicao do Mastro (X objeto)", Float) = -5
        _FlagLength ("Comprimento da Bandeira", Float) = 10
        _MaskPower ("Curva da Mascara", Range(0.2, 4)) = 1.2
        _Ambient ("Luz Ambiente", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex; float4 _MainTex_ST;
            float4 _ColorA, _ColorB;
            float _Stripes, _Amplitude, _Frequency, _Speed, _SecondaryAmp, _PinX, _FlagLength, _MaskPower, _Ambient;
            float4 _VFXLightDir; // global, enviado pelo script VFXLightSync

            float3 GetLightDir()
            {
                float3 l = _VFXLightDir.xyz;
                return dot(l, l) > 1e-4 ? normalize(l) : normalize(float3(0.4, 0.8, -0.3));
            }

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; float wave : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float t = _Time.y * _Speed;

                // Máscara: 0 no mastro, 1 na ponta livre
                float mask = pow(saturate((p.x - _PinX) / _FlagLength), _MaskPower);

                // Duas ondas: principal (eixo X) e secundária (eixo Z)
                float ph1 = p.x * _Frequency - t;
                float ph2 = p.z * _Frequency * 1.7 - t * 1.3;
                float w = sin(ph1) * _Amplitude + sin(ph2) * _SecondaryAmp;

                p.y += w * mask; // DESLOCAMENTO DO VÉRTICE

                // Normal pela derivada da onda
                float dx = cos(ph1) * _Frequency * _Amplitude * mask;
                float dz = cos(ph2) * _Frequency * 1.7 * _SecondaryAmp * mask;
                float3 n = normalize(float3(-dx, 1, -dz));

                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.normal = UnityObjectToWorldNormal(n);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.wave = w * mask;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float stripe = step(0.5, frac(i.uv.y * _Stripes * 0.5));
                float3 baseCol = lerp(_ColorA.rgb, _ColorB.rgb, stripe) * tex2D(_MainTex, i.uv).rgb;

                float3 N = normalize(i.normal);
                float ndl = abs(dot(N, GetLightDir())); // iluminação dos dois lados
                float3 col = baseCol * (_Ambient + (1 - _Ambient) * ndl);

                // sombreado extra nas dobras
                col *= 0.85 + 0.15 * saturate(i.wave / max(_Amplitude, 1e-3) * 0.5 + 0.5);
                return float4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
