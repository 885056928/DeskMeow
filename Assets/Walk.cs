using UnityEngine;
using static UnityEngine.Mathf;

public partial class Maple
{
    const float StepTime=.505f, PivotTime=.56f;
    float walkStart,originX,stride,direction,progress,travel,walkMix,walkingYaw;
    float weightShift,hipDrop,cycle,nextWalk=10,stretchAt=-12,stretch;
    int steps;
    bool walking,autoWalk=true,followMouse,afterLanding;
    float nextFollow;
    readonly float[] thighAngle=new float[2],shinAngle=new float[2],soleAngle=new float[2];

    // 用整数步完成一段路。第一步从并脚起步，最后一步收脚到同一位置。
    void WalkTo(float destination)
    {
        if(walking||flying||seat>.01f||dragging||clock-turnAt<2.8f)return;
        float length=Abs(destination-x)/Scale;
        if(length<110)return;
        direction=Sign(destination-x);
        steps=Max(2,RoundToInt(length/164)+1);
        stride=length/(steps-1);
        progress=0;
        originX=x;
        walkStart=clock;
        walking=true;
        stretchAt=-10;
    }
    // 仅在任务栏附近追随，留下半个身位，避免停下时覆盖光标。
    bool FollowMouse(Point p)
    {
        if(!followMouse||clock<nextFollow||host!=System.IntPtr.Zero)return false;
        var work=Desk.Work(new Point((int)x,(int)y-4));
        if(p.X<work.Left||p.X>work.Right||p.Y<work.Bottom-h*.75f||p.Y>work.Bottom+80)return false;
        if(Abs(p.X-x)>w*.68f)
        {
            float end=Clamp(p.X-Sign(p.X-x)*w*.34f,work.Left+w*.4f,work.Right-w*.4f);
            WalkTo(MoveTowards(x,end,Scale*1460));
            nextFollow=clock+1;
            lastAction=clock;
        }
        return true;
    }
    void Stroll()
    {
        if(host!=System.IntPtr.Zero){Ground(new Point((int)x,(int)y-1));afterLanding=true;return;}
        var work=Desk.Work(new Point((int)x,(int)y-4));
        float dir=x>(work.Left+work.Right)*.5f?-1:1;
        WalkTo(Clamp(x+dir*Scale*980,work.Left+w*.44f,work.Right-w*.44f));
    }
    // 行程用分段匀加速曲线，足底落地到下次离地期间保持其世界坐标不变。
    void Gait(float dt)
    {
        float age=clock-walkStart;
        float elapsed=age-PivotTime;
        float end=steps*StepTime;
        if(walking&&elapsed>=end+PivotTime)walking=false;
        float turn=walking?Ease(age/PivotTime)*Ease((end+PivotTime-elapsed)/PivotTime):0;
        walkingYaw=walking?-90*direction*turn:Follow(walkingYaw,0,12,dt);
        if(!walking)
        {
            walkMix=Follow(walkMix,0,18,dt);
            if(walkMix<.001f)walkMix=0;
            return;
        }
        progress=Clamp(elapsed/StepTime,0,steps);
        travel=progress<1?.5f*progress*progress:
               progress>steps-1?steps-1-.5f*Pow(steps-progress,2):progress-.5f;
        targetX=x=originX+direction*stride*Scale*travel;
        walkMix=Ease((elapsed+.25f)/.25f)*Ease((end+.25f-elapsed)/.25f);
        cycle=PI*progress;
        float pace=SmoothStep(0,1,Clamp01(Min(progress,steps-progress)));
        hipDrop=4+12*Cos(cycle)*Cos(cycle)*pace;
        weightShift=-Sin(cycle)*9;
        int moving=Min(steps-1,FloorToInt(progress));
        float f=progress-moving;
        for(int i=0;i<2;i++)
        {
            bool swing=moving%2==i;
            float z=swing?Lerp(Max(0,moving-1),Min(steps-1,moving+1),Ease(f)):moving;
            // 摆动前段先收小腿，后段放慢落脚，让脚跟先回到桌面。
            float arc=Sin(PI*f);
            float liftPx=swing?(23+.062f*stride)*arc*arc*(1+.22f*Cos(PI*f)):0;
            float ahead=(z-travel)*stride;
            // 原画单位下髋到膝 214、膝到踝 205。由脚踝目标反解大腿和小腿角度。
            const float upper=214,lower=205;
            float drop=upper+lower-hipDrop-liftPx;
            float dist=Min(upper+lower,Sqrt(ahead*ahead+drop*drop));
            float aim=-Atan2(ahead,drop);
            float a=Acos(Clamp((upper*upper+dist*dist-lower*lower)/(2*upper*dist),-1,1));
            float b=Acos(Clamp((lower*lower+dist*dist-upper*upper)/(2*lower*dist),-1,1));
            thighAngle[i]=(aim-a)*Rad2Deg;
            shinAngle[i]=(aim+b)*Rad2Deg;
            soleAngle[i]=swing?arc*arc*(5+23*Cos(PI*f)):0;
        }
    }
}
