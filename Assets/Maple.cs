using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Maple:MonoBehaviour
{
    public SkinnedMeshRenderer body;
    Camera lens;
    Transform root;
    Material silk;
    readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
    readonly Dictionary<string,Quaternion> rest=new Dictionary<string,Quaternion>();
    float clock,seat,gaze,vertical,lean,hair,wave,hug,pat,doze,lift,air,impact,head,tail;
    float turnAt=-6,bodyTurn,earAt=-5;
    float nextBlink=2.1f,blinkStart=-1;
    float greetAt=-6,comboAt=-6,lastAction,landAt=-6;
    bool held,dragging,posing;
    static float Ease(float t)=>.5f-.5f*Cos(PI*Clamp01(t));
    static float Window(float t,float up,float stop,float end)=>Ease(t/up)*(1-Ease((t-stop)/(end-stop)));
    void Start()
    {
        lens=GetComponent<Camera>();
        root=body.transform.root;
        body.updateWhenOffscreen=true;
        silk=body.material;
        foreach(var bone in body.bones){bones.Add(bone.name,bone);rest.Add(bone.name,bone.rotation);}
        if(root.TryGetComponent(out Animator animator))animator.enabled=false;
        if(Environment.GetCommandLineArgs().ContainsArg("-poses")) {StartCoroutine(Poses());return;}
        if(Environment.GetCommandLineArgs().ContainsArg("-movie")){StartCoroutine(Showcase());return;}
        StartPet();
    }
    // 在统一世界轴上叠加关节角，避免 FBX 导入后各骨骼的局部轴方向不同。
    void Joint(string name,Quaternion q){bones[name].rotation=q*rest[name];}
    Quaternion Rot(float x=0,float y=0,float z=0)=>Quaternion.Euler(x,y,z);
    float Follow(float x,float dest,float rate,float dt)=>Lerp(x,dest,1-Exp(-dt*rate));
    void Motion(float dt,float lookX,float lookY,float force)
    {
        var t=clock;
        if(t>=nextBlink){blinkStart=t;nextBlink=t+3.12f+.8f*Sin(t*3);}
        doze=Follow(doze,t-lastAction>90?1:0,2.4f,dt);
        gaze=Follow(gaze,lookX*(1-doze),20,dt);
        vertical=Follow(vertical,lookY*(1-doze),17,dt);
        head=Follow(head,gaze,6,dt);
        wave=Follow(wave,Window(t-greetAt,.36f,1.15f,1.65f),17,dt);
        hug=Follow(hug,Window(t-comboAt,.32f,.99f,1.42f),15,dt);
        pat=Follow(pat,held?1:0,6,dt);
        lift=Follow(lift,dragging?1:0,9,dt);
        lean=Follow(lean,force,10,dt);
        hair=Follow(hair,lean*1.25f+head*.41f+.12f*Sin(2*t),5,dt);
        tail=Follow(tail,lean+air*.5f,3.4f,dt);
        impact=Window(t-landAt,.088f,.105f,.4f);
        stretch=Window(t-stretchAt,.88f,1.53f,2.53f)*(1-seat);
        bodyTurn=walkingYaw+360*Ease((t-turnAt)/2.8f);
        Dynamics(dt);
        Apply();
    }
    void Apply()
    {
        float t=clock,breath=Sin(2.32f*t)*.5f+.5f;
        float blink=Max(Max(doze,Max(pat,stretch)),Window(t-blinkStart,.072f,.103f,.229f));
        silk.SetFloat("_Blink",blink);
        silk.SetVector("_Focus",new Vector4(gaze,vertical,Max(wave,Max(pat,hug)),Max(.85f*wave,.35f*lift)));
        body.SetBlendShapeWeight(0,seat*100);
        float bow=5*impact+10*doze+3*pat;
        float facing=Abs(walkingYaw)/90;
        var pelvis=Rot(0,bodyTurn+(1-facing)*(-head*7+2*Sin(t*1.3f)),0);
        float counter=walkMix*Cos(cycle-.18f);
        var spine=pelvis*Rot(bow+breath*1.7f+3*walkMix-6*stretch,4.2f*counter,lean*9+wave*4+stretch*4.5f*Sin(t*2.5f)+1.9f*walkMix*Sin(cycle)-1.1f*Sin(t*1.95f));
        var face=spine*Rot(8*vertical-pat*(8+3*Sin(t*5))+doze*11-stretch*9,-head*(16-12*facing)-walkingYaw*.15f,
            4*head+wave*6+pat*(10+4*Sin(4*t))+doze*9);
        Joint("Pelvis",pelvis);
        Joint("Spine",spine);
        Joint("Head",face);
        Secondary(pelvis,spine,face);
        Joint("Ribbon",spine*Rot(-8*lift,0,hair*12));
        Joint("Tail",pelvis*Rot(6*Sin(t*2)+10*air,12*Sin(t*1.7f)-tail*18,-6*Sin(t*2.3f)+seat*9));
        Joint("TailTip",bones["Tail"].rotation*Quaternion.Inverse(rest["Tail"])*Rot(4*Sin(t*3),13*Sin(t*2-1),14*Sin(2.6f*t-.8f)));
        for(int i=0;i<2;i++)
        {
            int s=i==0?1:-1;
            float ask=i==0?wave:0;
            float flick=Pow(Max(0,Cos(t*1.68f+.1f*s)),35)*Sin(t*21);
            flick+=Window(t-earAt-.06f*i,.08f,.13f,.53f)*Cos((t-earAt)*22)*1.55f;
            Joint("Ear"+i,face*Rot(12*pat,0,s*(13*flick-14*pat-11*hug)));
            float raise=42*ask+lift*35+air*34+6*hug+2*breath+2*seat+(117+7*s*Sin(t*2))*stretch-6*walkMix;
            var upper=spine*Rot(-13*ask-8*seat-s*counter*16-6*stretch,0,s*raise);
            var fore=upper*Rot(-19*ask-9*seat-walkMix*(11+4*s*Cos(cycle-.42f)),0,s*(ask*(97+11*Sin(t*14))+36*stretch));
            Arms(i,s,spine,pelvis,upper,fore,ask);
            // 落地时膝盖屈伸产生缓冲，垂腿以不同相位作前后摆动。
            float kick=Sin(t*2.75f+1.15f*s);
            float bend=impact*21*(1-seat)+air*24;
            float shin=seat*(4+23*kick)+bend+lift*(21+s*12);
            float shoe=shin-bend*(1-air)+seat*(12-5*kick)+lift*18;
            float spread=s*(4*seat+4*lift+2*air);
            Joint("Thigh"+i,pelvis*Rot(Lerp(-seat*85-bend-14*lift,thighAngle[i],walkMix),0,s*(2*seat+7*air+6*lift)));
            Joint("Shin"+i,pelvis*Rot(Lerp(shin,shinAngle[i],walkMix),0,spread));
            Joint("Shoe"+i,pelvis*Rot(Lerp(shoe,soleAngle[i],walkMix),0,spread));
        }
        root.position=pelvis*Vector3.right*(weightShift*walkMix/560f)+Vector3.down*
            (.052f*impact*(1-seat)+.013f*impact*seat+hipDrop*walkMix/560f);
    }
    System.Collections.IEnumerator Poses()
    {
        posing=true;
        lens.targetTexture=new RenderTexture(528,720,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        lens.backgroundColor=new Color(.81f,.877f,.88f,1);
        for(int i=0;i<14;i++){
            clock=1;
            seat=i==3||i==4?1:0;wave=i==5?1:0;pat=i==6?1:0;hug=i==7?1:0;
            if(i==8)stretch=1;
            if(i>=12){walking=false;walkMix=walkingYaw=bodyTurn=0;hug=i==12?1:.54f;}
            else if(i>=9)
            {
                stretch=0;
                if(i==9)WalkTo(-850*Scale);
                clock=walkStart+PivotTime+(1+(i-9)*.28f)*StepTime;
                Gait(1f/60);
                bodyTurn=walkingYaw;
            }
            root.rotation=Quaternion.identity;
            Apply();
            root.rotation=Rot(0,i==1?72:i==2?180:i==4||i==12?65:0);
            yield return null;
            Snap(lens,"view"+i);
        }
        Application.Quit();
    }
    void Snap(Camera cam,string name){
        cam.Render();RenderTexture.active=cam.targetTexture;
        var tex=new Texture2D(cam.targetTexture.width,cam.targetTexture.height,TextureFormat.RGBA32,false);
        tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
        File.WriteAllBytes(Path.Combine(Application.dataPath,"../../"+name+".png"),tex.EncodeToPNG());
        Destroy(tex);RenderTexture.active=null;
    }
}
static class Options{
 public static bool ContainsArg(this string[] argv,string name)=>System.Array.IndexOf(argv,name)>=0;
}
