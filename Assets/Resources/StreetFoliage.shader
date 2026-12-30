Shader "Mother House/Street Foliage"
{
    Properties
    {
        _MainTex ("Needle branch", 2D) = "white" {}
        _Cutoff ("Cutoff", Range(0,1)) = 0.35
        _Color ("Tint", Color) = (0.58,0.68,0.57,1)
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff addshadow
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; };
        void surf(Input i, inout SurfaceOutput o)
        {
            fixed4 color=tex2D(_MainTex,i.uv_MainTex)*_Color;
            o.Albedo=color.rgb;
            o.Alpha=color.a;
        }
        ENDCG
    }
    Fallback "Transparent/Cutout/Diffuse"
}
