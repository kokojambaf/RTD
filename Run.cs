using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
namespace RTD {
sealed partial class PanelApp {
    async void Start(bool preview){
        if(!enabled || running || !SaveOptions())return;
        demo=preview;running=true;var token=++generation;
        Hide();
        try{
            var bot=new Bot(settings);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            bool Current()=>running&&generation==token;
            string last="",failure="";
            Log(demo?"Проверка без ввода":"Автоигра · юниты клавишами 1, 2, 3");
            IntPtr target=IntPtr.Zero;
            Rectangle area=default;
            while(Current()){
                if(!Game.Active(out IntPtr h,out Rectangle r)){
                    if(target!=IntPtr.Zero||timer.ElapsedMilliseconds>18000){
                        Stop(target!=IntPtr.Zero?"Пауза. Roblox потерял фокус.":"Нужно активное окно Roblox целиком на экране.");return;
                    }
                    overlay.Info(System.Windows.Forms.Screen.PrimaryScreen.WorkingArea,demo,"Перейди в окно Roblox","ожидание игры");
                    await Task.Delay(150);continue;
                }
                if(target!=IntPtr.Zero&&(target!=h || r!=area)){Stop("Окно игры изменилось. Нажми F8 для старта.");return;}
                area=r;target=h;
                var result=await Task.Run(()=>{
                    using(var image=Game.Grab(r))return bot.Check(new Frame(image),timer.ElapsedMilliseconds);
                });
                if(!Current())return;
                if(!Game.Active(out var check,out var rect)||check!=target||rect!=r){Stop("Roblox потерял фокус");return;}
                if(result.Title!=last){Log(result.Title+"  "+result.Hint+"  "+result.Detail);last=result.Title;}
                overlay.Info(r,demo,result.Title,result.Hint);
                if(result.Location.HasValue&&!demo){
                    var point=result.Location.Value;
                    string error=await Task.Run(()=>Game.Send(target,r,result,Current));
                    if(!Current())return;
                    if(error==null){
                        failure="";
                        bot.Sent(result,timer.ElapsedMilliseconds);
                        if(result.Key!=0)Log("Windows приняла нажатие "+result.Key+". Жду ответ игры.");
                        if(result.ToggleSlot!=0)Log("Нажал стрелки слота "+result.ToggleSlot+". Проверяю цвет.");
                        if(result.Kind=="retry")Log("Нажал Retry. Жду экран нового матча.");
                        if(result.Kind=="speed")Log("Дважды нажал кнопку 1.5×.");
                        if(result.Kind=="ready")Log("Клик Ready "+(r.X+point.X)+", "+(r.Y+point.Y)+". Проверяю появление волны.");
                    }else{
                        bot.Blocked(result,timer.ElapsedMilliseconds);
                        if(failure!=error)Log("Ввод пропущен. "+error);
                        failure=error;
                        overlay.Info(r,demo,error,"ввод пропущен");
                        await Task.Delay(500);
                    }
                }
                await Task.Delay(result.Delay);
            }
        }catch(Exception e){if(running&&generation==token)Stop("Ошибка: "+e.Message);}
    }
}
class Decision {
    public string Title,Hint,Detail,Kind;
    public Point? Location;
    public int Delay,Key,ToggleSlot;
    public Decision(string title,string hint="",Point? point=null,string kind="",int delay=200,string detail=""){
        Title=title;Hint=hint;Location=point;Kind=kind;Delay=delay;Detail=detail;
    }
}
}
