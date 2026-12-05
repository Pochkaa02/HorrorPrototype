Shader "Mother House/Kitchen joinery"
{
    Properties
    {
        _MainTex ("Paint", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BumpMap ("Paint relief", 2D) = "bump" {}
        _BumpScale ("Relief scale", Float) = .56
        _MetallicGlossMap ("Surface", 2D) = "white" {}
        _Patina ("Clouds and pitting", 2D) = "gray" {}
        _Timber ("Exposed ash", 2D) = "white" {}
        _Edge ("Moulding", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _Patina, _Timber, _MetallicGlossMap;
        fixed4 _Color;
        half _Edge, _BumpScale;
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 p = i.worldPos;
            float3 n = abs(WorldNormalVector(i, float3(0,0,1)));
            float2 face = n.y > .65 ? p.xz : (n.x > .65 ? p.zy : p.xy);
            float3 broad = tex2D(_Patina, face * .74).rgb - .5;
            float3 spots = tex2D(_Patina, face * 3.13).rgb - .5;
            float3 pores = tex2D(_Patina, face * 8.37).rgb - .5;
            float3 wood = tex2D(_Timber, face.yx * float2(.89,2.14)).rgb;
            float3 paint = tex2D(_MainTex,i.uv_MainTex).rgb * _Color.rgb;
            float polish = tex2D(_MetallicGlossMap, i.uv_MainTex).a;
            // Coordinates in metres along each of the three counter runs.
            float u = p.z < -.12 ? p.x-5.24 : (p.x < 5 ? p.z-1.21 : p.z-.70);
            float local = abs(frac(u/.6+.5)-.5)*.6;
            float kick = 1-smoothstep(.23,.43,p.y+.14*broad.r);
            float drawer = 1-smoothstep(.045,.155,local);
            float handles = min(abs(p.y-.84),min(abs(p.y-.59),abs(p.y-.34)));
            float pull = drawer*(1-smoothstep(.031,.094,handles));
            float knob = 1-smoothstep(.032,.112,length(float2(local-.245,p.y-.882)));
            float contact = max(pull,knob) * (1-step(1.02,p.y));
            float rail = 1-smoothstep(.008,.049,abs(p.y-.949));
            float wet = 1-smoothstep(.18,.56,abs(p.z-1.3)+.11*broad.b);
            wet *= step(6,p.x)*(1-step(1.02,p.y));
            float drips = tex2D(_Patina,face*float2(13,1.4)).b;
            float streak = wet*smoothstep(.60,.81,drips+spots.g*.34);
            float exposure = .14*_Edge + .15*contact + .068*kick + .072*rail;
            float chips = smoothstep(.212,.294,exposure+spots.b*.47+pores.g*.44+broad.r*.28);
            float rubbed = saturate(.69*contact+.20*_Edge+.14*rail);
            float3 undercoat = lerp(float3(.79,.67,.46), wood*float3(.94,.66,.42), smoothstep(.2,.87,chips));
            paint *= float3(1.06,1.105,1.015)*(1+.41*broad.r+.19*spots.g+.13*pores.r);
            paint *= 1-.29*kick-.23*streak;
            paint = lerp(paint,float3(.73,.68,.47),rubbed*.35);
            o.Albedo = lerp(paint,undercoat,chips*.88);
            o.Smoothness = saturate(.14+.6*polish+.27*rubbed+.18*spots.r-.15*chips-.08*kick);
            half3 normal = UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
            normal.xy *= _BumpScale;
            normal.xy += .095*pores.gb + .13*chips*spots.rg;
            o.Normal = normalize(normal);
        }
        ENDCG
    }
    Fallback "Standard"
}
