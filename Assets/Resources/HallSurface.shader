Shader "Mother House/Hall PBR"
{
 Properties {
 _EntryPrint("Entry print or timber grain",2D)="white"{}
 _LaundryHinge("Laundry door hinge", Vector)=(0,0,0,0)
 _PorchFinish("Porch finish",Float)=0
 _KitchenFinish("Kitchen finish", Float)=0  _Color("Tint",Color)=(.7,.67,.6,1) _MainTex("Albedo",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _RoughTex("Roughness",2D)="white"{} _Scale("Metres per repeat",Float)=2 _NormalStrength("Normal strength",Range(0,1))=.22 _Smoothness("Smoothness",Range(0,1))=.15 }
 SubShader {
 Tags {"RenderType"="Opaque"} LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 float4 _LaundryHinge;
 sampler2D _EntryPrint; float _PorchFinish;
 sampler2D _MainTex,_BumpMap,_RoughTex;fixed4 _Color;float _KitchenFinish,_Scale,_NormalStrength,_Smoothness;
 struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };
 // Small four-petal print on staggered rows of wallpaper.
 float paperPrint(float2 uv) {
  float2 cell = uv / float2(.13, .094);
  cell.x += .5 * frac(floor(cell.y) * .5) * 2;
  float2 p = abs(frac(cell) - .5) * float2(1.38, 1);
  float2 leaf = float2(max(p.x,p.y), min(p.x,p.y));
  float ink = 1 - smoothstep(.82, 1.16, length((leaf - float2(.108,0)) * float2(16,36)));
  return max(ink, 1 - smoothstep(.021,.036,length(p)));
 }
 void surf(Input i,inout SurfaceOutputStandard o) {
  float3 n=abs(WorldNormalVector(i,float3(0,0,1)));
  float2 uv=n.y>.6?i.worldPos.xz:(n.x>.6?i.worldPos.zy:i.worldPos.xy);uv/=max(.1,_Scale);
  o.Albedo=tex2D(_MainTex,uv).rgb*_Color.rgb;
  float3 normal=UnpackNormal(tex2D(_BumpMap,uv));o.Normal=normalize(float3(normal.xy*_NormalStrength,normal.z));
  o.Smoothness=_Smoothness*(1-tex2D(_RoughTex,uv).r*.65);o.Metallic=0;
  o.Occlusion=1;
  float3 pos = i.worldPos;
  // The dry side of the entry mat and the boot track get different wear.
  if (_PorchFinish==3 && pos.z< -2.19 && pos.z> -4.43 && pos.x> -1.92 && pos.x<2.92 && n.y>.7) {
    float3 wear=tex2D(_RoughTex,pos.xz*1.23).rgb-.5;
    float3 speck=tex2D(_RoughTex,pos.xz*6.81).rgb-.5;
    float zone=1-smoothstep(.19,1.41,length((pos.xz-float2(-.91,-4.13))*float2(.76,1))+.63*wear.r);
    float mud=zone*smoothstep(.09,.34,wear.b*.78+speck.r+.63*wear.g);
    o.Albedo*=1-.41*mud+.15*speck.g+.12*wear.r;
    o.Smoothness+=zone*(.14+.31*wear.r)-.13*mud;
  }
  if (_PorchFinish==4 && pos.x> -1.95 && pos.x<3 && pos.z> -4.4 && pos.z<4.2) {
    float2 stain=tex2D(_RoughTex,pos.xz*.54).rg-.5;
    float rim=min(abs(pos.x+1.91),min(abs(pos.z+4.36),abs(pos.z-4.11)));
    float age=1-smoothstep(.04,.54,rim+.27*stain.r);
    o.Albedo*=1-.23*age+.26*stain.r+.12*stain.g;
  }
  if (_KitchenFinish==1 && n.y<.28 && pos.x> -1.95 && pos.x< -.046 && pos.z> -2.13 && pos.z<4.16 && pos.y>.07 && pos.y<2.79) {
    float2 panel=n.x>.6?pos.zy:pos.xy;
    float aged=tex2D(_MainTex,panel*float2(1.19,.6)).r-.5;
    float upper=smoothstep(.98,.986,pos.y+aged*.013);
    float brocade=1-tex2D(_EntryPrint,panel/float2(.36,.47)).r;
    float seam=abs(frac(panel.x/.53)-.5);
    o.Albedo*=lerp(float3(.56,.67,.61),float3(1.19,1.04,.91)*(1-.42*brocade),upper);
    o.Albedo*=(1+.44*aged-.12*(1-smoothstep(0,.004,seam)))*(1-.23*smoothstep(2.36,2.79,pos.y));
  }
  bool mainBath = pos.x>.052 && pos.x<2.948 && pos.z>-.848 && pos.z<.848;
  if (n.y<.35 && (_KitchenFinish==7 || (_KitchenFinish==1 && mainBath))) {
   float2 plane = n.x>.6 ? pos.zy : pos.xy;
   float bloom = tex2D(_MainTex,plane*float2(.57,.91)+.27).r-.52;
   float streak = tex2D(_MainTex,plane*float2(4.3,.48)).g-.52;
   float fleck = tex2D(_MainTex,plane*3.85).b-.52;
   if (_KitchenFinish==7) {
    float depth = 1-smoothstep(-3.7,.18,pos.y);
    float damp = smoothstep(.025,.24,bloom+.61*streak+.38*fleck+.12*depth);
    float salt = smoothstep(.07,.21,fleck-.4*streak)*damp;
    o.Albedo *= lerp(float3(1,1,1),float3(.58,.64,.59),damp*(.32+.68*depth));
    o.Albedo *= 1+.54*bloom+.36*salt-.12*depth;
    o.Smoothness += .09*damp;
   } else {
    float edge = pos.y-1.186+.009*fleck;
    float paint = 1-smoothstep(-.003,.003,edge);
    float trim = 1-smoothstep(.006,.009,abs(edge+.026));
    float stain = 1-smoothstep(.14,.52,pos.y+.55*bloom+.32*streak);
    o.Albedo *= lerp(float3(1.06,1.04,.97),float3(.58,.81,.78),paint);
    o.Albedo *= 1-.29*trim-.35*stain+.37*bloom+.19*streak;
    o.Smoothness += .19*paint;
   }
  }
  // Utility-room enamel and powder-room beadboard stop at the inside wall faces.
  bool pantry = pos.x>.052 && pos.x<2.948 && pos.z>.952 && pos.z<2.748;
  bool powderRoom = pos.x> -1.947 && pos.x< -.053 && pos.z>4.252 && pos.z<5.944;
  if (_KitchenFinish==1 && n.y<.32 && (pantry || powderRoom) && pos.y>.074 && pos.y<2.79) {
   float2 wall=n.x>.6 ? pos.zy : pos.xy;
   float mottling=tex2D(_RoughTex,wall*float2(1.6,.83)).r-.5;
   float mark=tex2D(_MainTex,wall*float2(1.91,.68)).r-.5;
   float paintHeight=powderRoom ? .94 : 1.01;
   float paint=1-smoothstep(-.002,.002,pos.y-paintHeight+.008*mottling);
   float wet=1-smoothstep(.13,.50,pos.y+.22*mottling+.08*mark);
   float chip=smoothstep(.17,.34,mottling+.29*mark)*(.28+.63*wet);
   float3 enamel=powderRoom?float3(.52,.70,.69):float3(.64,.74,.60);
   o.Albedo*=lerp(float3(1.08,1.01,.90),enamel,paint*(1-chip))*(1-.28*wet+.17*mottling);
   o.Smoothness+=paint*(.21-.19*chip);
   if (powderRoom && paint>.0) {
    float board=wall.x/.083;
    float groove=abs(frac(board)-.5);
    float w=max(.001,fwidth(board));
    o.Albedo*=1-.43*(1-smoothstep(.013-w,.032+w,groove))*paint;
    o.Albedo*=1+.09*sin(floor(board+.5)*12.73)*paint;
   }
  }
  if (_KitchenFinish == 1 && n.y < .35 && pos.x > -6.91 && pos.x < -2.04 &&
      pos.z > .24 && pos.z < 5.91 && pos.y > .07 && pos.y < 2.79) {
   float2 paper = n.x > .6 ? pos.zy : pos.xy;
   float ink = 1-tex2D(_EntryPrint,paper/float2(.42,.52)).r;
   float age = smoothstep(.05,.56,min(pos.y-.08,2.79-pos.y));
   o.Albedo *= float3(1.07,.96,.84) * (1-.39*ink) * (.70+.30*age);
  }
  if (_LaundryHinge.z > .5) {
   float r=distance(pos.xz,_LaundryHinge.xy);
   float2 woodUV=float2(r,pos.y);
   float grain=tex2D(_MainTex,woodUV*float2(3,8)).r;
   float rubbed=1-smoothstep(.04,.19,length(float2(r-.74,pos.y-1.11))+.12*(grain-.5));
   float scuffs=1-smoothstep(.11,.32,pos.y+.24*(grain-.5));
   o.Albedo=lerp(o.Albedo,float3(.66,.44,.24),saturate(rubbed+scuffs)*smoothstep(.24,.72,grain)*.72);
   o.Smoothness+=rubbed*.15;
  }
  if (_KitchenFinish==1 && n.y<.3 && pos.x> -6.92 && pos.x< -4.04 && pos.z> -2.15 && pos.z<.14) {
   float2 wall=n.x>.6?pos.zy:pos.xy;
   float stain=tex2D(_RoughTex,wall*float2(1.27,.47)).r;
   float rim=n.x>.6?min(.12-pos.z,pos.z+2.11):min(pos.x+6.88,-4.08-pos.x);
   float aging=1-smoothstep(.05,.56,min(rim,pos.y-.12)+.29*(stain-.51));
   float moisture=1-smoothstep(.26,.93,length((pos-float3(-6.84,.84,-.63))*float3(.86,1,.86))+.35*(stain-.45));
   float fracture=abs(wall.x+1.77+.08*(pos.y-1.9)+.018*sin(pos.y*15)+.006*sin(pos.y*53)+.008*sin(pos.y*112));
   float crack=(1-smoothstep(.0007,.004,fracture))*(1-smoothstep(.18,.45,abs(pos.y-2.06)))*step(.6,n.x);
   o.Albedo*=1.01-.32*aging-.26*moisture-.42*crack;
   o.Albedo*=lerp(float3(1,1,1),float3(.89,.92,.78),moisture);
  }
  // The foyer ends at the partition, before the main corridor.
  if (_KitchenFinish == 1 && n.y < .35 && pos.x > -1.96 && pos.x < 2.96 &&
      pos.z > -4.42 && pos.z < (pos.x > 0 ? -.95 : -2.12) && pos.y > .07 && pos.y < 2.79) {
   float2 paper = n.x > .6 ? pos.zy : pos.xy;
   float2 coords = paper / float2(.39,.51);
   float ink = 1 - tex2D(_EntryPrint,coords).r;
   float patina = tex2D(_RoughTex, paper*1.61).r;
   float staining = tex2D(_MainTex,paper*float2(.72,.29)).r;
   float seam = abs(frac(coords.x)-.5);
   float edge = min(pos.y-.08,2.79-pos.y);
   float damp = 1-smoothstep(.03,.42,edge+(patina-.5)*.22);
   float rubbed = smoothstep(.58,.89,patina) * (1-smoothstep(.2,1.25,pos.y));
   float3 dye = float3(.66,.78,.80) * ink * (.65+.35*staining) * (1-.73*rubbed);
   o.Albedo *= float3(1.36,1.18,.97) * (1-dye);
   o.Albedo *= (.87+.18*staining) * (1-.31*damp-.13*(1-smoothstep(0,.005,seam)));
   o.Smoothness = .08 + .09*rubbed;
  }
  if (_PorchFinish == 1) {
   float2 plank = pos.xz;
   float row = (pos.z+6.77)/.148;
   float index = floor(row);
   float along = pos.x + sin(index*52.34)*1.81;
   float grain = tex2D(_MainTex,float2(along*.58,row*.103)).r;
   float wet = tex2D(_RoughTex,plank*.63).r;
   float tread = 1-smoothstep(.25,1.12,abs(pos.x+.9));
   if (pos.y > .067 && n.y > .65) {
    float side = .5-abs(frac(row)-.5);
    float end = .5-abs(frac(along/2.19)-.5);
    float joint = min(side*.148,end*2.19);
    // Filter fine joints when a pixel spans several millimetres of decking.
    float pixel = max(fwidth(pos.z),fwidth(pos.x));
    float width = .0045 + pixel*.65;
    float gap = 1 - (1-smoothstep(0,width,joint)) * (.0045/width);
    float edge = (1-smoothstep(.004,.011+pixel,joint)) * (.008/(.008+pixel));
    float tint = .91+.09*cos(index*74.31);
    o.Albedo = float3(.49,.397,.324)*(.27+1.42*grain)*tint*(.18+.82*gap);
    o.Albedo *= 1+.14*edge+.13*tread;
    o.Smoothness = gap*(.35+.46*wet-.14*tread);
    o.Normal = normalize(float3(normal.xy*.24+float2(0,edge*sign(frac(row)-.5)*.36),1));
   } else {
    float2 stone = n.y > .65 ? pos.xz : float2(pos.x,pos.y);
    float chip = tex2D(_RoughTex,stone*2.7).r;
    float lip = 1-smoothstep(.005,.042,abs(frac((pos.z+7.31)/.27+.5)-.5)*.27);
    o.Albedo = float3(.38,.36,.33)*(.44+.62*chip+.2*tread+.27*lip);
    o.Smoothness = .25+.30*wet;
   }
  }
  if (_PorchFinish == 2 && pos.z < -4.58 && pos.z > -6.05 &&
      pos.x > -2.02 && pos.x < 3.02 && n.y < .5) {
   float2 board = n.x>.6 ? pos.zy : pos.xy;
   float course = (pos.y-.074)/.145;
   float grain = tex2D(_EntryPrint,float2(board.x*.52+floor(course)*.31,board.y*1.25)).r;
   float exposed = 1-smoothstep(.08,.69,pos.y);
   float wear = smoothstep(.54,.78,grain+.095*exposed);
   float bevel = 1-smoothstep(.01,.07,frac(course));
   o.Albedo *= float3(.9,.96,.94)*(.78+.50*grain)*(1-.22*bevel-.24*exposed);
   o.Albedo = lerp(o.Albedo,float3(.46,.31,.21),wear*.48);
   o.Smoothness = .21-.12*wear;
  }
  // The shell shares materials across rooms. Only finish the interior faces here.
  if (_KitchenFinish > .5 && pos.x > 3.055 && pos.x < 6.91 &&
      pos.z > -.855 && pos.z < 5.91 && pos.y > .05 && pos.y < 2.795) {
   if (_KitchenFinish < 1.5 && n.y < .4) {
    float2 wall = (n.x > .6) ? pos.zy : pos.xy;
    float fade = tex2D(_MainTex, wall*.63).r;
    float age = smoothstep(0,.54,pos.y) * smoothstep(0,.37,2.8-pos.y);
    float seam = abs(frac(wall.x/.52)-.5);
    float print = paperPrint(wall) * (1-smoothstep(.002,.012,fwidth(wall.y)));
    o.Albedo *= float3(1.03,.93,.83) * lerp(.62,1,age) * (.84+.18*fade);
    o.Albedo *= 1 - .37*print - .11*(1-smoothstep(0,.004,seam));
    o.Smoothness = .055;
   }
   if (_KitchenFinish > 1.5 && pos.z < 2.51 && n.y > .8) {
    float2 cell = (pos.xz-float2(3.1,-.8))/.375;
    float2 edge = abs(frac(cell)-.5);
    float grout = smoothstep(.488,.499,max(edge.x,edge.y));
    float alternate = frac((floor(cell.x)+floor(cell.y))*.5)*2;
    float wear = tex2D(_MainTex,pos.xz*.39).r;
    o.Albedo *= lerp(float3(.76,.78,.74),float3(1,.95,.87),alternate);
    o.Albedo *= (1-.42*grout)*(.76+.29*wear);
    o.Smoothness = lerp(.45,.12,grout);
   }
  }
 }
 ENDCG
 }
 FallBack "Standard"
}
