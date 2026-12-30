Shader "Mother House/Coffee Steam"
{
    Properties
    {
        _Tint ("Steam tint", Color) = (0.75, 0.71, 0.63, 0.24)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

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
            fixed4 _Tint;

            Varyings Vert(appdata_base v)
            {
                Varyings o;
                float3 center = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float3 toCamera = _WorldSpaceCameraPos.xyz - center;
                float3 right = normalize(float3(toCamera.z, 0, -toCamera.x));
                float3 world = center + right * v.vertex.x + float3(0, v.vertex.y, 0);
                o.position = UnityWorldToClipPos(world);
                o.uv = v.texcoord.xy;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            fixed4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                float height = uv.y;
                float rise = height * 3.8 - t * 0.66;
                float drift = sin(height * 7.3 - t * 0.88) * height * 0.13;
                float eddy = (Noise(float2(height * 4 - t * 0.32, 6.5)) - 0.5) * height * 0.22;
                float width = lerp(0.047, 0.145, height);
                float x = (uv.x - 0.5 - drift - eddy) / width;
                float mainPlume = exp(-2.1 * x * x);
                float curl = exp(-4.2 * (x - 0.76) * (x - 0.76)) * smoothstep(0.22, 0.62, height);
                float detail = Noise(float2(uv.x * 8, rise)) * 0.74 + Noise(float2(uv.x * 17, rise * 2)) * 0.26;
                float fade = smoothstep(0.035, 0.18, height) * (1 - smoothstep(0.54, 0.98, height));
                float alpha = (mainPlume * 0.83 + curl * 0.22) * smoothstep(0.10, 0.82, detail) * fade;
                return fixed4(_Tint.rgb, _Tint.a * alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
