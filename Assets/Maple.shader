Shader "Maple/Satin" {
 Properties { _MainTex ("Portrait",2D)="white"{} _Blink("Eyes",Float)=0 _Focus("Gaze",Vector)=(0,0,0,0) }
 SubShader {
 Tags { "RenderType"="Opaque" }
 CGINCLUDE
 #include "UnityCG.cginc"
 float4 _CapA[11],_CapB[11];
 float _Profile;
 struct inputMesh {float4 vertex:POSITION;float3 normal:NORMAL;float2 texcoord:TEXCOORD0;float2 region:TEXCOORD1;};
 float3 pushOut(float3 p,int k) {
    float3 a=_CapA[k].xyz,ab=_CapB[k].xyz-a;
    float3 d=p-a-ab*saturate(dot(p-a,ab)/max(1e-8,dot(ab,ab)));
    float len=max(.00001,length(d));
    return p+d*max(0,(_CapA[k].w+.003)/len-1);
 }
 // 蒙皮后按第二套 UV 分区，固定发根和腰头，描边与主通道共享同一位置。
 float3 contacts(inputMesh v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 q=p;
    int zone=(int)round(v.region.x*10);
    if(zone==1 || zone==2){
       if(zone==1)q=pushOut(q,1);
       q=pushOut(pushOut(q,2),0);
       q=pushOut(pushOut(q,3),7);
       q=pushOut(pushOut(q,4),8);
    }else if(zone==3){
       q=pushOut(pushOut(q,6),10);
       q=pushOut(pushOut(q,5),9);
    }
    return lerp(p,q,saturate(v.region.y));
 }
 ENDCG
 Pass {
 Cull Front
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 float4 vert(inputMesh v):SV_POSITION { return UnityWorldToClipPos(contacts(v)+UnityObjectToWorldNormal(v.normal)*.0016); }
 fixed4 frag():SV_Target{return fixed4(.28,.145,.136,1);}
 ENDCG
 }
 Pass {
 Cull Back
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 norm:TEXCOORD1;};
 sampler2D _MainTex;
 float _Blink;float4 _Focus;
 v2f vert(inputMesh v) {
 v2f o;o.pos=UnityWorldToClipPos(contacts(v));o.uv=v.texcoord.xy;
 if(abs(v.region.x-.4)<.01){
    float2 xy=abs(o.uv*float2(1536,-1024)+float2(-293,875));
    o.uv.x-=_Profile*pow(abs(_Profile),3)*(1-smoothstep(12,29,xy.y))*(1-smoothstep(43,62,xy.x))*10/1536;
 }
 o.norm=UnityObjectToWorldNormal(v.normal);return o;
 }
 fixed4 frag(v2f i):SV_Target {
 float2 sz=float2(1536,-1024);
 float2 p=i.uv*sz+float2(0,1024);
 float2 q=float2(abs(p.x-293)-29,p.y-149);
 float2 uv=i.uv;
 float skin=0,lid=0;
 if(abs(q.x)<21 && abs(q.y)<15){
   float mask=1-smoothstep(.86,1.08,length(q/float2(19,13.5)));
   float2 aim=float2(_Focus.x*3.1,_Focus.y*1.8)*exp(-dot(q,q)/104);
   uv-=aim/sz;
   float y=(q.y-1)/max(.055,1-_Blink);
   uv.y+=mask*(clamp(y,-11,10)-q.y+1)/sz.y;
   skin=mask*smoothstep(8,12,abs(y))*smoothstep(0,.3,_Blink);
   lid=smoothstep(.65,.99,_Blink)*(1-smoothstep(.55,1.65,abs(q.y-1.6+.011*q.x*q.x)))*mask;
 }
 float3 col=tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
 col=lerp(col,float3(1,.879,.801),skin);
 col=lerp(col,float3(.26,.12,.13),lid);
 float2 blush=(abs(p-float2(293,164))-float2(34,0))/float2(10,5);
 col=lerp(col,float3(.99,.56,.48),.37*_Focus.z*exp(-dot(blush,blush)));
 float2 mouth=p-float2(293,182);
 if(abs(mouth.x)<10 && abs(mouth.y)<10){
    float gap=(1-pow(mouth.x/9,2))*8*_Focus.w;
    float v=mouth.y-1.6+.022*mouth.x*mouth.x;
    float m=saturate(min(v+.55,gap-v)*1.6);
    col=lerp(col,lerp(float3(.47,.14,.15),float3(1,.55,.46),smoothstep(1,5,v)),m);
 }
 float3 n=normalize(i.norm);
 float l=dot(n,normalize(float3(.38,.72,.62)));
 col*=lerp(float3(.86,.79,.82),float3(1.02,1.01,1),smoothstep(-.42,.39,l));
 col+=.038*pow(saturate(1-abs(n.z)),3);
 return float4(col,1);
 }
 ENDCG
 }
 }
}
