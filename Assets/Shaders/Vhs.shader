// An old video tape: thin lines, noise, a bent band that moves over the picture, dark corners.
// It lies on top of everything as a transparent picture that covers the screen.
Shader "Overclock Mall/Vhs"
{
    Properties
    {
        [PerRendererData] _MainTex ("Not used", 2D) = "white" {}
        _Strength ("Strength", Range(0, 1)) = 0.5
        _Static ("Static, 1 = no picture at all", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float _Strength, _Static, _TapeTime;

            struct Corner { float4 place : POSITION; float2 uv : TEXCOORD0; };
            struct Pixel { float4 place : SV_POSITION; float2 uv : TEXCOORD0; };

            Pixel Vert(Corner v)
            {
                Pixel o;
                o.place = UnityObjectToClipPos(v.place);
                o.uv = v.uv;
                return o;
            }

            float Random(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float4 Frag(Pixel i) : SV_Target
            {
                float time = _TapeTime, frame = floor(time * 24);
                float2 uv = i.uv;
                // Long, flat grains, as on a tape.
                float grain = Random(floor(uv * float2(320, 270)) + frame * 0.37);
                float streak = Random(float2(floor(uv.y * 270), frame)) * Random(float2(floor(uv.x * 24), floor(uv.y * 270) + frame));

                // The band wanders down, with bright scratches in it.
                float band = frac(uv.y + time * 0.075);
                float inBand = smoothstep(0.06, 0, abs(band - 0.5));
                float bottom = smoothstep(0.035, 0, uv.y + 0.01 * sin(uv.x * 40 + time * 9)); // the lower edge is always torn
                float scratch = step(0.8, streak + 0.25 * grain) * (inBand * 0.22 + bottom * 0.6);

                float lines = 0.5 + 0.5 * sin(uv.y * 270 * 6.2832);
                float2 middle = uv - 0.5;
                float corners = smoothstep(0.35, 0.85, length(middle * float2(1.1, 1)));

                float darkness = (lines * 0.13 + corners * 0.55 + grain * 0.10 + inBand * 0.07) * _Strength;
                float light = scratch * _Strength;
                float alpha = saturate(darkness + light);
                float3 color = light / max(alpha, 0.001) * float3(0.85, 0.92, 1);

                // No signal.
                float snow = Random(floor(uv * float2(480, 270)) + frame * 1.7);
                float bars = 0.75 + 0.25 * sin(uv.y * 9 - time * 13);
                float amount = saturate(_Static * 1.3 - Random(float2(floor(uv.y * 34), frame)) * 0.3 * (1 - _Static));
                color = lerp(color, snow * bars * 0.8, amount);
                alpha = lerp(alpha, 1, amount);
                return float4(color, alpha);
            }
            ENDHLSL
        }
    }
}
