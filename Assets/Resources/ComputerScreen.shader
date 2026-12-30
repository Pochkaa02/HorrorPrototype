Shader "Mother House/Computer Screen"
{
    Properties
    {
        _MainTex ("Desktop", 2D) = "black" {}
        _Booting ("Booting", Float) = 0
        _BootTime ("Boot time", Float) = 0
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
            sampler2D _MainTex;
            float _Booting;
            float _BootTime;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv);
                float2 p = (i.uv - float2(0.5, 1.0 - 433.0 / 720.0)) * float2(1280,720);
                if (_Booting > 0.5 && abs(p.x) < 27 && abs(p.y) < 27)
                {
                    float radius = length(p);
                    float angle = frac(atan2(p.y,p.x) / 6.2831853 + _BootTime * 0.75);
                    float arc = smoothstep(0.05,0.20,angle) * (1.0-smoothstep(0.80,0.95,angle));
                    float ring = smoothstep(14.5,16.0,radius) * (1.0-smoothstep(18.0,19.5,radius));
                    color = fixed4(lerp(float3(0.031,0.035,0.043),float3(0.92,0.95,1),ring*arc),1);
                }
                return color;
            }
            ENDCG
        }
    }
}
