using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace RTD {
class Frame {
    public readonly Bitmap Image;
    public readonly int W,H;
    public readonly double Scale;
    readonly int[] pixels;
    public int Pixel(int x,int y)=>pixels[y*W+x]&0xffffff;
    public Frame(Bitmap b){
        Image=b; W=b.Width; H=b.Height;
        Scale=H/1080.0;
        var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        pixels=new int[W*H];
        try{Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{b.UnlockBits(data);}
    }
    public Point At(double x,double y)=>new Point((int)Math.Round(W*.5+(x-960)*Scale),(int)Math.Round(y*Scale));
    public Rectangle Box(int x,int y,int w,int h){
        var a=At(x,y);var b=At(x+w,y+h);
        return Rectangle.Intersect(new Rectangle(0,0,W,H),Rectangle.FromLTRB(a.X,a.Y,b.X,b.Y));
    }
    public double Ratio(Rectangle r,Func<int,int,int,bool> predicate,int step=2){
        int good=0,total=0;
        for(int y=r.Top;y<r.Bottom;y+=step)for(int x=r.Left;x<r.Right;x+=step){
            int c=pixels[y*W+x];
            if(predicate((c>>16)&255,(c>>8)&255,c&255))good++;
            total++;
        }
        return total==0?0:good/(double)total;
    }
}
}
