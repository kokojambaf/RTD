using System;
using System.Drawing;
using System.Linq;
namespace RTD {
class Tests {
[STAThread]
static void Main(string[] args) {
if(args.Length==1&&args[0]=="--offline"){System.Threading.Tasks.Task.Run(Checks.Run).GetAwaiter().GetResult();return;}
Game.SetProcessDpiAwarenessContext(new IntPtr(-4));
System.Windows.Forms.Application.EnableVisualStyles();
using(var form=new CardMenu(null,""))using(var bitmap=new Bitmap(form.Width,form.Height)){
form.StartPosition=System.Windows.Forms.FormStartPosition.Manual;
form.Location=new Point(-16000,-16000);
form.Show();
form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save("catalog.png");
}
using(var form=new PanelApp())using(var bitmap=new Bitmap(form.Width,form.Height)){
form.StartPosition=System.Windows.Forms.FormStartPosition.Manual;
form.Location=new Point(-16000,-16000);
form.Show();
form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save("settings.png");
}
using(var form=new Scenario("1 2 3 / 2@1500 1 3 / 3 2 1 / 1 2 / 3",350,true))using(var bitmap=new Bitmap(form.Width,form.Height)){
form.StartPosition=System.Windows.Forms.FormStartPosition.Manual;
form.Location=new Point(-16000,-16000);
form.Show();
form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save("editor.png");
}
var v=new Vision();
if(args.Length==0){System.Threading.Tasks.Task.Run(Checks.Run).GetAwaiter().GetResult();return;}
foreach(string path in args){
using(var b=new Bitmap(path)){
var f=new Frame(b);
var h=new Hud(f,v);
Console.WriteLine($"{path} {b.Size} ready={h.Ready()} battle={h.Battle()} cards={h.Cards()} 1={h.One} 1.5={h.Fast} wave={h.Wave()} energy={h.Elixir()}");
for(int i=1;i<=3;i++) Console.WriteLine($"slot {i} {h.Funds(i)} CD={h.Cooldown(i)}");
var bot=new Bot(new Options());
for(int i=0;i<3;i++){
var d=bot.Check(f,i*600);
Console.WriteLine($"{d.Title} {d.Location} {d.Hint} {d.Detail}");
if(d.Location.HasValue)bot.Sent(d,i*600);
}
}
}
}
}
}
