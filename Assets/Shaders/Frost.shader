// Givre (2026-12-31, Banshee de Vegeto) : l'image de l'ennemi gelé tire vers un dégradé de glace, au pixel (FrostSlow).
// Couleur : luminosité de l'image d'origine lue dans un dégradé de 6 bleus, mélangée à l'image (_Strength) pour que
// l'ennemi reste reconnaissable. Ombre noire et contours noirs gardés.
// Projet en espace linéaire : le calcul se fait en sRGB (comme l'essai validé), puis retour en linéaire.
Shader "DBZ/Frost"
{
    Properties
    {
        [HideInInspector] [NoScaleOffset] _MainTex("Image", 2D) = "white" {}
        _Color0("Glace 1 (sombre)", Color) = (0.031, 0.063, 0.157, 1)
        _Color1("Glace 2", Color) = (0.063, 0.22, 0.439, 1)
        _Color2("Glace 3", Color) = (0.125, 0.439, 0.69, 1)
        _Color3("Glace 4", Color) = (0.282, 0.69, 0.878, 1)
        _Color4("Glace 5", Color) = (0.565, 0.878, 0.973, 1)
        _Color5("Glace 6 (claire)", Color) = (0.878, 0.973, 1, 1)
        _Strength("Force de la teinte (0-1)", Range(0, 1)) = 0.55
        _ShadowThreshold("Pixels plus sombres que ça gardés tels quels", Range(0, 0.3)) = 0.08
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color0;
                half4 _Color1;
                half4 _Color2;
                half4 _Color3;
                half4 _Color4;
                half4 _Color5;
                float _Strength;
                float _ShadowThreshold;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float3 srgb = LinearToSRGB(color.rgb);
                if (color.a > 0.001 && dot(srgb, float3(1, 1, 1)) / 3.0 > _ShadowThreshold)
                {
                    // Un peu éclairci (1,15) : l'image tire vers le givre, pas vers la nuit
                    float l = saturate(dot(srgb, float3(0.35, 0.5, 0.15)) * 1.15) * 5.0;
                    float3 ice = LinearToSRGB(_Color0.rgb);
                    ice = lerp(ice, LinearToSRGB(_Color1.rgb), saturate(l));
                    ice = lerp(ice, LinearToSRGB(_Color2.rgb), saturate(l - 1.0));
                    ice = lerp(ice, LinearToSRGB(_Color3.rgb), saturate(l - 2.0));
                    ice = lerp(ice, LinearToSRGB(_Color4.rgb), saturate(l - 3.0));
                    ice = lerp(ice, LinearToSRGB(_Color5.rgb), saturate(l - 4.0));
                    color.rgb = SRGBToLinear(lerp(srgb, ice, _Strength));
                }
                // Teinte du SpriteRenderer appliquée après : le clignotement rouge des coups reste visible
                return color * input.color;
            }
            ENDHLSL
        }
    }
}
