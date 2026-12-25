using System;
using System.Drawing;
namespace RTD {
sealed class Pulse {
    readonly Frame f;
    public Point Boss,Target;
    public int Health=101,Distance;
    public Pulse(Frame frame){f=frame;}
    public bool Icon(){
        // Центр зелёного ромба умения, тёмная рамка и полоса босса.
        return f.Ratio(f.Box(1183,811,36,36),(r,g,b)=>g>194&&r<83&&b>32&&b<210,1)>.64
            &&f.Ratio(f.Box(1152,780,98,102),(r,g,b)=>g<102&&r<42&&b<59)>.32
            &&f.Ratio(f.Box(858,125,208,23),(r,g,b)=>g>115&&r<74&&b>70)>.055;
    }
    static bool Crystal(int p){
        int r=p>>16,g=p>>8&255,b=p&255;
        return r<19&&g>150&&g<239&&b>9&&b<50&&b>r;
    }
    static bool Ally(int p){
        int r=p>>16,g=p>>8&255,b=p&255;
        return r<113&&g>=162&&g>r+116&&b>=50&&b<=155&&g>b+75;
    }
    static bool Grey(int p){
        int r=p>>16,g=p>>8&255,b=p&255;
        return r>=16&&r<70&&Math.Abs(r-g)<9&&Math.Abs(g-b)<9;
    }
    static bool Black(int p)=>((p>>16)<22&&(p>>8&255)<22&&(p&255)<22);
    bool Locate(){
        int top=(int)(f.H*.18),bottom=(int)(f.H*.78),left=(int)(f.W*.06),right=f.W-left;
        int stride=f.W,threshold=Math.Max(55,(int)(140*f.Scale*f.Scale));
        // Ищем связную область кристалла над культистом, исключая интерфейс.
        var seen=new bool[f.W*f.H];
        var stack=new int[65536];
        int largest=0;
        for(int y=top;y<bottom;y+=3)for(int x=left;x<right;x+=3){
            int start=y*stride+x;
            if(seen[start]||!Crystal(f.Pixel(x,y)))continue;
            int n=1,count=0,l=x,r=x,t=y,b=y;
            long sx=0,sy=0;
            seen[start]=true;stack[0]=start;
            while(n>0){
                int pos=stack[--n],yy=pos/stride,xx=pos-yy*stride;
                count++;sx+=xx;sy+=yy;
                l=Math.Min(l,xx);r=Math.Max(r,xx);t=Math.Min(t,yy);b=Math.Max(b,yy);
                for(int dir=0;dir<4;dir++){
                    int nx=xx+(dir==0?-1:dir==1?1:0),ny=yy+(dir==2?-1:dir==3?1:0);
                    if(nx<left||nx>=right||ny<top||ny>=bottom)continue;
                    int idx=ny*stride+nx;
                    if(seen[idx]||!Crystal(f.Pixel(nx,ny)))continue;
                    seen[idx]=true;if(n<stack.Length)stack[n++]=idx;
                }
            }
            int w=r-l+1,h=b-t+1;
            if(count<threshold||count<=largest||w<10*f.Scale||h<13*f.Scale||
               w>180*f.Scale||h>215*f.Scale||h<w*.42||h>w*4||count<w*h*.16)continue;
            largest=count;Boss=new Point((int)(sx/count),(int)(sy/count));
        }
        return largest>0;
    }
    public bool Find(int hpLimit,int radius){
        if(!Icon()||!Locate())return false;
        int maxDist=(int)(radius*f.Scale);
        int start=Math.Max((int)(.17*f.H),Boss.Y-maxDist),end=Math.Min((int)(.78*f.H),Boss.Y+maxDist);
        int left=Math.Max(2,Boss.X-maxDist),right=Math.Min(f.W-2,Boss.X+maxDist);
        int minWidth=Math.Max(10,(int)(15*f.Scale)),maxWidth=(int)(108*f.Scale);
        for(int y=start;y<end;y++)for(int x=left;x<right;x++){
            if(!Ally(f.Pixel(x,y))||!Black(f.Pixel(x-1,y)))continue;
            int limit=Math.Min(f.W-1,x+maxWidth),mid=x;
            while(mid<limit&&Ally(f.Pixel(mid,y)))mid++;
            if(mid==limit)continue;
            int tail=mid;
            if(!Grey(f.Pixel(tail,y)))tail++;
            int greyStart=tail;
            while(tail<limit&&Grey(f.Pixel(tail,y)))tail++;
            int width=tail-x;
            if(width<minWidth||tail-greyStart<3||tail>=limit||!Black(f.Pixel(tail,y)))continue;
            // У полосы должны быть чёрные горизонтальные границы и цветное заполнение.
            int border=0;
            for(int j=1;j<=3;j++){
                int testX=x+(width*j)/4;
                bool above=false,below=false;
                for(int step=1;step<=Math.Max(4,(int)(8*f.Scale));step++){
                    above|=Black(f.Pixel(testX,y-step));
                    below|=Black(f.Pixel(testX,y+step));
                }
                if(above&&below)border++;
            }
            if(border<2)continue;
            int hp=(int)Math.Round(100.0*(mid-x)/width);
            int dx=x+width/2-Boss.X,dy=y-Boss.Y;
            int dist=(int)Math.Round(Math.Sqrt(dx*dx+dy*dy)/f.Scale);
            if(dist>radius||hp>hpLimit||hp>=Health)continue;
            Health=hp;Distance=dist;Target=new Point(x+width/2,y);
        }
        return Health<=hpLimit;
    }
}
}
