Shader "Mother House/Laundry surfaces"
{
    Properties {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Patina ("Clouds, drips and grain", 2D) = "gray" {}
        _Glossiness ("Smoothness", Range(0,1)) = .3
        _Metallic ("Metal", Range(0,1)) = 0
        _Finish ("Finish", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _Patina;
        fixed4 _Color;
        half _Glossiness, _Metallic, _Finish;
        struct Input {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };
        void surf(Input i, inout SurfaceOutputStandard o) {
            float3 p=i.worldPos;
            float3 n=normalize(WorldNormalVector(i,float3(0,0,1)));
            float2 uv=abs(n.y)>.65?p.xz:(abs(n.x)>.65?p.zy:p.xy);
            float3 grain=tex2D(_Patina,uv*1.43).rgb;
            float3 fine=tex2D(_Patina,uv*4.7).rgb;
            float m=grain.r-.5;
            float g=grain.b-.5;
            float3 c=tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb;
            float polish=_Glossiness;
            float spec=0;
            float bump=.03;
            if (_Finish==1) { // Glazed enamel and porcelain
                float base=saturate((.35-p.y)*6);
                float seam=saturate(1-abs(p.y-.949)*100);
                float lip=saturate(1-abs(p.y-.972)*32);
                float stains=smoothstep(.51,.89,grain.g*.61+grain.r*.39+.19*base+.15*seam+.13*lip);
                float flecks=smoothstep(.725,.88,fine.r*.55+fine.b*.45+stains*.14);
                float chip=smoothstep(.72,.84,fine.b*.46+grain.r*.54+.14*base+.13*seam);
                c*=1+m*.26+g*.09;
                c=lerp(c,float3(.39,.215,.105),stains*.64);
                c=lerp(c,float3(.19,.105,.064),saturate(chip+flecks));
                polish=saturate(.57+m*.48-stains*.35);
                if (p.z> -1.04 && p.x< -6.13) {
                    float scale=1-smoothstep(.002,.015,abs(p.y-.777+.013*m+.008*g));
                    float drain=1-smoothstep(.048,.11,length(p.xz-float2(-6.5,-.582))+.03*m);
                    float lime=saturate(scale*.77+drain*.82+stains*.48);
                    c=lerp(c,float3(.89,.85,.69),lime*.72);
                    c*=1-.28*drain;
                    polish=lerp(polish,.15,lime);
                }
                spec=.22;
            } else if (_Finish==2 || _Finish==3) { // Timber and chipped paint
                float edge=1-saturate(abs(p.y-.95)*33);
                edge=max(edge,1-saturate(abs(p.y-.882)*25));
                float wear=smoothstep(.613,.74,grain.r*.38+grain.b*.62+.105*edge);
                c*=1.07+m*.39+g*.53+(fine.b-.5)*.25;
                c=lerp(c,float3(.73,.46,.235)*(1+g),wear*(_Finish==3?.94:.58));
                bump=.13;
                spec=.12;
            } else if (_Finish==4) { // Terry cloth
                float2 loops=tex2D(_Patina,uv*2.77).gb;
                c*=1.16+m*.35+(loops.x-.5)*1.35+(loops.y-.5)*.58;
                float v=i.uv_MainTex.y;
                if(v>9) {
                    float distanceToBand=min(abs(frac(v)-.86),abs(frac(v)-.91));
                    float filtering=max(.001,fwidth(v));
                    float band=1-smoothstep(.006-filtering,.006+filtering,distanceToBand);
                    float3 thread=v<13 ? float3(.09,.25,.23) : (v<17 ? float3(.89,.77,.57) : float3(.62,.21,.12));
                    c=lerp(c,thread*(1+.52*m+.62*(loops.x-.5)),band*.94);
                }
                bump=.49;
                polish=.06;
            } else if (_Finish==5) { // Floor
                float2 f=p.xz;
                float spots=min(length((f-float2(-6.02,-.68))*float2(1.8,1))-.14,
                                length((f-float2(-5.89,-.77))*float2(1,1.6))-.086);
                spots=min(spots,length(f-float2(-5.93,-.56))-.031);
                spots=min(spots,length((f-float2(-5.14,-.69))*float2(.76,1.4))-.087);
                float puddle=1-smoothstep(-.007,.008,spots+.061*m+.014*g);
                float wet=max(puddle,.52*smoothstep(.45,.69,grain.r+.07));
                c*=1-puddle*.22;
                polish=.29+wet*.39;
                spec=.07+wet*.28;
                c*=1.07-wet*.08;
                bump=.12;
            }
            o.Normal=normalize(float3((fine.gb-.5)*bump,1));
            o.Albedo=saturate(c);
            o.Smoothness=polish;
            o.Metallic=_Metallic;
            // Approximate the reflection of the west window on polished surfaces.
            float3 ray=reflect(normalize(p-_WorldSpaceCameraPos),n);
            float2 hit=p.zy+ray.zy*((-7-p.x)/min(-.001,ray.x));
            float2 d=abs(hit-float2(-.9,1.63))+m*.18;
            float2 frame=1-smoothstep(float2(.44,.56),float2(.62,.73),d);
            float divider=smoothstep(.012,.07,d.x);
            o.Emission=frame.x*frame.y*divider*spec*float3(.53,.70,.89);
        }
        ENDCG
    }
    Fallback "Standard"
}
