Shader "Mother House/Episode Dirt"
{
 Properties { _MainTex("UV reference",2D)="white"{} _Color("Dust colour",Color)=(.24,.20,.14,.8) _CleanAmount("Wiped",Range(0,1))=0 _Wet("Wet",Range(0,1))=0 }
 SubShader {
 Tags {"Queue"="Transparent-10" "RenderType"="Transparent"} Offset -1,-1 ZWrite Off
 CGPROGRAM
 #pragma surface surf Standard alpha:fade fullforwardshadows
 #pragma target 3.0
 sampler2D _MainTex; fixed4 _Color;float _CleanAmount,_Wet;
 struct Input {float2 uv_MainTex;float3 worldPos;};
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 void surf(Input i,inout SurfaceOutputStandard o){
  float grain=noise(i.worldPos.xz*90),cloud=noise(i.worldPos.xz*13);
  float edge=1-smoothstep(.26,.5,length(i.uv_MainTex-.5));
  float dirtMask=tex2D(_MainTex,i.uv_MainTex).r;
  float opacity=lerp(dirtMask,edge,_Wet);
  float wipe=smoothstep(_CleanAmount-.06,_CleanAmount+.1,i.uv_MainTex.y*.75+cloud*.25);
  o.Albedo=_Color.rgb*(.75+cloud*.25);o.Alpha=_Color.a*opacity*(.35+.65*grain)*wipe;
  o.Metallic=0;o.Smoothness=lerp(.04,.65,_Wet);
 }
 ENDCG
 }
 FallBack "Transparent/Diffuse"
}
