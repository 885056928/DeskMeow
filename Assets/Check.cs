using UnityEngine;
using System;
using System.Runtime.InteropServices;
public partial class Maple
{
    IntPtr testBox;
    int stage,support=-1,observations;
    float planted,worstSlip,worstHeight,maxHem,maxTip,walkClock;
    int firstFrame;
    float oldX,started;
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h,IntPtr order,int x,int y,int w,int hgt,int flags);
    void CheckDesktop()
    {
        if(clock>19){Debug.LogError("Test timeout stage "+stage+" frames "+frames);Application.Quit(3);return;}
        var work=Desk.Work(new Point((int)x,(int)y-1));
        if(stage==0 && frames>10)
        {
            int mx=Position.X+w/2;
            var capture=new Texture2D(w,h,TextureFormat.BGRA32,false);
            capture.LoadRawTextureData(layer.pixels);capture.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../../alpha.png"),capture.EncodeToPNG());
            Debug.Log("handle "+layer.Handle+" head "+Desk.WindowFromPoint(new Point(mx,Position.Y+(int)(235*Scale)))+" corner "+Desk.WindowFromPoint(new Point(Position.X+3,Position.Y+3)));
            if(Desk.WindowFromPoint(new Point(mx,Position.Y+(int)(235*Scale)))!=layer.Handle||
               Desk.WindowFromPoint(new Point(Position.X+3,Position.Y+3))==layer.Handle)
            {
                Debug.LogError("Hit test failed "+Position.X+" "+Position.Y);
                Application.Quit(4);return;
            }
            Debug.Log("Layer alpha hit OK");
            testBox=Desk.CreateWindowExW(8,"STATIC","DeskMeow test",0x10C00000,work.Left+170,work.Top+work.Height/2,534,195,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
            if(!Desk.Bounds(testBox,out var r))throw new Exception("Test window failed");
            x=r.Left+219;y=r.Top+109;dragging=true;
            Release(new Point((int)x,r.Top+3));
            if(host!=testBox)throw new Exception("Drop test failed");
            stage=1;
        }
        else if(stage==1 && !flying && seat>.99f)
        {
            Debug.Log("Drop and sit OK");
            oldX=x;stage=2;
            SetWindowPos(testBox,IntPtr.Zero,work.Left+250,work.Top+work.Height/2,534,195,20);
        }
        else if(stage==2 && x-oldX>77)
        {
            Debug.Log("Follow OK");
            Desk.DestroyWindow(testBox);stage=3;
        }
        else if(stage==3&&!flying&&host==IntPtr.Zero&&seat<.01f)
        {
            started=clock;greetAt=clock;stage=4;
        }
        else if(stage==4&&clock-started>.7f&&wave>.8f)
        {
            Debug.Log("Return and wave OK. Rendered "+frames+" frames in "+clock+" seconds");
            stage=5;firstFrame=frames;walkClock=Time.realtimeSinceStartup;
            WalkTo(x+Scale*800);
        }
        else if(stage==5)
        {
            float since=clock-walkStart-PivotTime;
            if(walking&&since>0&&progress>0&&progress<steps&&walkMix>.999f)
            {
                int foot=1-Mathf.FloorToInt(progress)%2;
                Vector3 ankle=bones["Shoe"+foot].position;
                float contact=x-ankle.x*Scale*560;
                if(foot!=support){support=foot;planted=contact;}
                worstSlip=Mathf.Max(worstSlip,Mathf.Abs(contact-planted));
                worstHeight=Mathf.Max(worstHeight,Mathf.Abs(ankle.y*560-84)*Scale);
                maxHem=Mathf.Max(maxHem,Mathf.Abs(panels[0].angle));
                maxTip=Mathf.Max(maxTip,Mathf.Abs(tips[0].angle));
                observations++;
            }
            if(!walking)
            {
                Debug.Log($"Gait samples={observations} slip={worstSlip:F3}px height={worstHeight:F3}px hem={maxHem:F2} tip={maxTip:F2} fps={(frames-firstFrame)/(Time.realtimeSinceStartup-walkClock):F2}");
                if(observations<20||worstSlip>1.0f||worstHeight>1.0f||maxHem<1||maxTip<.5f){Application.Quit(6);return;}
                stage=6;
                followMouse=true;
                var cursor=new Point((int)x+Mathf.RoundToInt(w*.85f),work.Bottom-30);
                if(!FollowMouse(cursor)||!walking){Debug.LogError("Follow cursor rejected");Application.Quit(7);}
            }
        }
        else if(stage==6&&!walking)
        {
            if(x<=originX){Debug.LogError("Wrong direction");Application.Quit(8);return;}
            Debug.Log("Follow cursor OK");
            comboAt=clock;stage=7;
        }
        else if(stage==7 && clock-comboAt>.65f)
        {
            // 护铃峰值时两手应在胸前，且掌心不能重叠。
            Vector3 center=At("Spine",new Vector3(0,100,30));
            float gap=Vector3.Distance(palmCenter[0],palmCenter[1])/Unit;
            float clearance=Mathf.Min(Vector3.Distance(center,palmCenter[0]),Vector3.Distance(center,palmCenter[1]))/Unit;
            Debug.Log($"Hands gap={gap:F2} chest distance={clearance:F2} hug={hug:F2}");
            if(hug<.9f||gap<26||gap>90||clearance<77){Application.Quit(9);return;}
            Debug.Log("Hand contact OK");
            stage=8;Application.Quit();
        }
    }
}
