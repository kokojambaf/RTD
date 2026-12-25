using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace RTD {
static class Numbers {
    // Маски символов 12x16 из счётчиков на снимках игры.
    sealed class Glyph{
        public char Code;
        public double Aspect;
        public byte[] Mask;
        public Glyph(char code,double aspect,string mask){Code=code;Aspect=aspect;Mask=Convert.FromBase64String(mask);}
    }
    static readonly Glyph[] templates={
        new Glyph('0',0.76,"BgH4P8f+cOcO8P8P8P8PcPcOeOf+P8Dg"),
        new Glyph('1',0.429,"AOAfD/f/////efAfAfAfAfAfAfAfAfAO"),
        new Glyph('2',0.731,"DgP4f+f+8O8O8OAeA+D8HwPwf/////P+"),
        new Glyph('3',0.739,"BgP8f+cOcOAOB+D8A+AP8P8PeOf+P8Bg"),
        new Glyph('4',0.684,"GHPPPPPPePePePeP//////APAPAPAPAG"),
        new Glyph('5',0.652,"P8P+f+eAeAeA/8/8/+MfAPYf+//+f8Bg"),
        new Glyph('6',0.739,"AOD/D/P+PwfAeAew/+/++f8P8PcPeefg"),
        new Glyph('7',0.688,"/+//////AeAeB8D4D4HwHwHgPgOAOAEA"),
        new Glyph('8',0.667,"BwH4f+f+cPeef+P8f/8P8H8P/ff+H4Bw"),
        new Glyph('9',0.68,"BgP8f+f+8P8Pf/f/P/D/AeAeB+f4fwfA"),
        new Glyph('s',0.8,"DwP+f+f+cAeAf4P+P+H+AfYP///+f8Dg"),
        new Glyph('/',0.578,"APAPAfA+A+A8B4D4DwHgPgPAfA+A8A8A"),
        new Glyph('0',0.75,"D4P8P+f+eP8P8P8P8P8P8P8Pf+f+P8H4"),
        new Glyph('3',0.757,"H4P8f+f/ePMPB+D8B+B/8P8P+ff+P+H4"),
        new Glyph('2',0.714,"BAM4P8X84G4O4OYeA8B8H8fgf+//f/P+"),
        new Glyph('1',0.475,"AeB/H/P/////e/A/A/A/A/A/A+A/A+A+"),
        new Glyph('8',0.7,"H4P8f+/+8f+ef+P8/++f8P8P///+P8H4"),

    };
    public enum Style{Time,Slot,Energy,Warning}
    static bool Foreground(int p,Style style){
        int r=p>>16,g=p>>8&255,b=p&255;
        if(style==Style.Time)return r>172&&g>170&&b>209;
        if(style==Style.Warning)return r>200&&g<155&&b<155;
        if(style==Style.Slot)return r>170&&g>165&&b>240&&b>r+9&&Math.Abs(r-g)<12;
        return r>173&&g>119&&b>62;
    }
    static char Match(int[] marks,int label,int width,Rectangle box){
        var mask=new bool[192];
        for(int i=0;i<192;i++){
            int y=box.Top+((i/12*2+1)*box.Height)/32;
            int x=box.Left+((i%12*2+1)*box.Width)/24;
            mask[i]=marks[y*width+x]==label;
        }
        double best=1;char result='?';
        foreach(var glyph in templates){
            double loss=Math.Abs(box.Width/(double)box.Height-glyph.Aspect)*.69;
            int different=0;
            for(int i=0;i<192;i++)
                if(mask[i]!=((glyph.Mask[i/8]&(128>>(i%8)))!=0))different++;
            loss+=different/192.0;
            if(loss<best){best=loss;result=glyph.Code;}
        }
        return best<.255?result:'?';
    }
    // Отдельные компоненты не дают цифре 5 слиться с буквой s.
    public static string Read(Frame f,Rectangle box,Style style,int minH,int maxH){
        int w=box.Width,h=box.Height;
        var marks=new int[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            if(Foreground(f.Pixel(x+box.X,y+box.Y),style))marks[y*w+x]=-1;
        var queue=new int[w*h];int label=0;
        var fields=new List<KeyValuePair<int,char>>();
        for(int first=0;first<w*h;first++){
            if(marks[first]!=-1)continue;
            int start=0,end=1,l=w,r=0,t=h,b=0;
            marks[first]=++label;queue[0]=first;
            while(start<end){
                int point=queue[start++],x=point%w,y=point/w;
                l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                for(int yy=Math.Max(0,y-1);yy<=Math.Min(y+1,h-1);yy++)
                    for(int xx=Math.Max(0,x-1);xx<=Math.Min(x+1,w-1);xx++){
                        int j=yy*w+xx;
                        if(marks[j]==-1){marks[j]=label;queue[end++]=j;}
                    }
            }
            int height=b-t+1;
            if(height<minH*f.Scale||height>maxH*f.Scale||r-l<height*.23||r-l>height*1.1)continue;
            char c=Match(marks,label,w,Rectangle.FromLTRB(l,t,r+1,b+1));
            fields.Add(new KeyValuePair<int,char>(l,c));
        }
        return new string(fields.OrderBy(i=>i.Key).Select(i=>i.Value).ToArray());
    }
    public static int Seconds(string s){
        int value;
        if(s.Length<2||s.Length>3||!s.EndsWith("s")||!int.TryParse(s.Substring(0,s.Length-1),out value))return -1;
        return value>=0&&value<=90?value:-1;
    }
}
}
