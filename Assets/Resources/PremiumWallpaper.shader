Shader "Mother House/Premium Wallpaper"
{
    Properties
    {
        _MainTex ("Bee wallpaper", 2D) = "white" {}
        _TileMeters ("Pattern repeat in metres", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        sampler2D _MainTex;
        float _TileMeters;
        struct Input { float3 worldPos; float3 worldNormal; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float horizontal = abs(i.worldNormal.x) > abs(i.worldNormal.z) ? i.worldPos.z : i.worldPos.x;
            float2 uv = float2(horizontal, i.worldPos.y) / _TileMeters;
            fixed4 paper=tex2D(_MainTex,uv);
            o.Albedo=paper.rgb;
            o.Metallic=0;
            o.Smoothness=0.08;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
