Shader "Mother House/Oak Floor"
{
    Properties
    {
        _MainTex ("Oak boards", 2D) = "white" {}
        _BumpMap ("Fine wood grain", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        sampler2D _MainTex;
        sampler2D _BumpMap;
        struct Input { float3 worldPos; };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float2 uv=i.worldPos.xz/2.4;
            o.Albedo=tex2D(_MainTex,uv).rgb*0.72;
            float3 normal=UnpackNormal(tex2D(_BumpMap,uv));
            o.Normal=normalize(float3(normal.xy*0.28,normal.z));
            o.Smoothness=0.25;
            o.Metallic=0;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
