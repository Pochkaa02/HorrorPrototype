Shader "Mother House/Aged Window PVC"
{
    Properties
    {
        _Color ("PVC base", Color) = (0.82,0.76,0.64,1)
        _Bottom ("Frame base height", Float) = 0.95
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color;
        float _Bottom;

        struct Input { float3 worldPos; };

        float Hash(float3 p)
        {
            return frac(sin(dot(p, float3(41.37, 137.13, 73.89))) * 43758.5453);
        }

        float Noise(float3 p)
        {
            float3 cell = floor(p);
            float3 t = frac(p);
            t = t * t * (3.0 - 2.0 * t);
            float a = lerp(Hash(cell), Hash(cell + float3(1,0,0)), t.x);
            float b = lerp(Hash(cell + float3(0,1,0)), Hash(cell + float3(1,1,0)), t.x);
            float c = lerp(Hash(cell + float3(0,0,1)), Hash(cell + float3(1,0,1)), t.x);
            float d = lerp(Hash(cell + float3(0,1,1)), Hash(cell + float3(1,1,1)), t.x);
            return lerp(lerp(a,b,t.y), lerp(c,d,t.y), t.z);
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float grain = Noise(input.worldPos * 74.0);
            float mottling = Noise(input.worldPos * 13.0);
            float age = saturate(1.0 - (input.worldPos.y - _Bottom) * 2.5) * (0.40 + 0.6 * mottling);
            fixed3 aged = _Color.rgb * fixed3(0.79, 0.69, 0.44);
            output.Albedo = lerp(_Color.rgb, aged, age) * (0.89 + grain * 0.13);
            output.Smoothness = 0.36 + grain * 0.17;
        }
        ENDCG
    }
    FallBack "Standard"
}
