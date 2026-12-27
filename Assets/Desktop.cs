using System;

using System.Runtime.InteropServices;

using System.Collections.Generic;
using static System.Math;

struct Point
{
    public int X,Y;
    public Point(int x,int y){X=x;Y=y;}
}
struct Size
{
    public int Width,Height;
    public Size(int w,int h){Width=w;Height=h;}
}
struct Rectangle
{
    public int Left,Top,Right,Bottom;
    public int Width=>Right-Left;
    public int Height=>Bottom-Top;
    public bool Contains(Point pt)=>pt.X>=Left&&pt.X<Right&&pt.Y>=Top&&pt.Y<Bottom;
    public static Rectangle Empty=>default;
    public static Rectangle FromLTRB(int l,int t,int r,int b)=>new Rectangle{Left=l,Top=t,Right=r,Bottom=b};
}
static class Desk
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int L,T,R,B;
        public Rectangle Box {get{return Rectangle.FromLTRB(L,T,R,B);}}
    }
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    public struct Blend {public byte Op,Flags,Alpha,Format;}
    [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point pt,int color,ref Blend blend,int flags);
    [DllImport("user32")] public static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32")] public static extern IntPtr WindowFromPoint(Point pt);
    [DllImport("user32")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
    [DllImport("user32")] static extern int GetWindowLongW(IntPtr h,int i);
    [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h,int n,out Rect v,int size);
    [DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")] static extern int Cloaked(IntPtr h,int n,out int v,int size);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc,IntPtr o);
    [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr h,int[] info,int usage,out IntPtr pixels,IntPtr file,int offset);
    delegate bool Visitor(IntPtr h,IntPtr data);
    [DllImport("user32")] static extern bool EnumWindows(Visitor v,IntPtr data);
    public static bool Bounds(IntPtr h,out Rectangle rect)
    {
        rect=Rectangle.Empty;
        if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||IsZoomed(h)||(GetWindowLongW(h,-20)&0x80)!=0)return false;
        int hidden;
        if(Cloaked(h,14,out hidden,4)==0&&hidden!=0)return false;
        Rect r;
        if(DwmGetWindowAttribute(h,9,out r,16)!=0&&!GetWindowRect(h,out r))return false;
        rect=r.Box;return rect.Width>=180&&rect.Height>=90;
    }
    // 按桌面 Z 序枚举，剔除被前方窗口遮住的落点。
    public static IntPtr Find(IntPtr skip,Point from,int clearance,bool nearest,out Rectangle rect)
    {
        var blockers=new List<Rectangle>();
        var target=IntPtr.Zero;
        double best=double.MaxValue;
        Rectangle found=Rectangle.Empty;
        EnumWindows((h,data)=>{
            Rectangle r;
            if(!Bounds(h,out r))return true;
            int x=nearest?Max(r.Left+56,Min(from.X,r.Right-56)):r.Left+r.Width/2;
            int y=r.Top;
            Point pt=new Point(x,y+5);
            var work=Work(pt);
            if(h!=skip&&work.Contains(pt)&&y-work.Top>=clearance&&work.Bottom-y>clearance*.52&&!blockers.Exists(b=>b.Contains(pt)))
            {
                double d=Abs(x-from.X)+Abs(y-from.Y);
                if(d<best){best=d;found=r;target=h;}
            }
            blockers.Add(r);return true;
        },IntPtr.Zero);
        rect=found;return target;
    }

    struct Info {public int size;public Rectangle monitor,work; public int flags;}
    [DllImport("user32")] static extern IntPtr MonitorFromPoint(Point p,int mode);
    [DllImport("user32")] static extern bool GetMonitorInfoW(IntPtr m,ref Info info);
    [DllImport("user32")] public static extern bool GetCursorPos(out Point p);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32",CharSet=CharSet.Unicode)] public static extern IntPtr CreateWindowExW(int ex,string cls,string title,int style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr data);
    [DllImport("user32")] public static extern bool ShowWindow(IntPtr h,int flag);
    [DllImport("user32")] public static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern bool AppendMenuW(IntPtr menu,uint f,int id,string name);
    [DllImport("user32")] static extern int TrackPopupMenu(IntPtr menu,int flags,int x,int y,int r,IntPtr hwnd,IntPtr reserved);
    [DllImport("user32")] static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
    public static Rectangle Work(Point p)
    {
        var info=new Info{size=40};
        if(!GetMonitorInfoW(MonitorFromPoint(p,2),ref info))throw new InvalidOperationException("没有可用的显示器");
        return info.work;
    }
    public static int Menu(IntPtr h,Point p,bool hop,bool stroll,bool follow)
    {
        var m=CreatePopupMenu();
        try
        {
            AppendMenuW(m,0,9,"走一段");
            AppendMenuW(m,0,10,"伸懒腰");
            AppendMenuW(m,0,8,"转一圈");
            AppendMenuW(m,stroll?8u:0u,11,"闲时散步");
            AppendMenuW(m,follow?8u:0u,12,"跟随鼠标走");
            AppendMenuW(m,0,1,"跳到另一扇窗口");
            AppendMenuW(m,0,2,"回到任务栏");
            AppendMenuW(m,hop?8u:0u,3,"闲时主动跳跃");
            AppendMenuW(m,2048,0,null);
            AppendMenuW(m,0,4,"小号");
            AppendMenuW(m,0,5,"标准");
            AppendMenuW(m,0,6,"大号");
            AppendMenuW(m,2048,0,null);
            AppendMenuW(m,0,7,"退出桌喵 DeskMeow");
            SetForegroundWindow(h);
            return TrackPopupMenu(m,258,p.X,p.Y,0,h,IntPtr.Zero);
        }
        finally{DestroyMenu(m);}
    }
}

// 静态分层窗口只显示 Unity 相机结果，透明像素由系统处理点击穿透。
sealed class Overlay:IDisposable
{
    public IntPtr Handle;
    IntPtr dc,bmp,old,bits;
    Size size;
    public byte[] pixels;
    public Overlay(int w,int h)
    {
        size=new Size(w,h);
        pixels=new byte[w*h*4];
        Handle=Desk.CreateWindowExW(0x08080088,"STATIC",UnityEngine.Application.productName,unchecked((int)0x80000100),0,0,w,h,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
        dc=Desk.CreateCompatibleDC(IntPtr.Zero);
        // Unity 的 ReadPixels 从左下角起，正高度 DIB 同样自下向上排列。
        int[] info={40,w,h,0x200001,0,0,0,0,0,0,0};
        bmp=Desk.CreateDIBSection(dc,info,0,out bits,IntPtr.Zero,0);
        if(Handle==IntPtr.Zero||bits==IntPtr.Zero)throw new InvalidOperationException("创建桌面位图失败");
        old=Desk.SelectObject(dc,bmp);
    }
    bool shown;
    public void Present(Point pos)
    {
        Marshal.Copy(pixels,0,bits,pixels.Length);
        var blend=new Desk.Blend{Alpha=255,Format=1};
        var origin=new Point();
        if(!Desk.UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref blend,2))
            throw new InvalidOperationException("桌面合成失败");
        if(!shown){Desk.ShowWindow(Handle,4);shown=true;}
    }
    public void Dispose()
    {
        if(dc!=IntPtr.Zero)
        {
            Desk.SelectObject(dc,old);
            Desk.DeleteObject(bmp);
            Desk.DeleteDC(dc);
            dc=IntPtr.Zero;
        }
        if(Handle!=IntPtr.Zero)Desk.DestroyWindow(Handle);
        Handle=IntPtr.Zero;
    }
}
