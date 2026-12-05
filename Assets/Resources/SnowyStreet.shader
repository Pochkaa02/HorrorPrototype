Shader "Mother House/Snowy Street"
{
    Properties { _MainTex ("Winter street", 2D) = "black" {} }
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
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
            fixed4 frag(Varyings i) : SV_Target
            {
                float2 uv = 1.0 - i.uv;
                fixed4 image = tex2D(_MainTex,uv);
                float snow = 0;
                for (int layer=0;layer<3;layer++)
                {
                    float scale = 14.0 + layer*12.0;
                    float2 p = uv*scale;
                    p.y += _Time.y*(0.45+layer*0.22);
                    p.x += sin(_Time.y*0.3+layer)*0.3;
                    float2 cell = floor(p);
                    float2 jitter=float2(Hash(cell+layer*19),Hash(cell+5.7+layer));
                    float2 center=0.2+jitter*0.6;
                    float radius=lerp(0.014,0.045,Hash(cell+9.3));
                    float flake=1.0-smoothstep(radius,radius+0.018,length(frac(p)-center));
                    snow += flake*step(0.5,Hash(cell+24.5))*(0.55-layer*0.10);
                }
                image.rgb=lerp(image.rgb,float3(0.88,0.93,1),saturate(snow));
                return image;
            }
            ENDCG
        }
    }
}
