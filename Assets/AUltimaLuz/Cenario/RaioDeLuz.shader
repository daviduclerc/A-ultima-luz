// Luz da lua atravessando a poeira. Soma um pouco de cor ao que está atrás e some perto da câmera.
Shader "A Ultima Luz/Raio de luz"
{
    Properties
    {
        _Cor ("Cor", Color) = (0.62, 0.78, 1, 1)
        _Forca ("Força", Range(0, 0.2)) = 0.03
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Raio"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Forca;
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
                float2 uv : TEXCOORD0;
                float3 mundo : TEXCOORD1;
                float3 normal : TEXCOORD2;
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
                return s;
            }

            half4 Frag(Saida s) : SV_Target
            {
                float3 ate = GetCameraPositionWS() - s.mundo;
                float distancia = length(ate);
                float frente = abs(dot(normalize(s.normal), ate / max(distancia, 0.001)));
                float perto = saturate((distancia - 0.6) / 3.9);
                float longo = pow(saturate(1.0 - s.uv.x), 1.6);
                float borda = saturate(s.uv.y * (1.0 - s.uv.y));
                return half4(_Cor.rgb * (_Forca * frente * perto * longo * borda), 0);
            }
            ENDHLSL
        }
    }
}
