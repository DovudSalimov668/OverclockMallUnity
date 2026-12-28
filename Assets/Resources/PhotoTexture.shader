// Shows a texture flat on the screen, for the photo mode. Surface maps are packed, so they are unpacked first.
Shader "Overclock Mall/Photo Texture"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Kind("0 color, 1 bumps, 2 metal, 3 smoothness, 4 gray", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Kind;

            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_img v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv);
                float3 color = t.rgb;
                if (_Kind > 0.5)
                {
                    if (_Kind < 1.5)
                    {
                        // x is in red or in alpha, and the other one is 1
                        float2 xy = float2(t.r * t.a, t.g) * 2 - 1;
                        color = float3(xy, sqrt(saturate(1 - dot(xy, xy)))) * 0.5 + 0.5;
                    }
                    else color = _Kind < 2.5 ? t.rrr : _Kind < 3.5 ? t.aaa : t.ggg;
                    color = GammaToLinearSpace(color); // these are numbers, not colors
                }
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
