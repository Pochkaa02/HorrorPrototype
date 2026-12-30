Shader "Mother House/Occluded World Label"
{
    Properties { _MainTex("Font atlas",2D)="white"{} _Color("Ink",Color)=(.82,.79,.69,1) }
    SubShader
    {
        Tags { "Queue"="AlphaTest+10" "RenderType"="TransparentCutout" }
        Cull Back ZTest LEqual ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;fixed4 _Color;
            struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
            struct Output {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
            Output vert(Input i){Output o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
            fixed4 frag(Output i):SV_Target{fixed a=tex2D(_MainTex,i.uv).a*i.color.a;clip(a-.35);return fixed4(i.color.rgb*_Color.rgb,1);}
            ENDCG
        }
    }
}
