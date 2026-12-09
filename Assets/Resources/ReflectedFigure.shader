Shader "Mother House/Reflected Figure"
{
    Properties
    {
        _Patina ("Grain", 2D) = "gray" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Face ("Face", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Patina;
            half4 _Color;
            half _Face;
            struct Output
            {
                float4 vertex:SV_POSITION;
                float3 local:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 eye:TEXCOORD2;
            };
            Output vert(appdata_base input)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(input.vertex);
                o.local = input.vertex.xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.eye = WorldSpaceViewDir(input.vertex);
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                half3 n = normalize(i.normal);
                half edge = pow(1 - abs(dot(n,normalize(i.eye))), 3);
                half key = saturate(dot(n, normalize(half3(.36,.86,.27))));
                half3 grain = tex2D(_Patina, i.local.xy * float2(4,2)).rgb - .5;
                half3 c = _Color.rgb * (.35 + .85 * key + .19 * grain.r + .24 * grain.b);
                c += half3(.11,.15,.19) * edge;
                if (_Face > .5 && i.local.z > .02)
                {
                    // Локальные координаты головы в миллиметрах, глаза и рот следуют повороту.
                    float2 p = i.local.xy * 1000;
                    float2 q = float2(abs(p.x), p.y);
                    half lost = step(1.5, _Face);
                    half smile = saturate((_Face - 1) / .45);
                    float2 orbit = q - float2(32, 7);
                    orbit.y -= orbit.x * .12;
                    half socket = length(orbit / lerp(float2(24,11),float2(23,18),lost));
                    half3 skin = c;
                    c *= .08 + .92 * smoothstep(.78, 1.95, socket + grain.g * .3);
                    if (lost < .5)
                    {
                        half3 human = skin * (.48 + .52 * smoothstep(.32,1.8,socket));
                        float2 brow = float2(orbit.x, orbit.y - 13.5 + .018 * orbit.x * orbit.x);
                        human *= .23 + .77 * smoothstep(.6,1.36,length(brow / float2(21,3.2)) + grain.g * .25);
                        float2 lid = float2(orbit.x, orbit.y + .003 * orbit.x * orbit.x);
                        half eye = length(lid / float2(14,4.9));
                        half iris = length(lid - float2(-1,1));
                        half3 white = half3(.40,.37,.33) * (.15 + .85 * smoothstep(4.7,6.2,iris));
                        white *= .3 + .7 * smoothstep(2.2,3.7,iris);
                        white += .51 * (1 - smoothstep(.4,1.45,length(lid - float2(-2.5,2))));
                        human *= .2 + .8 * smoothstep(.86,1.55,eye);
                        human = lerp(human, white, 1-smoothstep(.66,1,eye));
                        half beard = smoothstep(38,89, -p.y + q.x*.46);
                        human *= 1 - beard * (.25 + .42 * grain.b);
                        c = lerp(human,c,smile);
                    }
                    float2 mouth = float2(p.x, p.y + lerp(53,76,lost));
                    mouth.y -= lerp(-.0018,.008,smile) * p.x*p.x;
                    half lips = length(mouth / lerp(float2(31,2.4),float2(33,47),lost));
                    c *= lerp(.29,.025,smile) + lerp(.71,.975,smile) * smoothstep(.7,1.44,lips + grain.b * .14);
                    half bridge = length((q - float2(9,-26))/float2(5,3));
                    c *= .15 + .85 * smoothstep(.55,1.3,bridge);
                    if (lost > .5)
                    {
                        half pupil = length(orbit + float2(2,1));
                        half tear = abs(q.x - 34 + grain.g*12 + p.y*.085);
                        c *= 1 - .75 * (1-smoothstep(0,7,tear)) * smoothstep(-85,-14,p.y) * step(p.y,0);
                        c += half3(.91,.87,.72) * (1-smoothstep(1.3,3.8,pupil));
                    }
                }
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
