// Tinta que brilha no escuro. Soma luz ao que está atrás. O script MarcaNoEscuro controla o número e o brilho.
// A textura é uma grade de 5 x 3: números de 0 a 9 e, na última linha, de 1 a 4 risquinhos.
Shader "A Ultima Luz/Tinta no escuro"
{
    Properties
    {
        _Marcas ("Números e risquinhos", 2D) = "black" {}
        _Cor ("Cor", Color) = (0.20, 1, 0.50, 1)
        _Forca ("Força", Range(0, 2)) = 0.34
        _Digito ("Número", Float) = 8
        _Riscos ("Risquinhos", Float) = 1
        _Brilho ("Brilho", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Tinta"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Marcas);
            SAMPLER(sampler_Marcas);

            CBUFFER_START(UnityPerMaterial)
                float4 _Marcas_ST;
                half4 _Cor;
                half _Forca;
                float _Digito;
                float _Riscos;
                half _Brilho;
            CBUFFER_END

            struct Entrada
            {
                float4 posicao : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Saida
            {
                float4 posicao : SV_POSITION;
                float2 uv : TEXCOORD0;
                float distancia : TEXCOORD1;
            };

            Saida Vert(Entrada e)
            {
                Saida s;
                float3 mundo = TransformObjectToWorld(e.posicao.xyz);
                s.posicao = TransformWorldToHClip(mundo);
                s.uv = e.uv;
                s.distancia = distance(mundo, GetCameraPositionWS());
                return s;
            }

            half Casa(float2 uv, float coluna, float linha)
            {
                float2 lugar = (float2(coluna, 2.0 - linha) + saturate(uv)) / float2(5.0, 3.0);
                return SAMPLE_TEXTURE2D(_Marcas, sampler_Marcas, lugar).r;
            }

            half4 Frag(Saida s) : SV_Target
            {
                float digito = clamp(round(_Digito), 0.0, 9.0);
                float linha = floor(digito / 5.0 + 0.01);
                half tinta = Casa(s.uv, digito - linha * 5.0, linha) + Casa(s.uv, clamp(round(_Riscos), 1.0, 4.0) - 1.0, 2.0);
                // A mesma neblina da casa, sem depender de como o projeto a configura.
                float neblina = s.distancia * 0.07;
                return half4(_Cor.rgb * (saturate(tinta) * _Forca * _Brilho * exp(-neblina * neblina)), 0);
            }
            ENDHLSL
        }
    }
}
