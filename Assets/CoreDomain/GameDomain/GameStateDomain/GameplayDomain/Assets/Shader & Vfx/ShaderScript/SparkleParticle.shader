Shader "Custom/SparkleParticle"
{
    // Brilhinho em forma de estrela pras particulas (usa a cor e o tamanho do Particle System).
    Properties
    {
        _Intensity  ("Intensidade (> 1 brilha com Bloom)", Range(0, 8)) = 2.5
        _RaySharp   ("Finura dos Raios", Range(4, 40)) = 18
        _CoreSize   ("Tamanho do Centro", Range(5, 80)) = 30
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Intensity, _RaySharp, _CoreSize;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                o.color = IN.color;
                o.uv = IN.uv;
                return o;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float core = exp(-dot(p, p) * _CoreSize);
                float rays = exp(-abs(p.x) * _RaySharp) * exp(-abs(p.y) * 3.0)
                           + exp(-abs(p.y) * _RaySharp) * exp(-abs(p.x) * 3.0);
                float v = (core + rays * 0.8) * saturate(1.0 - length(p));
                return half4(IN.color.rgb * IN.color.a * v * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
