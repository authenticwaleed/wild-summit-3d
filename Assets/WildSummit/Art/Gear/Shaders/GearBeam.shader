// D-83: the red light beam that rises from a piece of climbing gear the player forgot (shown once the locked exit refuses).
// A soft vertical band of light on a camera-facing quad (x = across, y = up). Unlit, no fog, so it reads from anywhere in the
// level, even far away in the haze. Alpha-blended (not additive) so it stays clearly red against the bright sky and sand.
Shader "WildSummit/GearBeam"
{
    Properties
    {
        _BaseColor ("Glow colour", Color) = (1, 0.08, 0.05, 1)
        _CoreColor ("Core colour", Color) = (1, 0.42, 0.32, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.95
        _PulseSpeed ("Pulse speed", Float) = 3.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "GearBeam"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half _Opacity;
                half _PulseSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half across = 1.0h - abs(i.uv.x * 2.0h - 1.0h);          // 0 at the edges, 1 in the middle
                half glow = sqrt(across);                                  // broad, solid red body with soft edges
                half core = pow(across, 4.0h);                             // brighter centre line
                half up = saturate(1.0h - i.uv.y);
                half fade = sqrt(up) * saturate(i.uv.y * 60.0h);          // strong most of the way up, soft start at the badge
                half pulse = 0.82h + 0.18h * sin(_Time.y * _PulseSpeed);
                half3 rgb = lerp(_BaseColor.rgb, _CoreColor.rgb, core);
                half a = saturate((glow * 0.8h + core * 0.4h) * fade * pulse * _Opacity);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
