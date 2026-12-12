Shader "Veilward/InkFoundation"
{
    Properties { [MainTexture] _BaseMap("Stone", 2D) = "white" {} }
    SubShader
    {
        // После террасы (2960) и дороги (2970), до духов. Камень пишет глубину,
        // прозрачность нужна только для мягкого края тени у земли.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-25" "RenderType"="Transparent" }
        Pass
        {
            ZWrite On
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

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
                output.color = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 stone = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                return half4(stone * input.color.rgb, input.color.a);
            }
            ENDHLSL
        }
    }
}
