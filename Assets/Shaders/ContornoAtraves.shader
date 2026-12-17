// Contorno de color que se ve tambien a traves de las paredes.
// Pase 1: marca la silueta de la tropa en el stencil (no pinta nada).
// Pase 2: dibuja la malla un poco inflada solo fuera de esa silueta = contorno.
Shader "ChessCoop/ContornoAtraves"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0, 0, 1)
        _Grosor ("Grosor", Float) = 0.06
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+50" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Grosor;
        CBUFFER_END

        struct Entrada { float4 posicion : POSITION; float3 normal : NORMAL; };
        struct Salida { float4 posicion : SV_POSITION; };
        ENDHLSL

        Pass
        {
            Name "Silueta"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest Always
            ZWrite Off
            ColorMask 0
            Stencil { Ref 37 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Salida vert(Entrada v) { Salida o; o.posicion = TransformObjectToHClip(v.posicion.xyz); return o; }
            half4 frag(Salida i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Contorno"
            Tags { "LightMode" = "UniversalForward" }
            ZTest Always
            ZWrite Off
            Cull Front
            Stencil { Ref 37 Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Salida vert(Entrada v)
            {
                Salida o;
                o.posicion = TransformObjectToHClip(v.posicion.xyz + normalize(v.normal) * _Grosor);
                return o;
            }
            half4 frag(Salida i) : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
