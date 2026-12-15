Shader "Veilward/ObservatoryRift"
{
    Properties
    {
        [PerRendererData] _MainTex("Veil", 2D) = "white" {}
        [PerRendererData] _RiftFlow("Rift flow", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-4" "RenderType"="Transparent" }
        Pass
        {
            ZTest LEqual ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            // Не подменять проём временным материалом при первом открытии карты в редакторе.
            #pragma editor_sync_compilation
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _RiftFlow;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                output.color = color * unity_SpriteColor;
                return output;
            }

            // Ломаная из трёх волн с несоизмеримыми шагами. Ветви начинаются точно на основном разряде.
            float Bolt(float y, float seed)
            {
                float3 teeth = abs(frac(y * float3(2.4, 5.7, 13.3) + seed * float3(.37, .82, 1.65)) - .5) - .25;
                return .5 + dot(teeth, float3(.52, .33, .13)) + (y - .42) * .28 * sin(seed * 4.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 veil = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                // Координаты внутри наклонной завесы, от нижней кромки до перекладины.
                float x = (uv.x - .12) / .71;
                float y = (uv.y + .235 * x - .27) / .72;
                // Время приходит только из SpawnPortalView. Пауза останавливает и дымку, и разряды.
                float phase = _RiftFlow.x * TWO_PI;
                half wisp = .5h + .5h * sin(uv.y * 30 - phase + 1.9 * sin(uv.x * 13 + uv.y * 9.6));
                veil.rgb += half3(.15h, .052h, .23h) * wisp * wisp * wisp * _RiftFlow.y;
                half mask = veil.a;
                veil *= input.color;

                float cycle = _RiftFlow.x * 3 + .095;
                float t = frac(cycle);
                float seed = floor(cycle) + .23 * t;
                float spine = Bolt(y, seed);
                float fork = lerp(Bolt(.56, seed), spine, .45) - (.56 - y) * 1.24;
                float tip = lerp(Bolt(.40, seed), spine, .36) + (.40 - y) * 1.63;
                float edge = max(fwidth(x), .009);
                float distanceToBolt = abs(x - spine);
                float branch = min(abs(x - fork) + max(y - .56, 0) * 5,
                                   abs(x - tip) + max(y - .40, 0) * 5);
                float d = min(distanceToBolt, branch * 1.75);
                half core = 1 - smoothstep(.002, .010 + edge, d);
                half glow = 1 - smoothstep(.0, .13, d);
                half pulse = smoothstep(.0, .07, t) * (1 - smoothstep(.13, .52, t));
                // После главного импульса коротко вспыхивают тонкие боковые ответвления.
                half echo = saturate(1 - abs(t - .34) * 11);
                pulse += .48h * echo * smoothstep(.0, .07, distanceToBolt);
                half surge = saturate((_RiftFlow.y - .38) * 3.6);
                half power = saturate(.10h + pulse * .85h + surge);
                power *= smoothstep(.0, .06, y) * (1 - smoothstep(.70, .91, y));
                veil.rgb += power * (glow * glow * half3(.56h, .12h, 1.h) + core * half3(1.h, .86h, 1.h));
                // У Стража ореол шире даже в момент максимума периодической молнии.
                veil.rgb += half3(.88h, .38h, .72h) * _RiftFlow.z * glow * power;
                veil.a = lerp(veil.a, mask, power * core);
                return veil;
            }
            ENDHLSL
        }
    }
}
