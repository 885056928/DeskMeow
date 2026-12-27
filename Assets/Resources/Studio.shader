Shader "Maple/Studio"{
 Properties {_Slide("Shift",Float)=0}
 SubShader{ Pass{
 Cull Off ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct data {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 data vert(appdata_base v){data o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
 float _Slide;
 float box(float2 p,float2 size,float r){
   float2 d=abs(p-size*.5)-size*.5+r;
   return length(max(d,0))+min(max(d.x,d.y),0)-r;
 }
 float3 panel(float3 c,float2 p,float2 size,float3 accent){
    float d=box(p,size,13);
    c=lerp(c,float3(.28,.25,.32),.14*exp(-.048*max(0,box(p-float2(1,10),size,13))));
    if(d>0)return c;
    c=float3(.997,.99,.98);
    if(p.y<44){
        c=lerp(c,accent,.21);
        if(length(p-float2(24,22))<6||length(p-float2(43,22))<6||length(p-float2(62,22))<6)c=accent;
    }else{
        if(box(p-65,float2(60,60),15)<0)c=accent;
        if(box(p-float2(65,148),float2(size.x*.61,9),4)<0)c=lerp(c,accent,.35);
        if(box(p-float2(65,175),float2(size.x*.39,9),4)<0)c=lerp(c,accent,.24);
    }
    return c;
 }
 fixed4 frag(data i):SV_Target{
    float2 p=float2(i.uv.x,1-i.uv.y)*float2(1120,720);
    float3 c=lerp(float3(.76,.87,.9),float3(1,.894,.804),saturate(i.uv.x*.62+i.uv.y*.38));
    c+=.07*pow(saturate(1-length(p-float2(330,260))/520),2);
    c=panel(c,p-float2(48+_Slide,379),float2(490,245),float3(.34,.64,.65));
    c=panel(c,p-float2(698,446),float2(371,186),float3(.9,.52,.35));
    if(p.y>=666)c=lerp(c,1,.74);
    if(abs(p.x-560)<131 && box(float2(fmod(p.x+7,54),p.y)-float2(12,678),float2(30,30),8)<0)c=float3(.7,.77,.79);
    return float4(c,1);
 }
 ENDCG
 }}
}
