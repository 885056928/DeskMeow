using UnityEngine;
using static UnityEngine.Mathf;

public partial class Maple
{
    // 每个通道记录自己的角速度。以小步长积分，显示帧率变化时保持相近的振幅和衰减时间。
    struct Spring
    {
        public float angle;
        float speed;
        public float Advance(float target,float rate,float damping,float dt,float limit)
        {
            for(float remain=dt;remain>0;remain-=1f/120)
            {
                float step=Min(1f/120,remain);
                speed+=step*(rate*rate*(target-angle)-2*damping*rate*speed);
                angle+=speed*step;
                if(Abs(angle)>limit){angle=Sign(angle)*limit;speed*=.15f;}
            }
            return angle;
        }
    }
    Spring fringe,nape,backTip,skirtSwing;
    readonly Spring[] locks=new Spring[2],ends=new Spring[2],curls=new Spring[2],tips=new Spring[2];
    readonly Spring[] panels=new Spring[12];
    readonly float[] restPanel=new float[12];
    float previousTurn,previousDrop,trail;
    void Dynamics(float dt)
    {
        float angular=DeltaAngle(previousTurn,bodyTurn);
        float drop=air-.35f*impact-.3f*seat;
        float delta=Clamp((drop-previousDrop)/Max(dt,.001f),-5,5);
        previousDrop=drop;previousTurn=bodyTurn;
        float turn=Clamp(angular/Max(.001f,dt),-220,220);
        float side=-lean*12-turn*.036f+walkMix*Sin(cycle)*2.7f;
        float bounce=walkMix*Cos(2*cycle-.6f);
        float wind=walkMix*5+air*6+delta*1.5f;
        fringe.Advance(.38f*side-2*head,21,.55f,dt,6);
        nape.Advance(side,15,.63f,dt,13);
        backTip.Advance(nape.angle*.86f,10,.47f,dt,11);
        trail=Follow(trail,wind,9,dt);
        for(int i=0;i<2;i++)
        {
            float s=i==0?1:-1;
            float drive=side+s*(1.25f*Sin(clock*2.2f)+.83f*bounce+delta);
            locks[i].Advance(drive*.48f,18+i,.57f,dt,7);
            ends[i].Advance(locks[i].angle*.8f+s*(delta-.6f*bounce),13+i,.42f,dt,10);
            curls[i].Advance(drive*.71f,14+i,.55f,dt,11);
            tips[i].Advance(curls[i].angle*.77f+s*(delta*1.45f-bounce),11+i,.44f,dt,12);
        }
        skirtSwing.Advance(-turn*.044f,12,.59f,dt,9);
        // 先用上一帧的相邻角约束布料，避免顺序更新造成单向传播。坐下时让位给座面形态键。
        for(int i=0;i<12;i++)restPanel[i]=panels[i].angle;
        for(int i=0;i<12;i++)
        {
            float a=i*PI/6,front=Cos(a),left=-Sin(a);
            float sweep=left*lean*6-front*walkMix*2;
            float leg=Lerp(thighAngle[1],thighAngle[0],Clamp01(.5f+left));
            float clearance=Max(0,-leg*front)*.42f*walkMix;
            float spread=air*7+lift*4+impact*3+delta*1.3f+Abs(turn)*.026f;
            float ripple=(bounce*1.9f+Sin(a*3-clock*3)*(.4f+air+lift));
            float adjacent=.5f*(restPanel[(i+11)%12]+restPanel[(i+1)%12]);
            float goal=Max(-3,spread+sweep+ripple+clearance);
            panels[i].Advance(.76f*goal+.24f*adjacent,16+Sin(a)*2,.53f,dt,15);
        }
    }
    void Secondary(Quaternion pelvis,Quaternion spine,Quaternion face)
    {
        Joint("Fringe",face*Rot(-1-.32f*trail,0,fringe.angle));
        var back=Quaternion.Slerp(face,spine,.68f)*Rot(.6f*trail,0,nape.angle);
        Joint("Nape",back);
        Joint("NapeEnd",back*Rot(.52f*trail,0,backTip.angle));
        for(int i=0;i<2;i++)
        {
            var front=face*Rot(-1-.43f*trail,0,locks[i].angle);
            Joint("Lock"+i,front);
            Joint("Ringlet"+i,front*Rot(-2-.5f*trail,0,ends[i].angle));
            var curl=Quaternion.Slerp(face,spine,.75f)*Rot(.55f*trail,0,curls[i].angle);
            Joint("Curl"+i,curl);
            Joint("CurlEnd"+i,curl*Rot(.74f*trail,0,tips[i].angle));
        }
        for(int i=0;i<12;i++)
        {
            float a=i*PI/6;
            float free=1-seat;
            Vector3 tangent=new Vector3(-Cos(a),0,-Sin(a));
            Joint("Hem"+i,pelvis*Rot(0,free*skirtSwing.angle)*Quaternion.AngleAxis(free*panels[i].angle,tangent));
        }
    }
}