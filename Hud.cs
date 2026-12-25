using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace RTD {
class Hud {
    readonly Frame f;
    readonly Vision vision;
    public Hud(Frame frame,Vision v){ f=frame;vision=v; }
    static bool Green(int r,int g,int b)=>g>213&&r<110&&b<152;
    static bool Selected(int r,int g,int b)=>g>135&&g-r>55&&g-b>35;
    static bool White(int r,int g,int b)=>r>187&&g>181&&b>185;
    static bool Purple(int r,int g,int b)=>b>143&&g<82&&r>48&&b>r*1.1;
    static bool Red(int r,int g,int b)=>r>162&&g<80&&b<90;
    static bool Pink(int r,int g,int b)=>r>195&&g>94&&b>95&&r-g>20;
    static bool Dark(int r,int g,int b)=>r<55&&g<48&&b<78;
    static bool Orange(int r,int g,int b)=>r>184&&g>65&&g<229&&b<62;
    static bool Timer(int r,int g,int b)=>b>235&&r>168&&g>170&&b-r>=13&&Math.Abs(g-r)<13;
    static bool Outline(int r,int g,int b)=>r>=24&&r<=66&&g>=25&&g<=68&&Math.Abs(r-g)<10&&b>r+19&&b<120;
    public static int X(int slot)=>714+163*(slot-1);
    public bool Defeat(){
        // Розовая надпись DEFEAT, белые награды и отдельная зелёная кнопка слева.
        if(f.Ratio(f.Box(805,120,310,82),(r,g,b)=>r>183&&g<75&&b>41&&b<195)<.18||
           f.Ratio(f.Box(850,285,220,44),White)<.08||
           f.Ratio(f.Box(710,1026,110,33),Green)<.08||
           f.Ratio(f.Box(676,1015,178,54),Dark)<.45)return false;
        bool Is(int x,int y,int w,int h,string text){
            var box=f.Box(x,y,w,h);
            return Curse.Clean(vision.Read(f.Image,box,2))==text||
                Curse.Clean(vision.Read(f.Image,box,2,190))==text;
        }
        return Is(805,120,310,82,"defeat")&&Is(676,1015,178,54,"retry");
    }
    public string ClockText()=>Numbers.Read(f,f.Box(916,82,88,31),Numbers.Style.Time,11,26);
    public int SecondsLeft(){
        int n=Numbers.Seconds(ClockText());
        return n>=0?n:Numbers.Seconds(Numbers.Read(f,f.Box(916,82,88,31),Numbers.Style.Warning,11,26));
    }
    public int CooldownSeconds(int slot)=>Numbers.Seconds(Numbers.Read(f,f.Box(X(slot)-33,963,66,34),Numbers.Style.Slot,13,30));
    public int Price(int slot){
        var s=Numbers.Read(f,f.Box(X(slot)-12,1037,24,24),Numbers.Style.Energy,12,22);
        return s.Length==1&&s[0]>='0'&&s[0]<='9'?s[0]-'0':-1;
    }
    public bool CanEnableAuto(int slot)=>slot>=1&&slot<=3&&Battle()&&!Overtime()&&Price(slot)==0&&AutoState(slot)==AutoButton.Off;
    public AutoButton AutoState(int slot){
        // Серые стрелки на сине-фиолетовой кнопке. Не трактуем исчезновение
        // зелёного как доказательство, что кнопку можно нажать.
        int x=X(slot)+62;
        var face=f.Box(x-12,1034,24,20);
        double green=f.Ratio(face,(r,g,b)=>g>110&&g-r>32&&g-b>18,1);
        if(green>.055)return AutoButton.On;
        if(green>.01)return AutoButton.Unknown;
        double gray=f.Ratio(face,(r,g,b)=>r>105&&Math.Abs(r-g)<12&&b>r+12&&b>129,1);
        double background=f.Ratio(face,(r,g,b)=>r>36&&r<101&&g>3&&g<102&&b>81&&b<126&&b>r+9&&r>=g-5,1);
        return gray>.115&&gray<.42&&background>.48?AutoButton.Off:AutoButton.Unknown;
    }
    public static bool IsDownfall(Frame f)=>f.Ratio(f.Box(995,215,177,48),Red)>.09;
    public bool Downfall=>IsDownfall(f);
    public bool Cards(){
        if(f.Ratio(f.Box(774,217,218,44),White)<.105)return false;
        bool red=Downfall;
        if(!red&&f.Ratio(f.Box(1025,215,120,45),Purple)<.09)return false;
        return new[]{622,960,1298}.All(x=>f.Ratio(f.Box(x-112,420,224,220),Dark)>.61&&
            f.Ratio(f.Box(x-135,350,270,54),(r,g,b)=>White(r,g,b)||(red&&Pink(r,g,b)))>.022);
    }
    public bool Ready(){
        if(f.Ratio(f.Box(804,59,88,45),Green)<.7||f.Ratio(f.Box(1027,59,88,45),Green)<.7||
            f.Ratio(f.Box(803,21,313,22),White)<.055)return false;
        string label=vision.Read(f.Image,f.Box(849,54,220,58),2,160);
        return Curse.Clean(label)=="ready"||Curse.Clean(vision.Read(f.Image,f.Box(849,54,220,58),2))=="ready";
    }
    public bool One=>f.Ratio(f.Box(1184,29,50,50),Selected)>.30;
    public bool Fast=>f.Ratio(f.Box(1249,29,50,50),Selected)>.30;
    public bool Overtime()=> (One||Fast)&&f.Ratio(f.Box(865,46,190,39),(r,g,b)=>r>205&&g<155&&b<155&&r-g>85)>.10
        &&f.Ratio(f.Box(928,83,64,27),(r,g,b)=>r>205&&g<155&&b<155&&r-g>85)>.06;
    public bool Battle()=> (One||Fast)&&f.Ratio(f.Box(1247,34,52,40),White)>.055&&
        f.Ratio(f.Box(883,46,154,33),White)>.12&&
        new[]{714,877,1040}.Count(x=>f.Ratio(f.Box(x-29,891,58,22),(r,g,b)=>b>140&&b-r>75&&g>67)>.04)>=2;
    public double Funds(int slot)=>f.Ratio(f.Box(X(slot)-18,1031,36,36),Orange,1);
    public bool Cooldown(int slot){
        var box=f.Box(X(slot)-22,963,44,34);
        return f.Ratio(box,Timer,1)>.067&&f.Ratio(box,Outline,1)>.065;
    }
    public int Wave(){
        foreach(int z in new[]{2,3}){
            string txt=vision.Read(f.Image,f.Box(877,44,165,40),z,195);
            var m=Regex.Match(txt,@"([1-5Il])\s*/\s*[5Ss]");
            if(m.Success)return int.TryParse(m.Groups[1].Value,out int n)?n:1;
        }
        return 0;
    }
    public int Elixir(){
        // Положение шара относительно левого края сохраняется при смене формата окна.
        var box=new System.Drawing.Rectangle((int)Math.Round(82*f.Scale),(int)Math.Round(857*f.Scale),(int)Math.Round(166*f.Scale),(int)Math.Round(110*f.Scale));
        if(box.Right>f.W)return -1;
        var s=Numbers.Read(f,box,Numbers.Style.Energy,31,53).Split('/');
        if(s.Length==2&&int.TryParse(s[0],out int amount)&&int.TryParse(s[1],out int max)&&amount<=max&&max<=99)return amount;
        string txt=vision.Read(f.Image,box,2);
        var m=Regex.Match(txt,@"(\d{1,2})\s*/\s*\d+");
        return m.Success?int.Parse(m.Groups[1].Value):-1;
    }
}
}
