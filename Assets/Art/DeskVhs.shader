Shader "Hidden/Mother House/VHS"
{
    Properties
    {
        _MainTex ("Camera frame", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 1)) = 0.75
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
                float frame = floor(_Time.y * 29.97);
                float row = floor(uv.y * 480.0);
                float jitter = (Hash(float2(row, frame)) - 0.5) * 0.0013;
                float sway = sin(uv.y * 11.0 + _Time.y * 1.15) * 0.00065;

                // A short tracking slip passes through a narrow band every few seconds.
                float cycle = floor((_Time.y + 1.7) / 8.0);
                float phase = frac((_Time.y + 1.7) / 8.0);
                float slip = smoothstep(0.02, 0.07, phase) * (1.0 - smoothstep(0.12, 0.22, phase));
                float bandY = lerp(0.08, 0.86, Hash(float2(cycle, 9.7))) - phase * 0.28;
                float band = 1.0 - smoothstep(0.003, 0.019, abs(uv.y - bandY));
                float tear = band * slip * (0.003 + 0.005 * Hash(float2(row, frame)));
                uv.x += (jitter + sway + tear) * _Intensity;

                float2 tap = float2(0.00185 * _Intensity, 0.0);
                float3 center = TapeSample(uv);
                float3 left = TapeSample(uv - tap);
                float3 right = TapeSample(uv + tap);
                float y = Luma(center) * 0.68 + (Luma(left) + Luma(right)) * 0.16;
                float3 chroma = float3(left.r - Luma(left),
                    (left.g + center.g + right.g - Luma(left) - Luma(center) - Luma(right)) / 3.0,
                    right.b - Luma(right));
                float3 tape = y + chroma * (1.0 - 0.13 * _Intensity);

                float aspect = _ScreenParams.x / max(1.0, _ScreenParams.y);
                float2 grainCell = floor(i.uv * float2(540.0 * aspect, 540.0));
                float grain = Hash(grainCell + float2(frame * 7.31, frame * 3.19)) - 0.5;
                float scanline = 0.5 + 0.5 * cos(i.uv.y * 6.2831853 * 240.0);
                float speckle = saturate((Hash(float2(floor(i.uv.x * 108.0), row + frame)) - 0.986) * 35.0);
                float noise = grain * 0.096 + speckle * 0.036 + band * slip * (grain * 0.10);
                float edge = dot(i.uv - 0.5, i.uv - 0.5);
                tape = tape * (1.0 - (scanline * 0.095 + edge * 0.18) * _Intensity)
                    + (noise + 0.012) * _Intensity;
                tape = saturate(tape);

                #if !defined(UNITY_COLORSPACE_GAMMA)
                    tape = GammaToLinearSpace(tape);
                #endif
                return float4(tape, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
