// Model files keep "metal" in blue and "rough" in green. Unity wants "metal" in red and "smooth" in alpha.
Shader "Hidden/Overclock Mall/Shine"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Metal, _Rough;

            float4 Frag(v2f_img input) : SV_Target
            {
                float4 from = tex2D(_MainTex, input.uv);
                return float4(saturate(from.b * _Metal), 0, 0, 1 - saturate(from.g * _Rough));
            }
            ENDHLSL
        }
    }
}
