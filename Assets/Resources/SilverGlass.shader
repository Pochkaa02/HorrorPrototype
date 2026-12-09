Shader "Mother House/Silver Glass"
{
    Properties
    {
        _MainTex ("Reflection", 2D) = "black" {}
        _Patina ("Streaks", 2D) = "gray" {}
        _Tension ("Tension", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Patina;
            half _Tension;
            struct Output { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(appdata_base input)
            {
                Output o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                float2 uv = i.uv;
                half3 dust = tex2D(_Patina, uv * float2(.81, 1.3)).rgb;
                half2 rim = min(uv, 1 - uv) * half2(.62, 1);
                half silver = smoothstep(.001, .013, min(rim.x, rim.y) + (dust.r - .58)*.07);
                half drops = smoothstep(.55, .91, dust.g * .75 + dust.b * .25);
                float2 mirrored = float2(1 - uv.x, uv.y) + .002 * (dust.gb - .5);
                half3 color = tex2D(_MainTex, mirrored).rgb;
                color *= lerp(half3(.93,.99,.96), half3(.7,.82,.86), _Tension);
                color += half3(.075,.085,.077) * (drops + .38 * dust.r);
                color *= 1 - dot(uv - .5, uv - .5) * (1 + _Tension * .7);
                return fixed4(lerp(half3(.075,.06,.053), color, silver), 1);
            }
            ENDCG
        }
    }
}
