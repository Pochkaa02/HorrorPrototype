Shader "Mother House/Clear Window Glass"
{
    Properties
    {
        _Rain ("Raindrops", 2D) = "black" {}
        _Tint ("Glass tint", Color) = (0.60, 0.72, 0.72, 0.055)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            fixed4 _Tint;
            sampler2D _Rain;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            Varyings Vert(appdata_base vertex)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex.vertex);
                output.world = mul(unity_ObjectToWorld, vertex.vertex).xyz;
                output.normal = UnityObjectToWorldNormal(vertex.normal);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - input.world);
                float facing = saturate(abs(dot(view, normalize(input.normal))));
                float edge = pow(1.0 - facing, 4.0);
                float2 uv = float2(abs(input.normal.x)>.6 ? input.world.z : input.world.x, input.world.y)*.76;
                float droplets = tex2D(_Rain,uv).r;
                float trail = tex2D(_Rain,uv*float2(1.3,.34)+float2(.41,_Time.y*.13)).r;
                float water = saturate(droplets*.34+trail*.14);
                return fixed4(lerp(_Tint.rgb, float3(.8,.87,.94), water), _Tint.a + .20*edge + water*.53);
            }
            ENDCG
        }
    }
}
