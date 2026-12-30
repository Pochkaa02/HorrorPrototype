Shader "Mother House/Phone Feed"
{
    Properties
    {
        _MainTex ("Current feed", 2D) = "white" {}
        _IncomingTex ("Incoming feed", 2D) = "white" {}
        _Slide ("Slide", Range(0, 1)) = 0
        _AlertTex ("Alert banner", 2D) = "black" {}
        _Alert ("Alert", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _IncomingTex;
            sampler2D _AlertTex;
            float _Slide;
            float _Alert;

            Varyings Vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            fixed4 Feed(float2 uv)
            {
                const float feedTop = 1.0 - 205.0 / 920.0;
                const float feedBottom = 1.0 - 739.0 / 920.0;
                const float rowHeight = 178.0 / 920.0;
                if (_Slide <= 0 || uv.y > feedTop || uv.y < feedBottom)
                    return tex2D(_MainTex, uv);

                float slide = rowHeight * _Slide;
                if (uv.y > feedTop - slide)
                    return tex2D(_IncomingTex, uv - float2(0, rowHeight - slide));
                return tex2D(_MainTex, uv + float2(0, slide));
            }

            fixed4 Frag(Varyings i) : SV_Target
            {
                fixed4 color = Feed(i.uv);
                const float headerTop = 1.0 - 82.0 / 920.0;
                const float headerBottom = 1.0 - 179.0 / 920.0;
                if (_Alert > 0 && i.uv.y > headerBottom && i.uv.y < headerTop)
                    color = lerp(color, tex2D(_AlertTex, i.uv), _Alert);
                color.rgb *= 1.0 + 0.20 * _Alert;
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
