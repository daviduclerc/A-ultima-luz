// Vidro das janelas com uma paisagem noturna do lado de fora. A imagem é escolhida pelo lugar da
// janela na casa e muda com o ângulo de quem olha, como se a mata estivesse longe de verdade.
Shader "A Ultima Luz/Vista da janela"
{
    Properties
    {
        [NoScaleOffset] _Paisagens ("Paisagens (2 colunas x 5 linhas)", 2D) = "gray" {}
        [NoScaleOffset] _Galhos ("Galhos perto (R) e sujeira do vidro (G)", 2D) = "black" {}
        _Cor ("Luz da noite", Color) = (0.33, 0.33, 0.33, 1)
        _Abertura ("Quanto da paisagem cabe na janela", Range(1, 3)) = 1.9
        _Sujeira ("Sujeira do vidro", Range(0, 1)) = 0.33
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_Paisagens); SAMPLER(sampler_Paisagens);
        TEXTURE2D(_Galhos); SAMPLER(sampler_Galhos);

        CBUFFER_START(UnityPerMaterial)
            half4 _Cor;
            float _Abertura;
            half _Sujeira;
        CBUFFER_END

        struct Entrada
        {
            float4 posicao : POSITION;
            float3 normal : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Saida
        {
            float4 posicao : SV_POSITION;
            float3 mundo : TEXCOORD0;
            float3 normal : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float nevoa : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Saida Vert(Entrada e)
        {
            Saida s;
            UNITY_SETUP_INSTANCE_ID(e);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(s);
            s.mundo = TransformObjectToWorld(e.posicao.xyz);
            s.posicao = TransformWorldToHClip(s.mundo);
            s.normal = TransformObjectToWorldNormal(e.normal);
            s.uv = e.uv;
            s.nevoa = ComputeFogFactor(s.posicao.z);
            return s;
        }
        ENDHLSL

        Pass
        {
            Name "Vista"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            // Lugar (x, z) de cada janela. Vale a paisagem da janela mais próxima.
            static const float2 Lugares[10] =
            {
                float2(0.08, 3.6),    // quarto: árvores secas
                float2(10.2, 0.08),   // banheiro: troncos
                float2(16.0, 0.08),   // depósito: cerca e pinheiros
                float2(24.6, 0.08),   // hóspedes: estrada com postes
                float2(0.08, 10.0),   // corredor: caminho entre árvores
                float2(0.08, 18.8),   // cozinha: poço e galpão
                float2(16.6, 20.92),  // sala: balanço
                float2(10.2, 20.92),  // sala: lago
                float2(24.0, 20.92),  // escritório: cruzes
                float2(34.36, 10.0)   // saída: portão
            };
            // Quanto aparecem os galhos encostados no vidro em cada janela.
            static const float ForcaDosGalhos[10] = { 0.0, 0.0, 0.9, 0.9, 0.0, 0.8, 0.0, 0.9, 0.9, 0.0 };

            float2 Espelhar(float2 v) { return 1.0 - abs(frac(v * 0.5) * 2.0 - 1.0); }

            half4 Frag(Saida s) : SV_Target
            {
                int qual = 0;
                float menor = 1e9;
                for (int i = 0; i < 10; i++)
                {
                    float2 d = s.mundo.xz - Lugares[i];
                    float q = dot(d, d);
                    if (q < menor) { menor = q; qual = i; }
                }

                float3 fora = -normalize(s.normal);
                float3 direita = normalize(cross(float3(0, 1, 0), fora));
                float3 olhar = normalize(s.mundo - GetCameraPositionWS());
                float frente = max(dot(olhar, fora), 0.02);
                float lado = dot(olhar, direita);

                // cada paisagem cobre 120 graus de largura e vai de -20 a +30 graus de altura
                float2 graus = float2(atan2(lado, frente), asin(clamp(olhar.y, -1.0, 1.0))) * 57.29578 * _Abertura;
                graus.y = graus.y > 0 ? 30.0 * tanh(graus.y / 30.0) : 20.0 * tanh(graus.y / 20.0); // o céu e o chão nunca acabam
                float2 p = float2(Espelhar(graus.xx / 120.0 + 0.5).x, saturate((graus.y + 20.0) / 50.0));
                p = clamp(p, float2(0.004, 0.008), float2(0.996, 0.992));
                float2 altura = float2(2048.0, 816.0) / 4096.0;
                float2 canto = float2((qual % 2) * altura.x, 1.0 - (qual / 2 + 1) * altura.y);
                float2 passoX = ddx(graus) / float2(120.0, 50.0) * altura;
                float2 passoY = ddy(graus) / float2(120.0, 50.0) * altura;
                half3 cor = SAMPLE_TEXTURE2D_GRAD(_Paisagens, sampler_Paisagens, canto + p * altura, passoX, passoY).rgb;

                // galhos a 1,3 m do vidro: andam mais que a mata quando o jogador se mexe
                float2 aqui = float2(dot(s.mundo, direita), s.mundo.y);
                float2 galho = aqui + float2(lado, olhar.y) / frente * 1.3;
                float2 g = float2(galho.x / 5.0 + qual * 0.37, saturate((galho.y - 0.3) / 2.5));
                half ramo = SAMPLE_TEXTURE2D(_Galhos, sampler_Galhos, g).r * ForcaDosGalhos[qual];
                cor = lerp(cor, half3(0.012, 0.018, 0.034), ramo);

                half sujo = SAMPLE_TEXTURE2D(_Galhos, sampler_Galhos, s.uv * float2(0.45, 0.9) + qual * 0.21).g;
                float2 beira = min(s.uv, 1.0 - s.uv);
                sujo = saturate(sujo + 0.35 * (1.0 - smoothstep(0.0, 0.16, min(beira.x, beira.y))));
                cor = lerp(cor, half3(0.17, 0.21, 0.29), sujo * _Sujeira * 0.6);

                cor *= _Cor.rgb;
                return half4(MixFog(cor, s.nevoa), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Saida s) : SV_Target { return s.posicao.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Saida s) : SV_Target { return half4(normalize(s.normal), 0); }
            ENDHLSL
        }
    }
}
