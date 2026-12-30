Shader "Mother House/Apartment Window"
{
    Properties { _Color ("Lamp tint", Color) = (0.49,0.30,0.15,1) }
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct Varyings {float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings vert(appdata_base v)
            {
                Varyings o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                float x=i.uv.x,y=i.uv.y;
                float curtain=(0.66+0.20*sin(x*90))*smoothstep(0.17,0.24,abs(x-0.5));
                float room=0.3+0.35*(1-y);
                float lamp=exp(-30*((x-0.66)*(x-0.66)+(y-0.38)*(y-0.38)));
                float shade=saturate(room+curtain*0.35+lamp*0.45);
                return fixed4(_Color.rgb*shade,1);
            }
            ENDCG
        }
    }
}
