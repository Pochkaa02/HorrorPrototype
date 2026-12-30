Shader "Mother House/Blue hour"
{
    Properties { _Weather ("Clouds and grain",2D)="gray" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Weather;
            struct Varyings { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 color:COLOR; };
            Varyings vert(appdata_full v)
            {
                Varyings o;

                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                // Drops share depth along the sector axis, so all three vertices fall together.
                if(v.color.g>.99 && v.color.r<.02) {
                    float axis=abs(o.world.x)>abs(o.world.z)?o.world.x:o.world.z;
                    o.world.y+=2.9-6*frac(_Time.y*1.14+axis*.27);
                }
                o.pos=UnityWorldToClipPos(o.world);
                o.color=v.color.rgb;
                return o;
            }
            fixed4 frag(Varyings i):SV_Target
            {
                float3 p=i.world;
                float3 dir=normalize(p-_WorldSpaceCameraPos);
                half3 horizon=half3(.43,.53,.65);
                if(max(abs(p.x),max(abs(p.y),abs(p.z)))>65)
                {
                    float2 uv=dir.xz/(max(.04,dir.y)+.27);
                    half cloud=tex2D(_Weather,uv*.18).r;
                    return half4(lerp(horizon,half3(.155,.235,.36),saturate(dir.y*1.3))+.13*(cloud-.5),1);
                }
                half3 c=i.color;
                if(c.g>.99 && c.r<.02) return half4(.39,.49,.59,1);
                float3 n=abs(normalize(cross(ddx(p),ddy(p))));
                float2 uv=n.y>.6?p.xz:float2(n.x>.6?p.z:p.x,p.y);
                float3 grain=tex2D(_Weather,uv*.43).rgb;
                float dist=distance(p,_WorldSpaceCameraPos);
                half shade=.68+.32*n.y+.18*n.x;
                half3 surface=c*half3(.61,.75,.89)*shade;
                if(p.y<.02 && n.y>.8) {
                    surface*=.48+.9*grain.r;
                    surface+=half3(.14,.18,.23)*smoothstep(.56,.77,grain.r)*saturate(1-abs(dir.y));
                }
                else if (c.r>.94 && c.g>.43) {
                    float curtain=sin(uv.x*38)*.075+grain.r*.22;
                    surface=c*(.75+curtain);
                }
                else {
                    float boards=(dist>8 && n.y<.1 && c.r>.24) ? smoothstep(.83,.99,frac(p.y*6.7)) : 0;
                    surface*=.94+(grain.r-.5)*.5+(grain.b-.5)*.5-.25*boards;
                }
                float mist=1-exp(-max(0,dist-2)*(.024+.014*saturate(1-p.y*.19)));
                if(c.r>.94)mist*=.32;
                return half4(lerp(surface,horizon,mist),1);
            }
            ENDCG
        }
    }
}
