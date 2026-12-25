using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace RTD {
static class Game {
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Rect bounds);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref Point point);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int process);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int flags);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public int x;
        [FieldOffset(12)] public int y;
        [FieldOffset(20)] public uint mouseFlags;
        [FieldOffset(10)] public ushort scan;
        [FieldOffset(12)] public uint keyFlags;
    }
    [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count,ref Input input,int size);
    static void Push(Input i){
        if(SendInput(1,ref i,Marshal.SizeOf(typeof(Input)))!=1)
            throw new Exception("Windows отклонила ввод. Код "+Marshal.GetLastWin32Error()+". Проверь права окон.");
    }
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,int vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
    public static bool Active(out IntPtr h,out Rectangle area) {
        area=Rectangle.Empty;
        h=GetForegroundWindow();
        if(h==IntPtr.Zero || GetWindowThreadProcessId(h,out int pid)==0)return false;
        try{
            using(var p=Process.GetProcessById(pid)){
                if(!p.ProcessName.Equals("RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase))return false;
            }
        }catch(ArgumentException){return false;}
        var pt=new Point();
        if(!GetClientRect(h,out Rect r)||!ClientToScreen(h,ref pt))return false;
        area=new Rectangle(pt,new Size(r.right,r.bottom));
        return r.right>=800 && r.bottom>=450 && SystemInformation.VirtualScreen.Contains(area);
    }
    public static Bitmap Grab(Rectangle r) {
        var b=new Bitmap(r.Width,r.Height);
        try{using(var g=Graphics.FromImage(b))g.CopyFromScreen(r.Location,Point.Empty,r.Size);return b;}
        catch{b.Dispose();throw;}
    }
    internal static string ClickButton(string kind,Func<string> verify,Action<bool> button,Action<int> wait,int hold){
        int count=kind=="speed"?2:1;
        for(int i=0;i<count;i++){
            if(i>0)wait(140);
            string error=verify();
            if(error!=null)return error;
            button(true);
            try{wait(hold);}
            finally{button(false);}
        }
        return null;
    }
    public static string Send(IntPtr handle,Rectangle area,Decision action,Func<bool> running){
        Point local=action.Location.Value;
        int key=action.Key,toggleSlot=action.ToggleSlot;
        bool quick=action.Kind=="pulse";
        bool hover=quick||action.Kind=="ready"||action.Kind=="card"||action.Kind=="retry"||action.Kind=="speed";
        Point p=Point.Add(area.Location,new Size(local));
        string Check(){
            if(!running()||!Active(out var h,out var r)||h!=handle||r!=area)return "Изменилось окно игры";
            if(!area.Contains(p)||GetAncestor(WindowFromPoint(p),2)!=handle)return "Слот перекрыт другим окном";
            foreach(int k in new[]{1,2,16,17,18,49,50,51})
                if((GetAsyncKeyState(k)&32768)!=0)return "Отпусти клавиши и мышь";
            return null;
        }
        string error=Check();
        if(error!=null)return error;
        if(key>=1&&key<=3){
            var input=new Input{type=1,scan=(ushort)(key+1),keyFlags=8};
            Push(input);
            try{Thread.Sleep(105);}
            finally{input.keyFlags=10;Push(input);}
            return null;
        }
        var old=Cursor.Position;
        var screen=SystemInformation.VirtualScreen;
        if(hover){
            // Сначала перемещаем указатель в кнопку. Затем даём игре обновить наведение.
            if(!SetCursorPos(p.X-6,p.Y))return "Курсор недоступен";
            Thread.Sleep(quick?35:100);
            error=Check();
            if(error!=null)return error;
            if(Math.Abs(Cursor.Position.X-p.X)>10 || Math.Abs(Cursor.Position.Y-p.Y)>5)return "Курсор ушёл с кнопки";
            Push(new Input{mouseFlags=1,x=4});
            Thread.Sleep(quick?75:250);
        }else{
            Push(new Input{mouseFlags=0xC001,x=(int)((p.X-screen.Left+.5)*65536/screen.Width),
                y=(int)((p.Y-screen.Top+.5)*65536/screen.Height)});
            Thread.Sleep(140);
        }
        bool AtTarget()=>Math.Abs(Cursor.Position.X-p.X)<=(hover?14:3)&&Math.Abs(Cursor.Position.Y-p.Y)<=4;
        if(toggleSlot!=0){
            error=Check();
            if(error!=null)return error;
            using(var image=Grab(area)){
                var hud=new Hud(new Frame(image),null);
                if(!hud.CanEnableAuto(toggleSlot)){
                    if(AtTarget()&&GetForegroundWindow()==handle)SetCursorPos(old.X,old.Y);
                    return "Цена, кнопка или экран изменились";
                }
            }
        }
        error=ClickButton(action.Kind,
            ()=>Check()??(AtTarget()?null:"Курсор ушёл с кнопки"),
            down=>Push(new Input{mouseFlags=down?2u:4u}),Thread.Sleep,
            quick?85:action.Kind=="speed"?100:hover?160:100);
        if(error!=null)return error;
        Thread.Sleep(90);
        if((!hover||action.Kind=="speed")&&AtTarget()&&GetForegroundWindow()==handle)SetCursorPos(old.X,old.Y);
        return null;
    }
}
}
