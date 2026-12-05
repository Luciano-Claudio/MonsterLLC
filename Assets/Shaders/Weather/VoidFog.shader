// 2026-12-05 — Weather_Effects do The Void: névoa/sombras procedurais (sem sprite). Calculada por pixel na GPU:
// ruído fractal com distorção de domínio (formas de fumaça que vão se abrindo e fechando), presa ao MUNDO (o herói
// atravessa a névoa), arredondada pra grade de pixels do jogo (PPU 8) e com poucos níveis de opacidade + pontilhado
// Bayer — fica pixel art, sem borrão. Só aparece onde o ruído passa do limite (_Coverage): manchas soltas com
// buracos, nunca um véu uniforme. Aplicado num retângulo que cobre a câmera (VoidFog.cs).
Shader "MonsterLLC/Weather/VoidFog"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FogColor ("Cor da névoa densa", Color) = (0.05, 0.02, 0.09, 1)
        _EdgeColor ("Cor da borda da névoa", Color) = (0.22, 0.10, 0.34, 1)
        _Opacity ("Opacidade máxima", Range(0, 1)) = 0.72
        _Coverage ("Limite (maior = menos névoa, mais buracos)", Range(0, 1)) = 0.56
        _Softness ("Largura da borda (menor = núcleo escuro maior)", Range(0.02, 1)) = 0.22
        _Scale ("Tamanho das manchas (menor = maiores)", Float) = 0.07
        _Drift ("Vento (unidades/s)", Vector) = (0.35, 0.12, 0, 0)
        _Evolve ("Velocidade com que a forma muda", Float) = 0.06
        _Warp ("Distorção (mais = mais fiapos)", Float) = 1.1
        _Levels ("Níveis de opacidade", Float) = 3
        _PixelsPerUnit ("Pixels por unidade", Float) = 8
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _FogColor;
                half4 _EdgeColor;
                half _Opacity;
                half _Coverage;
                half _Softness;
                float _Scale;
                float4 _Drift;
                float _Evolve;
                float _Warp;
                float _Levels;
                float _PixelsPerUnit;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = input.color; // cor do SpriteRenderer multiplica no fim (dá pra fazer fade pelo componente)
                return o;
            }

            // Hash sem seno (Dave Hoskins) — estável na GPU.
            float Hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0, amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    sum += amp * ValueNoise(p);
                    p = p * 2.03 + float2(17.1, 9.7);
                    amp *= 0.5;
                }
                return sum / 0.9375; // normaliza pra ~0..1
            }

            // Bayer 4x4 (0..1) — pontilhado clássico de pixel art.
            float Bayer4(float2 pixel)
            {
                int x = (int)fmod(fmod(pixel.x, 4.0) + 4.0, 4.0);
                int y = (int)fmod(fmod(pixel.y, 4.0) + 4.0, 4.0);
                const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                return (m[y * 4 + x] + 0.5) / 16.0;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Grade de pixels do jogo: cada "pixel" da névoa tem o tamanho de 1 pixel de sprite.
                float2 pixel = floor(input.positionWS.xy * _PixelsPerUnit);
                float2 world = (pixel + 0.5) / _PixelsPerUnit;

                float t = _Time.y;
                float2 p = (world - _Drift.xy * t) * _Scale;

                // Distorção de domínio: o ruído desloca o próprio ruído — vira fumaça com fiapos, não bolhas redondas.
                float2 q = float2(Fbm(p + float2(0.0, t * _Evolve)), Fbm(p + float2(5.2, 1.3) - t * _Evolve));
                float n = Fbm(p + _Warp * q);

                // Só a parte acima do limite vira névoa (buracos onde o ruído é baixo).
                // _Softness = quanto de ruído vai da borda (fraca) ao núcleo (denso).
                float density = saturate((n - _Coverage) / max(1e-3, _Softness));

                // Poucos níveis + pontilhado nas transições.
                float levels = max(1.0, _Levels);
                float level = floor(density * levels + Bayer4(pixel)) / levels;
                level = saturate(level);
                if (level <= 0.0) return half4(0, 0, 0, 0);

                half3 col = lerp(_EdgeColor.rgb, _FogColor.rgb, level);
                half alpha = level * _Opacity;
                return half4(col, alpha) * input.color;
            }
            ENDHLSL
        }
    }
}
