Shader "Hidden/Mother House/Contact"
{
 Properties { _MainTex ("Frame", 2D) = "white" {} }
 SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float3 viewPoint(float2 uv, float2 scale) {
    float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
    return float3((uv-.5)*scale,1)*depth;
 }
 fixed4 frag(v2f_img i):SV_Target {
    fixed4 color=tex2D(_MainTex,i.uv);
    float2 uv=i.uv;
    #if UNITY_UV_STARTS_AT_TOP
    if (_MainTex_TexelSize.y<0) uv.y=1-uv.y;
    #endif
    float2 scale=2/float2(UNITY_MATRIX_P._m00,abs(UNITY_MATRIX_P._m11));
    float3 p=viewPoint(uv,scale);
    float3 normal=normalize(cross(ddy(p),ddx(p)));
    if(normal.z>0) normal=-normal;
    if(p.z>9 || p.z<.18) return color;
    float occlusion=0;
    float2 dir=float2(.8,.6);
    [unroll] for(int j=0;j<16;j++){
      float f=(j+.7)/16;
      float2 s=uv+dir*(.009+.21*f*f)/(scale*p.z);
      float3 d=viewPoint(s,scale)-p;
      float d2=dot(d,d)+.00001;
      occlusion+=saturate((dot(normal,d)-.002)*rsqrt(d2)-.075)*saturate(1-d2*10);
      dir=mul(float2x2(-.73737,-.67549,.67549,-.73737),dir);
    }
    color.rgb*=1-min(.34,occlusion*.104)*(1-smoothstep(5,9,p.z));
    return color;
 }
 ENDCG
 }
 }
}
