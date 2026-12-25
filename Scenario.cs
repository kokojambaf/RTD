using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
namespace RTD {
sealed class Scenario:Form {
    readonly TextBox[] rows=new TextBox[5];
    readonly Label[] labels=new Label[5];
    readonly Color mint=Color.FromArgb(78,232,187),field=Color.FromArgb(34,46,66),soft=Color.FromArgb(175,190,214);
    readonly NumericUpDown pause=new NumericUpDown(),standard=new NumericUpDown();
    readonly CheckBox repeat=new CheckBox();
    readonly Label status;
    int selected;
    public string Order=>string.Join(" / ",rows.Select(x=>string.IsNullOrWhiteSpace(x.Text)?"-":x.Text.Trim()));
    public bool Loop=>repeat.Checked;
    public int Interval=>(int)standard.Value;
    Label Line(string t,int x,int y,int w,int h=24,float pt=10,bool bold=false){
        var l=new Label{Text=t,Bounds=new Rectangle(x,y,w,h),Font=new Font("Segoe UI",pt,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=soft};
        Controls.Add(l);return l;
    }
    void ButtonAt(string t,int x,int y,int w,Action action,bool main=false){
        var b=new Button{Bounds=new Rectangle(x,y,w,38),Text=t,FlatStyle=FlatStyle.Flat,ForeColor=main?BackColor:ForeColor,
            BackColor=main?mint:field,Cursor=Cursors.Hand,Font=new Font("Segoe UI",10,FontStyle.Bold)};
        b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{try{action();}catch(Exception ex){status.Text=ex.Message;}};
        Controls.Add(b);
    }
    void Number(NumericUpDown n,int x,int y,int min,int value){
        n.Bounds=new Rectangle(x,y,96,31);n.Maximum=60000;n.Minimum=min;n.Increment=250;
        n.Value=value;n.ForeColor=ForeColor;n.BackColor=field;Controls.Add(n);
    }
    void Fill(string order){
        var waves=order.Split('/');
        for(int i=0;i<5;i++){
            string v=waves[Math.Min(waves.Length-1,i)].Trim();
            rows[i].Text=v=="-"?"":v;
        }
    }
    void Choose(int i){
        selected=i;
        for(int j=0;j<5;j++)labels[j].ForeColor=j==i?mint:soft;
        status.Text="Выбрана волна "+(i+1)+". Кнопки юнитов добавляют шаг в конец строки.";
    }
    void Append(int slot){
        if(pause.Value>0&&pause.Value<250)throw new Exception("Пауза от 250 мс. Для общей паузы поставь 0.");
        string step=slot+(pause.Value==0?"":"@"+pause.Value);
        var box=rows[selected];
        box.Text=(box.Text.Trim().Trim('-')+" "+step).Trim();
        box.Focus();box.SelectionStart=box.TextLength;box.ScrollToCaret();
    }
    void Check(){
        if(rows.All(x=>string.IsNullOrWhiteSpace(x.Text)||x.Text.Trim()=="-"))throw new Exception("Добавь хотя бы одного юнита.");
        if(rows.Any(x=>x.Text.Contains("/")))throw new Exception("Каждая волна уже на отдельной строке. Убери знак /.");
        new Options{Order=Order}.Queue();
    }
    public sealed class FileData { public string Order;public bool Loop;public int Interval; }
    void Write(){
        Check();
        using(var d=new SaveFileDialog{Title="Сохранить сценарий",Filter="Сценарий RTD (*.rtd)|*.rtd",DefaultExt="rtd",FileName="Мой отряд.rtd",RestoreDirectory=true}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            File.WriteAllText(d.FileName,new JavaScriptSerializer().Serialize(new FileData{Order=Order,Loop=Loop,Interval=Interval}),Encoding.UTF8);
            status.Text="Сохранено — "+Path.GetFileName(d.FileName);
        }
    }
    void Read(){
        using(var d=new OpenFileDialog{Title="Открыть сценарий",Filter="Сценарий RTD (*.rtd)|*.rtd",RestoreDirectory=true}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            if(new FileInfo(d.FileName).Length>100000)throw new Exception("Слишком большой файл сценария.");
            var file=new JavaScriptSerializer().Deserialize<FileData>(File.ReadAllText(d.FileName));
            if(file==null||file.Order==null||file.Interval<250||file.Interval>60000)throw new Exception("Некорректный сценарий.");
            new Options{Order=file.Order}.Queue();
            Fill(file.Order);standard.Value=file.Interval;repeat.Checked=file.Loop;
            status.Text="Открыт сценарий — "+Path.GetFileName(d.FileName);
        }
    }
    public Scenario(string order,int interval,bool loop){
        AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size(716,606);
        StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;
        Text="RTD  /  Редактор сценария";MaximizeBox=MinimizeBox=false;
        Font=new Font("Segoe UI",11);BackColor=Color.FromArgb(16,23,37);ForeColor=Color.FromArgb(237,244,255);
        Line("Сценарий на пять волн",20,14,500,40,17,true).ForeColor=ForeColor;
        Line("Выбери строку и добавь юнитов кнопками или впиши номера слотов через пробел.",22,57,683,27);
        for(int i=0;i<5;i++){
            int n=i,y=95+i*48;
            labels[i]=Line("Волна "+(i+1),23,y+4,87,28,11,true);
            var row=rows[i]=new TextBox{Bounds=new Rectangle(118,y,574,32),Font=new Font("Segoe UI",12),
                BackColor=field,ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle};
            row.Enter+=(s,e)=>Choose(n);Controls.Add(row);
        }
        Fill(order);
        ButtonAt("1   Monolith",24,342,132,()=>Append(1));
        ButtonAt("2   Pharaoh’s Curse",164,342,176,()=>Append(2));
        ButtonAt("3   Archer",348,342,115,()=>Append(3));
        ButtonAt("Очистить",471,342,104,()=>rows[selected].Clear());
        ButtonAt("На все волны",583,342,112,()=>{var val=rows[selected].Text;foreach(var row in rows)row.Text=val;});
        Line("Пауза для шага, мс",22,406,151);Number(pause,176,402,0,0);
        Line("Общая, мс",293,406,92);Number(standard,382,402,250,interval);
        repeat.Text="Повторять очередь";repeat.Checked=loop;repeat.Bounds=new Rectangle(500,400,202,31);Controls.Add(repeat);
        Line("2@1500 означает слот 2 и паузу в 1,5 с после него. При 0 кнопки используют общую паузу.",22,448,680,27,9.5f);
        Line("Пустая строка пропускает волну. На пятой волне игра сама вызовет Cultist.",22,475,680,27,9.5f);
        status=Line("",22,509,674,27,10,true);status.ForeColor=mint;
        ButtonAt("Открыть",24,549,133,Read);
        ButtonAt("Сохранить как…",166,549,164,Write);
        ButtonAt("Отмена",410,549,115,()=>DialogResult=DialogResult.Cancel);
        ButtonAt("Применить",534,549,158,()=>{Check();DialogResult=DialogResult.OK;},true);
        Choose(0);
    }
}
}
