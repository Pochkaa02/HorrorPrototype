Shader "Mother House/Interaction Outline"
{
    SubShader
    {
        Tags { "Queue"="Geometry+1" }
        Pass
        {
            Cull Front
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(appdata_base v) : SV_POSITION
            {
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                p += UnityObjectToWorldNormal(v.normal) * 0.002;
                return mul(UNITY_MATRIX_VP, float4(p, 1));
            }
            fixed4 frag() : SV_Target { return fixed4(1, 0.80, 0.35, 1); }
            ENDCG
        }
    }
}
