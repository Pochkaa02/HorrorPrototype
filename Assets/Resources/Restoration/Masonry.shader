Shader "Mother House/Cellar surfaces" {
 Properties {
  _MainTex("Original surface",2D)="white"{}
  _BumpMap("Normal",2D)="bump"{}
  _Patina("Moisture and efflorescence",2D)="gray"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Boards("Wood",Float)=0
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 #include "UnityStandardUtils.cginc"
 sampler2D _MainTex,_BumpMap,_Patina;
 fixed4 _Color;
 half _Boards;
 struct Input { float2 uv_MainTex; float3 worldPos; };
 void surf(Input i,inout SurfaceOutputStandard o) {
   float3 p=i.worldPos;
   float height=p.y+4;
   float2 uv=i.uv_MainTex;
   float2 gap=2.91-abs(p.xz);
   float2 wall=float2(gap.x<gap.y?p.z:p.x,height);
   float2 q=_Boards>.5?p.xz:wall;
   float3 m=tex2D(_Patina,q*float2(.39,.48)).rgb-.5;
   float3 run=tex2D(_Patina,q*float2(1.75,.34)).rgb-.5;
   float3 dust=tex2D(_Patina,q*3.7).rgb-.5;
   float grain=dot(m,float3(.67,.26,.19))+.36*run.r+.18*dust.b;
   float3 original=tex2D(_MainTex,uv).rgb;
   o.Normal=UnpackScaleNormal(tex2D(_BumpMap,uv),.89);
   o.Albedo=original*_Color.rgb;
   if (_Boards>.5) {
     float edge=1-smoothstep(.04,.79,min(gap.x,gap.y)+grain*.6);
     float grit=smoothstep(.08,.31,grain+.15*edge);
     float scuff=1-smoothstep(.23,.79,abs(p.x-.26)+.28*grain);
     float trail=scuff*smoothstep(.6,2.5,p.z);
     o.Albedo*=1-.34*edge-.19*grit+.18*trail+.24*dust.r;
     o.Smoothness=.16+.11*trail+.16*edge*grit;
     o.Occlusion=1-.41*edge;
   } else {
     float edge=min(max(gap.x,gap.y),2.79-height);
     float wet=1-smoothstep(.07,.94,height+.98*grain+.19*run.g);
     float bloom=1-smoothstep(.015,.15,abs(height-.58+.94*grain+.16*dust.r));
     float seep=smoothstep(.055,.34,m.r+.44*run.g+.51*run.r+.39*dust.r);
     float corner=1-smoothstep(.0,.69,edge+.43*grain);
     float mineral=saturate(.48*wet+.65*seep+.32*corner);
     o.Albedo*=lerp(float3(1.06,1,.92),float3(.41,.45,.38),mineral);
     o.Albedo*=1+.49*grain-.22*corner;
     o.Albedo+=float3(.105,.096,.075)*bloom*smoothstep(-.22,.12,dust.g);
     o.Occlusion=1-.34*corner-.21*wet;
     o.Smoothness=.08+.26*wet+.1*seep;
   }
 }
 ENDCG
 }
 Fallback "Standard"
}
