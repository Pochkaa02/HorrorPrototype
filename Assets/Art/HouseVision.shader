Shader "Hidden/Mother House/House Vision"
{
    Properties
    {
        _MainTex ("Camera frame", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 1)) = 0.42
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Intensity;
            float4 _Vision;

            float Hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float Luma(float3 rgb)
            {
                return dot(rgb, float3(0.299, 0.587, 0.114));
            }

            float3 TapeSample(float2 uv)
            {
                float3 rgb = tex2D(_MainTex, saturate(uv)).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb = LinearToGammaSpace(rgb);
                #endif
                return rgb;
            }

            float4 Frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float tension = _Vision.x;
                float frame = floor(_Vision.y * 24.0);
                float2 radial = uv - 0.5;
                float edge = saturate(2.0 * dot(radial, radial));
                float strength = _Intensity / 0.42;

                // Only a story cue can disturb horizontal tracking.
                float row = floor(uv.y * 480.0);
                float bandY = frac(_Vision.y * 0.58);
                float band = 1.0 - smoothstep(0.002, 0.032, abs(uv.y - bandY));
                float tracking = tension * tension * strength;
                uv.x += tracking * (0.0011 * (Hash(float2(row, frame)) - 0.5)
                    + band * (0.003 + 0.002 * Hash(float2(row, frame))));

                // Keep the gaze centre sharp. Colour separation grows towards the lens rim.
                float2 offset = radial * edge * (0.00125 + 0.005 * tension) * strength;
                float3 color = TapeSample(uv);
                color.r = TapeSample(uv + offset).r;
                color.b = TapeSample(uv - offset).b;
                float luma = Luma(color);
                color = lerp(color, luma.xxx, saturate((0.035 + 0.155 * tension) * strength));
                color *= 1.0 - saturate(edge * (0.0675 + 0.14 * tension) * strength);

                float2 cell = floor(i.uv * _ScreenParams.xy);
                float grain = Hash(cell + frame * float2(7.31, 3.19)) - 0.5;
                float toe = smoothstep(0.0, 0.13, luma);
                color += grain * (0.027 + 0.066 * tension + band * tracking * 0.055)
                    * toe * strength;
                color = saturate(color);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color = GammaToLinearSpace(color);
                #endif
                return float4(color, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
