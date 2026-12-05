Shader "Mother House/Cleanup Progress"
{
    Properties
    {
        _Progress ("Progress", Range(0,1)) = 0
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Overlay" }
        ZTest Always ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Progress;
            struct Varyings {float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings vert(appdata_base v)
            {
                Varyings o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                float2 p=i.uv-0.5;
                float radius=length(p);
                float ring=smoothstep(0.31,0.33,radius)*(1-smoothstep(0.37,0.39,radius));
                float angle=frac(atan2(p.x,p.y)/6.2831853);
                float completed=step(angle,_Progress)*step(0.001,_Progress);
                return fixed4(lerp(float3(0.24,0.27,0.28),float3(1,0.82,0.43),completed),ring*0.95);
            }
            ENDCG
        }
    }
}
