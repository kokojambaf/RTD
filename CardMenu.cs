using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace RTD {
sealed class CardMenu:Form {
    readonly Color mint=Color.FromArgb(78,232,187),field=Color.FromArgb(34,46,66),soft=Color.FromArgb(170,186,211);
    readonly Color violet=Color.FromArgb(192,163,255),pink=Color.FromArgb(255,144,153);
    readonly ListBox list=new ListBox();
    readonly Button purpleTab,redTab;
    readonly TextBox rules=new TextBox();
    readonly List<CardInfo>[] groups=new List<CardInfo>[2];
    readonly Font strong=new Font("Segoe UI",10,FontStyle.Bold);
    int current;
    public string[] Order=>groups.SelectMany(g=>g).Select(x=>x.Name).ToArray();
    public string Rules=>rules.Text.Trim();
    Label Line(string title,int x,int y,int width,float size=10,bool bold=false){
        var l=new Label{Text=title,Bounds=new Rectangle(x,y,width,size>12?32:24),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?ForeColor:soft};
        Controls.Add(l);return l;
    }
    Button Btn(string name,int x,int y,int w,Action action,bool active=false){
        var b=new Button{Bounds=new Rectangle(x,y,w,35),Text=name,FlatStyle=FlatStyle.Flat,Font=strong,
            ForeColor=active?BackColor:ForeColor,BackColor=active?mint:field,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>action();Controls.Add(b);return b;
    }
    void Draw(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=list.Items.Count)return;
        var card=(CardInfo)list.Items[e.Index];
        bool chosen=(e.State&DrawItemState.Selected)!=0;
        var accent=current==0?violet:pink;
        using(var fill=new SolidBrush(chosen?Color.FromArgb(51,67,92):e.Index%2==0?field:Color.FromArgb(28,38,56)))
            e.Graphics.FillRectangle(fill,e.Bounds);
        void DrawText(string s,int x,int w,Color color,Font font){
            TextRenderer.DrawText(e.Graphics,s,font,new Rectangle(x,e.Bounds.Y,w,e.Bounds.Height),color,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }
        DrawText((e.Index+1).ToString("00"),10,37,chosen?mint:soft,strong);
        DrawText(card.Name,53,184,accent,strong);
        DrawText(card.Effect,239,546,ForeColor,list.Font);
        DrawText(card.Limit,796,40,soft,strong);
    }
    void ShowGroup(int group,int index=0){
        current=group;
        purpleTab.ForeColor=group==0?violet:soft;redTab.ForeColor=group==1?pink:soft;
        purpleTab.BackColor=group==0?Color.FromArgb(58,44,89):field;
        redTab.BackColor=group==1?Color.FromArgb(84,39,55):field;
        list.BeginUpdate();list.Items.Clear();
        foreach(var c in groups[current])list.Items.Add(c);
        list.SelectedIndex=index;list.EndUpdate();list.Focus();
    }
    void Shift(int offset){
        int i=list.SelectedIndex;if(i<0)return;
        var entries=groups[current];
        int j=Math.Max(0,Math.Min(entries.Count-1,i+offset));
        var entry=entries[i];entries.RemoveAt(i);entries.Insert(j,entry);
        ShowGroup(current,j);
    }
    public CardMenu(string[] saved,string custom){
        groups[0]=Catalog.Ordered(saved,false);groups[1]=Catalog.Ordered(saved,true);
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
        ClientSize=new Size(904,664);Text="RTD  /  Карты Endless";
        BackColor=Color.FromArgb(16,23,37);ForeColor=Color.FromArgb(237,244,255);
        Line("Приоритет карт",20,10,320,16,true);
        Line("Из трёх вариантов RTD берёт карту с наименьшим номером.",373,20,520);
        purpleTab=Btn("Curse   ·   "+groups[0].Count,22,56,143,()=>ShowGroup(0));
        redTab=Btn("Downfall   ·   "+groups[1].Count,172,56,155,()=>ShowGroup(1));
        Btn("В начало",361,56,118,()=>Shift(-100));
        Btn("↑  Выше",486,56,105,()=>Shift(-1));Btn("↓  Ниже",598,56,103,()=>Shift(1));
        Btn("В конец",708,56,88,()=>Shift(100));
        Btn("Сброс",803,56,78,()=>{groups[current]=Catalog.Ordered(null,current==1);ShowGroup(current);});
        Line("№",30,104,40);Line("Название",74,104,160);Line("Что изменится",260,104,290);Line("Лимит",808,104,80);
        list.Bounds=new Rectangle(22,130,860,340);list.ItemHeight=34;list.IntegralHeight=false;
        list.DrawMode=DrawMode.OwnerDrawFixed;list.DrawItem+=Draw;list.BorderStyle=BorderStyle.None;
        list.BackColor=field;list.Font=new Font("Segoe UI",10);
        list.DoubleClick+=(s,e)=>Shift(-100);
        list.KeyDown+=(s,e)=>{if(e.Control&&(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down)){Shift(e.KeyCode==Keys.Up?-1:1);e.SuppressKeyPress=true;}};
        Controls.Add(list);
        Line("Двойной клик поднимает карту на первое место. Лимит показывает, сколько раз её можно взять за забег.",21,480,862,9.5f);
        Line("Особые правила",20,513,218,11,true);
        Line("Названия или фразы на английском, по одной в строке. Они важнее списка.",248,516,648,9.5f);
        rules.Multiline=true;rules.ScrollBars=ScrollBars.Vertical;rules.Text=custom;
        rules.BackColor=field;rules.ForeColor=ForeColor;rules.Font=new Font("Segoe UI",10);
        rules.Bounds=new Rectangle(22,546,860,54);rules.BorderStyle=BorderStyle.FixedSingle;Controls.Add(rules);
        Line("Пустое поле оставляет порядок из списков.",20,621,508,9.5f);
        CancelButton=Btn("Отмена",593,613,124,()=>DialogResult=DialogResult.Cancel);
        Btn("Применить",725,613,157,()=>DialogResult=DialogResult.OK,true);
        ShowGroup(0);
    }
    protected override void Dispose(bool disposing){if(disposing)strong.Dispose();base.Dispose(disposing);}
}
}
