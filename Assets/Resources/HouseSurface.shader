Shader "Mother House/House Surface"
{
    Properties {
        _Color("Color",Color)=(1,1,1,1)
        _MainTex("Texture",2D)="white"{}
        _Mode("Surface",Float)=0
        _Smoothness("Smoothness",Range(0,1))=0.15
    }
    SubShader {
        Tags {"RenderType"="Opaque"} LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        float _Mode,_Smoothness;
        struct Input {float3 worldPos;float3 worldNormal; INTERNAL_DATA };
        float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            float3 n=abs(WorldNormalVector(IN,float3(0,0,1)));
            float2 uv=n.y>.6?IN.worldPos.xz:(n.x>.6?IN.worldPos.zy:IN.worldPos.xy);
            float noise=hash(floor(uv*180));
            float3 c=_Color.rgb;
            if(_Mode<.5) {
                float row=frac(IN.worldPos.y/.17);
                float seam=smoothstep(.02,.07,row)*(1-smoothstep(.94,1,row));
                c*=lerp(.55,1,seam)*(.96+.04*noise);
                o.Normal=normalize(float3(0,(1-smoothstep(.04,.25,row))*.18,1));
            }
            else if(_Mode<1.5) c*=.97+.03*noise;
            else if(_Mode<2.5) {
                float row=floor(IN.worldPos.z/.28);
                float2 tile=float2(IN.worldPos.x/.42+fmod(row,2)*.5,IN.worldPos.z/.28);
                float2 f=frac(tile);
                float seams=smoothstep(.015,.05,f.x)*smoothstep(.015,.06,f.y);
                c*=lerp(.45,.8+.3*hash(floor(tile)),seams);
                o.Normal=normalize(float3(0,(1-f.y)*.12,1));
            }
            else if(_Mode<3.5) c*=tex2D(_MainTex,uv*.7).rgb;
            else if(_Mode<4.5) {
                float2 t=uv*1.4;float2 f=frac(t);
                float seam=smoothstep(.015,.04,min(f.x,f.y));
                c*=lerp(.5,.85+.16*hash(floor(t)),seam);
            }
            else {
                float2 t=uv*2;float2 f=frac(t);
                float seam=smoothstep(.012,.035,min(f.x,f.y));
                c*=lerp(.45,.85+.15*fmod(floor(t.x)+floor(t.y),2),seam);
            }
            o.Albedo=c;o.Metallic=0;o.Smoothness=_Smoothness;o.Occlusion=.94;
        }
        ENDCG
    }
    FallBack "Standard"
}
