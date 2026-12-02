Shader "MedievalVR/Bordes de daño"
{
    Properties
    {
        [MainTexture] _BloodTex("Bordes", 2D) = "white" {}
        _Opacity("Opacidad", Range(0, 1)) = 0
        _Blackout("Fundido", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Bordes de daño"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragBlood
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_BloodTex);
            SAMPLER(sampler_BloodTex);

            CBUFFER_START(UnityPerMaterial)
                half _Opacity;
                half _Blackout;
            CBUFFER_END

            half4 FragBlood(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 blood = SAMPLE_TEXTURE2D(_BloodTex, sampler_BloodTex, input.texcoord);
                half bloodAlpha = blood.a * _Opacity * (1 - _Blackout);
                half alpha = _Blackout + bloodAlpha;
                return half4(blood.rgb * bloodAlpha / max(alpha, .001h), alpha);
            }
            ENDHLSL
        }
    }
}
