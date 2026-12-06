Shader "Custom/SparkleParticle"
{
    Properties
    {
        [HDR] _TintColor ("Cor do Brilho (multiplica a cor da particula)", Color) = (1, 1, 1, 1)
        _Intensity       ("Intensidade", Range(0, 10)) = 3
 
        [Header(Formato)]
        _CoreSize       ("Tamanho do Centro (maior = menor)", Range(5, 120)) = 35
        _CoreGlow       ("Halo em Volta do Centro", Range(0, 1)) = 0.35
        _RayLength      ("Comprimento dos Raios (maior = mais curtos)", Range(1, 10)) = 3
        _RayThinness    ("Finura dos Raios", Range(4, 60)) = 20
        _DiagonalRays   ("Raios Diagonais (0 = so 4 raios, 1 = 8 raios)", Range(0, 1)) = 0.35
 
        [Header(Brilho Piscando)]
        _TwinkleSpeed  ("Velocidade do Piscar (0 = desliga)", Range(0, 20)) = 6
        _TwinkleAmount ("Forca do Piscar", Range(0, 1)) = 0.4
 
        [Header(Mistura)]
        [Enum(Aditivo (brilha),1, Transparente (sem somar luz),10)] _DstBlend ("Modo", Float) = 1
    }
 
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
 
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            Cull Off
 
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 
            float4 _TintColor;
            float  _Intensity, _CoreSize, _CoreGlow, _RayLength, _RayThinness, _DiagonalRays;
            float  _TwinkleSpeed, _TwinkleAmount;
 
            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };
 
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                float  twinkle    : TEXCOORD1;
            };
 
            float hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }
 
            Varyings vert(Attributes IN)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                o.color = IN.color;
                o.uv = IN.uv;
 
                // piscar: cada particula num ritmo diferente (posicao arredondada ~ igual pros 4 cantos da particula)
                float3 cell = floor(TransformObjectToWorld(IN.positionOS.xyz) * 2.0);
                float ph = hash13(cell) * 6.2832;
                float tw = 0.5 + 0.5 * sin(_Time.y * _TwinkleSpeed + ph);
                o.twinkle = lerp(1.0, tw * tw, _TwinkleAmount);
 
                return o;
            }
 
            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float r2 = dot(p, p);
 
                // centro + halo
                float core = exp(-r2 * _CoreSize) + exp(-r2 * _CoreSize * 0.15) * _CoreGlow;
 
                // 4 raios (cruz)
                float rays = exp(-abs(p.x) * _RayThinness) * exp(-abs(p.y) * _RayLength)
                           + exp(-abs(p.y) * _RayThinness) * exp(-abs(p.x) * _RayLength);
 
                // 4 raios diagonais, menores
                float2 d = float2(p.x + p.y, p.x - p.y) * 0.7071;
                float diag = exp(-abs(d.x) * _RayThinness * 1.3) * exp(-abs(d.y) * _RayLength * 1.6)
                           + exp(-abs(d.y) * _RayThinness * 1.3) * exp(-abs(d.x) * _RayLength * 1.6);
 
                float v = core + rays * 0.8 + diag * _DiagonalRays * 0.6;
                v *= saturate(1.0 - sqrt(r2));          // nunca corta na borda do quad
                v *= IN.twinkle;
 
                // a forma vai no alpha: no modo Aditivo soma cor * alpha, no Transparente mistura por alpha
                float3 rgb = IN.color.rgb * _TintColor.rgb * _Intensity;
                float  a   = saturate(v * IN.color.a * _TintColor.a);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
}
 