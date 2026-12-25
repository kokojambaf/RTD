using System;
using System.Drawing;
using System.Windows.Forms;
namespace RTD {
sealed class Overlay: Form {
    readonly Label mode, action, note;
    public Overlay(){
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        TopMost=true;
        StartPosition=FormStartPosition.Manual;
        BackColor=Color.FromArgb(17,24,39);
        ClientSize=new Size(316,100);
        Opacity=.94;
        mode=Line(10,9,9,FontStyle.Bold);
        action=Line(32,12,12,FontStyle.Bold);
        note=Line(68,9,9,FontStyle.Regular);
        note.ForeColor=Color.LightSteelBlue;
    }
    Label Line(int y,int margin,float pt,FontStyle style){
        var l=new Label{AutoEllipsis=true,Bounds=new Rectangle(margin,y,Width-2*margin,26),
          ForeColor=Color.White,Font=new Font("Segoe UI",pt,style),UseMnemonic=false};
        Controls.Add(l);return l;
    }
    protected override bool ShowWithoutActivation=>true;
    protected override CreateParams CreateParams {get {var cp=base.CreateParams;cp.ExStyle|=0x08000000|0x20|0x80000|0x80;return cp;}}
    public void Info(Rectangle game,bool demo,string title,string hint){
        Location=new Point(game.Left+10,game.Top+Math.Min(102,game.Height/5));
        mode.Text=demo?"RTD    /    ПРОВЕРКА БЕЗ КЛИКОВ":"RTD    /    АВТОИГРА";
        mode.ForeColor=demo?Color.FromArgb(255,201,88):Color.FromArgb(54,232,175);
        action.Text=title;note.Text="F8  Стоп     ·     "+hint;
        if(!Visible)Show();
    }
}
}
