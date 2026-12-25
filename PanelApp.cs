using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace RTD {
sealed partial class PanelApp:Form {
    readonly Overlay overlay=new Overlay();
    readonly Color mint=Color.FromArgb(78,232,187), soft=Color.FromArgb(175,190,214), field=Color.FromArgb(34,46,66);
    readonly TextBox order=new TextBox();
    readonly CheckBox heal=new CheckBox();
    readonly CheckBox spend=new CheckBox(),retry=new CheckBox(),autoFree=new CheckBox();
    readonly NumericUpDown seconds=new NumericUpDown();
    readonly NumericUpDown healAt=new NumericUpDown(),healRadius=new NumericUpDown();
    string[] priorities;
    string rules;
    readonly NumericUpDown interval=new NumericUpDown();
    readonly CheckBox ready=new CheckBox(),speed=new CheckBox(),cards=new CheckBox(),units=new CheckBox(),loop=new CheckBox();
    readonly ListBox log=new ListBox();
    readonly CheckBox resetWave=new CheckBox();
    readonly ComboBox unknown=new ComboBox();
    Label foot;
    Options settings;
    volatile bool running;
    bool demo;
    int generation;
    [STAThread]
    static void Main(){
        Game.SetProcessDpiAwarenessContext(new IntPtr(-4));
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var mutex=new Mutex(true,@"Local\ReverseTDPanel_12",out bool first)){
            if(!first){MessageBox.Show("RTD уже открыт. F8 останавливает программу.");return;}
            Application.Run(new PanelApp());
        }
    }
    T Put<T>(T c,int x,int y,int w,int h,string t="",float size=10,bool bold=false) where T:Control{
        c.Bounds=new Rectangle(x,y,w,h);c.Text=t;
        c.ForeColor=ForeColor;c.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);
        Controls.Add(c);return c;
    }
    Label L(string t,int x,int y,int w,int h=25,float size=10,bool bold=false)=>Put(new Label(),x,y,w,h,t,size,bold);
    void Toggle(CheckBox c,string t,int x,int y,int w,bool on){
        Put(c,x,y,w,28,t);c.Checked=on;
    }
    void Btn(string t,int x,int y,int w,EventHandler click,bool primary=false){
        var b=Put(new Button(),x,y,w,41,t,10,true);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.BackColor=primary?mint:field;b.ForeColor=primary?BackColor:Color.White;b.Cursor=Cursors.Hand;b.Click+=click;
    }
    public PanelApp(){
        AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        ClientSize=new Size(572,688);Text="RTD 1.8  /  Reverse Tower Defense";
        BackColor=Color.FromArgb(16,23,37);ForeColor=Color.FromArgb(237,244,255);
        try{settings=Options.Load()??new Options();}catch{settings=new Options();Log("Ошибка чтения RTD.json. Загружены начальные значения.");}
        L("Reverse Tower Defense",21,13,350,40,18,true);
        Btn("Мой сценарий",382,12,164,(s,e)=>{
            using(var editor=new Scenario(order.Text,(int)interval.Value,loop.Checked)){
                if(editor.ShowDialog(this)!=DialogResult.OK)return;
                order.Text=editor.Order;interval.Value=editor.Interval;loop.Checked=editor.Loop;resetWave.Checked=true;
                if(SaveOptions())Log("Сценарий применён. "+order.Text);
            }
        });
        L("Юниты — клавиши 1, 2, 3. Закрой чат игры. F8 — старт и стоп.",23,58,540,26,10).ForeColor=soft;
        Toggle(ready,"Ready",24,91,100,settings.Ready);Toggle(speed,"Скорость 1.5×",139,91,142,settings.Speed);
        Toggle(cards,"Карточки",303,91,120,settings.Cards);Toggle(units,"Юниты",450,91,104,settings.Units);
        L("Слоты 1–3   /   разделитель волн «/»",22,139,344,25,11,true);
        L("Пауза, мс",379,139,165,25,11,true);
        Put(order,24,170,331,34,settings.Order,13);order.BackColor=field;order.BorderStyle=BorderStyle.FixedSingle;
        Put(interval,381,170,165,34,"",13);interval.Minimum=250;interval.Maximum=60000;interval.Increment=250;
        interval.Value=Math.Max(250,Math.Min(60000,settings.Interval));interval.BackColor=field;
        Toggle(loop,"Повторять очередь",24,209,187,settings.Loop);
        Toggle(resetWave,"Начинать заново каждую волну",223,209,325,settings.ResetWave);
        void SetReset(){
            resetWave.Enabled=!order.Text.Contains("/");
            if(!resetWave.Enabled)resetWave.Checked=true;
        }
        order.TextChanged+=(s,e)=>SetReset();SetReset();
        Toggle(heal,"Лечить · Vital Pulse",24,249,176,settings.Heal);
        void SetNumber(NumericUpDown c,int x,int value,int min,int max,int step){
            Put(c,x,250,74,28,"",11);c.Minimum=min;c.Maximum=max;c.Increment=step;
            c.Value=Math.Max(min,Math.Min(max,value));c.BackColor=field;
        }
        L("HP ≤ %",207,253,66);SetNumber(healAt,271,settings.HealAt,5,95,5);
        L("Радиус, px",367,253,103);SetNumber(healRadius,472,settings.HealRadius,60,800,20);
        L("Радиус на экране при высоте 1080 px. Подстрой его под масштаб камеры.",22,283,535,25,9).ForeColor=soft;
        priorities=settings.CardOrder;rules=settings.Rules??"";
        var first=L("",23,312,300,58,9.5f);first.ForeColor=soft;
        void Summary(){
            first.Text="Curse   ·   "+Catalog.Ordered(priorities,false)[0].Name+"\r\nDownfall   ·   "+Catalog.Ordered(priorities,true)[0].Name;
            if(!string.IsNullOrWhiteSpace(rules))first.Text+="\r\nЕсть особые правила";
        }
        Summary();
        Btn("Приоритет карт   ·   "+Catalog.All.Length,325,318,221,(s,e)=>{
            using(var menu=new CardMenu(priorities,rules)){
                if(menu.ShowDialog(this)!=DialogResult.OK)return;
                priorities=menu.Order;rules=menu.Rules;Summary();SaveOptions();
            }
        });
        L("Если все три карты неизвестны",22,387,302);
        Put(unknown,326,383,220,30);unknown.DropDownStyle=ComboBoxStyle.DropDownList;
        unknown.BackColor=field;unknown.FlatStyle=FlatStyle.Flat;
        unknown.Items.AddRange(new object[]{"Выбрать вручную","Взять левую","Взять среднюю","Взять правую"});
        unknown.SelectedIndex=Math.Max(0,Math.Min(3,settings.UnknownCard));
        Toggle(spend,"Тратить остаток за",24,422,169,settings.Spend);
        SetNumber(seconds,196,settings.FinishSeconds,2,30,1);seconds.Top=423;
        L("с до конца",276,426,93,26,9.5f);
        Toggle(retry,"Retry при поражении",370,422,197,settings.Retry);
        Toggle(autoFree,"Автоотправка за 0 эликсира",24,455,265,settings.AutoFree);
        L("Слоты 1–3, даже вне очереди",296,460,258,23,9.5f).ForeColor=soft;
        void SetSpend(){autoFree.Enabled=spend.Enabled=units.Checked;seconds.Enabled=units.Checked&&spend.Checked;}
        spend.CheckedChanged+=(s,e)=>SetSpend();units.CheckedChanged+=(s,e)=>SetSpend();SetSpend();
        Btn("F7   Проверка",24,496,160,(s,e)=>Start(true));
        Btn("F8   Старт",194,496,169,(s,e)=>Start(false),true);
        Btn("Сохранить",373,496,173,(s,e)=>SaveOptions());
        foot=L("",22,545,535,28,10,true);foot.ForeColor=mint;
        Put(log,24,576,522,96,"",9);log.IntegralHeight=false;log.BackColor=field;log.BorderStyle=BorderStyle.None;
        log.HorizontalScrollbar=true;
        Log("F7 показывает действия без кликов. F8 запускает или останавливает.");
        Log("Для остановки также можно нажать F10.");
        Shown+=(s,e)=>{
            if(!Game.RegisterHotKey(Handle,8,0x4000,119)){foot.Text="F8 занят. Закрой конфликтующую программу и перезапусти RTD.";enabled=false;}
            if(!Game.RegisterHotKey(Handle,7,0x4000,118))Log("F7 занят. Используй кнопку «Проверка».");
            if(!Game.RegisterHotKey(Handle,10,0x4000,121))Log("F10 занят. Для остановки используй F8.");
        };
        FormClosed+=(s,e)=>{running=false;generation++;foreach(int i in new[]{7,8,10})Game.UnregisterHotKey(Handle,i);overlay.Dispose();};
    }
    bool enabled=true;
    void Log(string text){
        if(log.Items.Count>300)log.Items.RemoveAt(0);
        log.Items.Add(DateTime.Now.ToString("HH:mm:ss")+"   "+text);log.TopIndex=Math.Max(0,log.Items.Count-5);
    }
    bool SaveOptions(){
        try{
            var o=new Options{Ready=ready.Checked,Speed=speed.Checked,Cards=cards.Checked,Units=units.Checked,UnknownCard=unknown.SelectedIndex,
                Spend=spend.Checked,Retry=retry.Checked,AutoFree=autoFree.Checked,FinishSeconds=(int)seconds.Value,
                Heal=heal.Checked,HealAt=(int)healAt.Value,HealRadius=(int)healRadius.Value,CardOrder=priorities,
                Order=order.Text,Interval=(int)interval.Value,Loop=loop.Checked,Rules=rules,ResetWave=resetWave.Checked};
            if(o.Units)o.Queue();
            o.Save();settings=o;foot.Text="Настройки сохранены в RTD.json";return true;
        }catch(Exception e){foot.Text=e.Message;Log(e.Message);return false;}
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&(running||Enabled)){
            int id=m.WParam.ToInt32();
            if(running)Stop("Остановлено");else if(id!=10)Start(id==7);
        }
        base.WndProc(ref m);
    }
    void Stop(string message){
        running=false;++generation;overlay.Hide();foot.Text=message;Log(message);Show();Activate();
    }
}
}
