using UnityEngine;
using static UnityEngine.Mathf;

public partial class Maple
{
    // 以骨骼为参照的胶囊，半径沿用原画单位。手臂解算和最终发丝、衣料避让共用骨架。
    const float Unit=1f/560;
    readonly Vector4[] capA=new Vector4[11],capB=new Vector4[11];
    readonly Vector3[] palmCenter=new Vector3[2];
    static Vector3 Closest(Vector3 point,Vector3 a,Vector3 b)
    {
        Vector3 axis=b-a;
        return a+axis*Clamp01(Vector3.Dot(point-a,axis)/Max(1e-8f,axis.sqrMagnitude));
    }
    void ColliderAt(int k,Vector3 a,Vector3 b,float r)
    {
        capA[k]=new Vector4(a.x,a.y,a.z,r*Unit);
        capB[k]=b;
    }
    Vector3 At(string id,Vector3 offset)
    {
        var b=bones[id];
        return b.position+(b.rotation*Quaternion.Inverse(rest[id]))*(offset*Unit);
    }
    // 在相机渲染之前提交，预览转身或移动根节点后碰撞体仍然和蒙皮处在同一空间。
    void OnPreCull()
    {
        if(!silk)return;
        ColliderAt(0,At("Spine",new Vector3(0,97,31)),At("Spine",new Vector3(0,119,28)),68);
        ColliderAt(1,At("Head",new Vector3(0,45,7)),At("Head",new Vector3(0,99,2)),68);
        ColliderAt(2,At("Spine",new Vector3(0,60,-1)),At("Spine",new Vector3(0,165,0)),54);
        for(int i=0;i<2;i++)
        {
            int j=i*4+3;
            var elbow=bones["Fore"+i].position;
            var wrist=bones["Palm"+i].position;
            var knee=bones["Shin"+i].position;
            ColliderAt(j,bones["Upper"+i].position,Vector3.Lerp(bones["Upper"+i].position,elbow,.56f),30);
            ColliderAt(j+1,elbow,wrist,17);
            ColliderAt(j+2,bones["Thigh"+i].position,knee,40);
            ColliderAt(j+3,knee,Vector3.Lerp(knee,bones["Shoe"+i].position,.65f),28);
        }
        silk.SetVectorArray("_CapA",capA);
        silk.SetVectorArray("_CapB",capB);
        float profile=Vector3.Dot((bones["Head"].rotation*Quaternion.Inverse(rest["Head"]))*Vector3.forward,Vector3.right);
        silk.SetFloat("_Profile",profile);
    }

    // 用腕部目标及肘部弯曲方向反解护铃动作。先向外再向上，避免抄近路穿过躯干。
    void Arms(int i,int s,Quaternion spine,Quaternion pelvis,Quaternion upper,Quaternion fore,float ask)
    {
        Vector3 arm=new Vector3(s*30,-135,0),lower=new Vector3(s*37,-90,11);
        Vector3 shoulder=bones["Upper"+i].position;
        if(hug>0)
        {
            Vector3 target=new Vector3(-s*31,-45+3*Sin(clock*5),134);
            float reach=target.magnitude;
            Vector3 forward=target/reach;
            float along=(arm.sqrMagnitude-lower.sqrMagnitude+reach*reach)/(2*reach);
            Vector3 elbow=forward*along+Vector3.ProjectOnPlane(new Vector3(s,-1,.1f),forward).normalized*
                          Sqrt(Max(0,arm.sqrMagnitude-along*along));
            upper=Quaternion.Slerp(upper,spine*Quaternion.FromToRotation(arm,elbow),hug);
            fore=Quaternion.Slerp(fore,spine*Quaternion.FromToRotation(lower,target-elbow),hug);
            fore=Quaternion.AngleAxis(-20*Sin(PI*hug),spine*Vector3.right)*fore;
        }
        var palm=fore*Rot(ask*6+walkMix*5,s*(12+14*walkMix),ask*Sin(clock*14-1)*13+s*seat*9);
        var toHand=new Vector3(s*21,-31,4);
        palm=Quaternion.Slerp(palm,spine*Quaternion.FromToRotation(toHand,new Vector3(-s*.38f,.85f,-.28f)),hug);
        Vector3 waist=bones["Pelvis"].position;
        Vector3 collar=At("Spine",new Vector3(0,93,30));
        Vector3 chin=At("Head",new Vector3(0,59,16));
        // 腕部、掌心与指尖各取一个球。调整肩关节而不拉伸前臂，坐姿时依实际裙面抬升限制。
        for(int pass=0;pass<3;pass++)
        {
            Vector3 wrist=shoulder+(upper*arm+fore*lower)*Unit;
            Vector3 correction=Vector3.zero;
            for(int j=0;j<3;j++)
            {
                Vector3 p=wrist+palm*(toHand*(j*Unit));
                Vector3 local=Quaternion.Inverse(pelvis)*(p-waist)/Unit;
                float y=481-local.y;
                float skirtR=Min(164,65+Max(0,y-404)*.57f);
                float u=Clamp01((y-395)/36)*Clamp01((633-y-62*seat)/50);
                float side=Max(0,skirtR+17-Abs(local.x))*u*Clamp01(1-Pow(local.z/(skirtR+120*seat),2));
                Vector3 delta=pelvis*Vector3.right*(s*side*Unit);
                Vector3 chest=p-Closest(p,waist,collar);
                delta+=chest.normalized*Max(0,(y<347?91:74)*Unit-chest.magnitude);
                Vector3 cheek=p-chin;
                delta+=cheek.normalized*Max(0,91*Unit-cheek.magnitude);
                if(delta.sqrMagnitude>correction.sqrMagnitude)correction=delta;
            }
            if(correction.sqrMagnitude<1e-9f)break;
            Vector3 lever=wrist-shoulder;
            var adjust=Quaternion.FromToRotation(lever,lever+correction);
            upper=adjust*upper;fore=adjust*fore;palm=adjust*palm;
        }
        Joint("Upper"+i,upper);Joint("Fore"+i,fore);Joint("Palm"+i,palm);
        palmCenter[i]=bones["Palm"+i].position+palm*toHand*Unit;
        for(int f=0;f<5;f++)
        {
            string tag=i.ToString()+f;
            float curl=(7+f*2.2f+walkMix*7+lift*11+hug*16)*(1-.86f*ask-.7f*stretch);
            float spread=f==4?-9:(f-1.45f)*(2+ask*6+stretch*3);
            float ripple=ask*Sin(clock*14-.52f*f)*4;
            var digit=palm*Rot(curl*.54f+ripple,0,s*spread);
            Joint("Finger"+tag,digit);
            Joint("Tip"+tag,digit*Rot(curl*.65f+ripple*.6f));
        }
    }
}