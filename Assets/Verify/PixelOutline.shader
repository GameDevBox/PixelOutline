Shader "GameDevBox/PixelOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HDR] _OutlineColor ("Outline Color", Color) = (1, 0.85, 0.2, 1)
        _Outline ("Outline", Range(0, 1)) = 1
        [HDR] _FlashColor ("Flash Color", Color) = (1, 1, 1, 1)
        _Flash ("Flash", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float4 _OutlineColor;
                float  _Outline;
                float4 _FlashColor;
                float  _Flash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                float2 texel = _MainTex_TexelSize.xy;
                half up    = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0,  texel.y)).a;
                half down  = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0, -texel.y)).a;
                half left  = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-texel.x, 0)).a;
                half right = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( texel.x, 0)).a;

                half neighborAlpha = max(max(up, down), max(left, right));

                // Empty pixel next to a solid pixel -> 1-pixel outer outline.
                half isOutline = step(0.01, neighborAlpha) * step(sprite.a, 0.01) * _Outline;

                // Hit flash tints only the solid sprite pixels, leaving the outline untouched.
                half3 bodyRgb = lerp(sprite.rgb * input.color.rgb, _FlashColor.rgb, _Flash);

                half4 result;
                result.rgb = lerp(bodyRgb, _OutlineColor.rgb, isOutline);
                result.a   = max(sprite.a, isOutline * _OutlineColor.a) * input.color.a;
                return result;
            }
            ENDHLSL
        }
    }
}
