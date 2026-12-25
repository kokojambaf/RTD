using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Globalization;
namespace RTD {
class Vision {
    readonly OcrEngine engine = OcrEngine.TryCreateFromLanguage(new Language("en-US")) ?? throw new Exception("Установите английский OCR Windows.");
    public string Read(Bitmap image, Rectangle area, int zoom=2, int threshold=0) {
        int w=area.Width*zoom+24,h=area.Height*zoom+24;
        using(var input=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(input)) {
                g.Clear(Color.Black);
                g.DrawImage(image,new Rectangle(12,12,w-24,h-24),area,GraphicsUnit.Pixel);
            }
            var data=input.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            var bytes=new byte[w*h*4];
            Marshal.Copy(data.Scan0,bytes,0,bytes.Length);
            input.UnlockBits(data);
            if(threshold>0)for(int i=0;i<bytes.Length;i+=4){
                var val=(byte)(Math.Max(Math.Max(bytes[i],bytes[i+1]),bytes[i+2])>=threshold ? 255:0);
                bytes[i]=bytes[i+1]=bytes[i+2]=val;
            }
            using(var sb=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)) {
                var result=engine.RecognizeAsync(sb).AsTask().GetAwaiter().GetResult();
                return string.Join(" | ",result.Lines.Select(l=>l.Text));
            }
        }
    }
}
}
