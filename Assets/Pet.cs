using System;
using UnityEngine;
using static UnityEngine.Mathf;
using UnityEngine.Rendering;
using System.Runtime.InteropServices;

public partial class Maple
{
    Overlay layer;
    RenderTexture color,resolved;
    IntPtr host;
    bool flying,down,left,right,autoHop=true,check;
    float x,y,targetX,targetY,relative,launch,startX,startY,startSit,downAt,lastTap=-4,nextHop=33;
    Point startPoint,offset,previous;
    int h=448,w=336;
    float Scale=>h/1142.4f;
    int Clearance=>CeilToInt(624*Scale);
    float Floor(float s)=>(1061-459*s)*Scale;
    Point Position=>new Point(RoundToInt(x-w*.5f),RoundToInt(y-Floor(seat)));
    [DllImport("user32")] static extern IntPtr GetActiveWindow();
    [DllImport("user32")] static extern IntPtr FindWindowW([MarshalAs(UnmanagedType.LPWStr)]string cls,[MarshalAs(UnmanagedType.LPWStr)]string title);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    void StartPet()
    {
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0; Application.targetFrameRate=60;
        if(Application.isEditor)return;
        check=Environment.GetCommandLineArgs().ContainsArg("-check");
        if(!check&&FindWindowW("Static",Application.productName)!=IntPtr.Zero){posing=true;Application.Quit();return;}
        var native=FindWindowW("UnityWndClass",Application.productName);
        if(native==IntPtr.Zero)native=GetActiveWindow();
        if(native!=IntPtr.Zero && GetWindowThreadProcessId(native,out int id)!=0 && id==System.Diagnostics.Process.GetCurrentProcess().Id)
            Desk.ShowWindow(native,0);
        Desk.GetCursorPos(out previous);
        var area=Desk.Work(previous);
        x=targetX=area.Right-226;y=targetY=area.Bottom;
        Resize(448);
    }
    void Resize(int height)
    {
        // 仅在切换尺寸时等待旧帧释放，回调不得持有已销毁的窗口。
        AsyncGPUReadback.WaitAllRequests();
        layer?.Dispose();
        if(color){lens.targetTexture=null;color.Release();Destroy(color);}
        h=height;w=h*3/4;
        if(resolved){resolved.Release();Destroy(resolved);}
        layer=new Overlay(w,h);
        lens.enabled=false;
        resolved=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
        color=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        lens.targetTexture=color;
    }
    void Go(IntPtr window,float tx,float ty)
    {
        walking=false;afterLanding=false;
        startX=x;startY=y;startSit=seat;launch=clock;
        host=window;targetX=tx;targetY=ty;flying=true;nextHop=clock+33;
    }
    void Ground(Point p)
    {
        var area=Desk.Work(p);
        Go(IntPtr.Zero,Clamp(p.X,area.Left+w*.39f,area.Right-w*.39f),area.Bottom);
    }
    void Perch(IntPtr window,Rectangle r,float desired)
    {
        float margin=Min(r.Width*.5f,w*.34f);
        float tx=Clamp(desired,r.Left+margin,r.Right-margin);
        relative=(tx-r.Left)/r.Width;
        Go(window,tx,r.Top);
    }
    void Hop()
    {
        var p=new Point((int)x,(int)y-3);
        IntPtr other=Desk.Find(host,p,Clearance,false,out Rectangle r);
        if(other!=IntPtr.Zero)Perch(other,r,r.Left+r.Width*.52f);
        else if(host!=IntPtr.Zero)Ground(p);
        else
        {
            var area=Desk.Work(p);
            Ground(new Point(p.X+(x>(area.Left+area.Right)/2?-w:w),p.Y));
        }
    }
    float Fly(bool sit,float workTop)
    {
        float u=Clamp01((clock-launch)/.84f),f=Ease(u);
        x=Lerp(startX,targetX,f);
        seat=startSit*(1-Ease(u/.54f))+(sit?Ease((u-.30f)/.7f):0);
        // 保持头部轨迹连续，腿伸直产生的高度差由座面坐标抵消。
        float a=startY-Floor(startSit),b=targetY-Floor(sit?1:0);
        air=Pow(Sin(PI*u),2);
        y=Lerp(a,b,f)-Clamp(Min(a,b)-workTop+37*Scale,0,h*.21f)*air+Floor(seat);
        if(u>=1){flying=false;landAt=clock;}
        return Clamp((targetX-startX)/425,-1,1)*Sin(PI*u);
    }
    void Release(Point p)
    {
        lastAction=clock;
        if(dragging)
        {
            var edge=Desk.Find(IntPtr.Zero,p,Clearance,true,out Rectangle r);
            if(edge!=IntPtr.Zero && x>=r.Left-32 && x<=r.Right+32 && r.Top>=Position.Y-38 && r.Top<=Position.Y+h+24)
                Perch(edge,r,x);
            else Ground(new Point((int)x,p.Y));
        }
        else if(!held&&doze<.22f)
        {
            if(clock-lastTap<.4f)
            {
                // 连点延长护铃停留时间，避免每次点击都把双手重置到起点。
                if(clock-comboAt>.32f)comboAt=clock-.32f*Clamp01(hug);
                greetAt=-5;
            }
            else greetAt=clock;
            lastTap=clock;
        }
        dragging=held=down=false;
    }
    void Mouse(Point p)
    {
        bool l=Desk.GetAsyncKeyState(1)<0,r=Desk.GetAsyncKeyState(2)<0;
        bool hit=Desk.WindowFromPoint(p)==layer.Handle;
        if(hit&&(p.X!=previous.X||p.Y!=previous.Y))lastAction=clock;
        if(hit&&l&&!left)
        {
            if((p.Y-Position.Y)/Scale<187)earAt=clock;
            if(walking)steps=Min(steps,Max(2,CeilToInt(progress)+1));
            stretchAt=-10;
            down=true;downAt=lastAction=clock;startPoint=p;
            offset=new Point(p.X-Position.X,p.Y-Position.Y);
        }
        if(down&&l)
        {
            if(Abs(p.X-startPoint.X)+Abs(p.Y-startPoint.Y)>(held?36:6))
            {
                walking=false;dragging=true;held=false;flying=false;host=IntPtr.Zero;lastTap=-5;
            }
            else if(!dragging&&clock-downAt>.42f)held=true;
        }
        if(!l&&down)Release(p);
        if(hit&&r&&!right&&!down)
        {
            lastAction=clock;
            switch(Desk.Menu(layer.Handle,p,autoHop,autoWalk,followMouse))
            {
                case 1:Hop();break;
                case 2:Ground(p);break;
                case 3:autoHop=!autoHop;nextHop=clock+33;break;
                case 4:Resize(320);Ground(p);break;
                case 5:Resize(448);Ground(p);break;
                case 6:Resize(640);Ground(p);break;
                case 7:Application.Quit();break;
                case 8:if(!walking&&!flying&&clock-turnAt>2.8f)turnAt=clock;break;
                case 9:Stroll();break;
                case 10:if(!walking&&!flying&&seat<.01f)stretchAt=clock;break;
                case 11:autoWalk=!autoWalk;nextWalk=clock+12;break;
                case 12:followMouse=!followMouse;break;
            }
        }
        left=l;right=r;
    }
    void Update()
    {
        if(posing)return;
        float dt=Min(.06f,Time.unscaledDeltaTime);
        clock+=dt;
        if(Application.isEditor)
        {
            Motion(dt,Sin(clock*.75f),0,0);return;
        }
        Desk.GetCursorPos(out Point p);
        if(check)CheckDesktop();else Mouse(p);
        float force=0;
        if(dragging)
        {
            seat=Follow(seat,0,10,dt);air=Follow(air,0,12,dt);
            x=p.X-offset.X+w/2;y=p.Y-offset.Y+Floor(seat);
            force=Clamp((p.X-previous.X)/Max(1,dt*1300),-1,1);
        }
        else
        {
            if(host!=IntPtr.Zero)
            {
                if(!Desk.Bounds(host,out Rectangle r)||r.Top<Desk.Work(new Point(r.Left+r.Width/2,r.Top)).Top+Clearance)
                    Ground(new Point((int)x,(int)y-3));
                else
                {
                    force=Clamp((r.Left+r.Width*relative-targetX)/Max(1,dt*1200),-1,1);
                    targetX=r.Left+r.Width*relative;targetY=r.Top;
                }
            }
            bool quiet=!check&&!down&&!walking&&!flying&&clock-turnAt>3&&clock-stretchAt>3;
            if(quiet&&afterLanding&&clock-landAt>.48f){afterLanding=false;Stroll();}
            bool chasing=quiet&&!walking&&FollowMouse(p);
            if(autoHop&&quiet&&!walking&&!chasing&&clock>nextHop&&clock-lastAction>15&&clock-lastAction<76)Hop();
            else if(autoWalk&&quiet&&!walking&&!chasing&&host==IntPtr.Zero&&clock>nextWalk&&clock-lastAction>9&&clock-lastAction<73)
            {
                Stroll();nextWalk=clock+29;
            }
            if(flying)force=Fly(host!=IntPtr.Zero,Desk.Work(new Point((int)targetX,(int)targetY-1)).Top);
            else{x=targetX;y=targetY;air=0;}
        }
        Gait(dt);
        previous=p;
        Motion(dt,Clamp((p.X-x)/300,-1,1),Clamp((p.Y-Position.Y-Scale*230)/330,-1,1),force);
    }
    int pending,frames;
    void LateUpdate()
    {
        if(posing||layer==null||pending>=4)return;
        lens.Render();
        Graphics.Blit(color,resolved);
        RenderTexture.active=null;
        // 绑定提交当帧的定位与像素，防止回读延迟让足底在跳跃中漂移。
        var pos=Position;
        pending++;
        AsyncGPUReadback.Request(resolved,0,TextureFormat.BGRA32,req=>{
            pending--;
            if(layer==null)return;
            if(req.hasError){Debug.LogError("GPU 回读失败");Application.Quit(2);return;}
            req.GetData<byte>().CopyTo(layer.pixels);
            layer.Present(pos);frames++;
        });
    }
    void OnDestroy()
    {
        layer?.Dispose();layer=null;
        if(color)color.Release();
        if(resolved)resolved.Release();
        if(silk)Destroy(silk);
    }
}
