using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace RTD {
public struct Step {
    public int Slot,Wait;
    public static Step Parse(string value){
        string[] fields=value.Split('@');
        int delay=0;
        if(fields.Length>2||fields[0].Length!=1||fields[0][0]<'1'||fields[0][0]>'3'||
            (fields.Length==2&&(!int.TryParse(fields[1],out delay)||delay<250||delay>60000)))
            throw new Exception("Пример шага — 2 или 2@1500. Пауза от 250 до 60 000 мс.");
        return new Step{Slot=int.Parse(fields[0]),Wait=delay};
    }
}
public class Options {
    public string Order="1 2 3 2 3 2";
    public int Interval=350;
    public bool ResetWave=true;
    public bool Loop=true;
    public bool Ready=true, Speed=true, Units=true, Cards=true;
    public string Rules="";
    public int UnknownCard=0;
    public string[] CardOrder=Array.Empty<string>();
    public bool Heal=true;
    public bool Spend=true,Retry=true,AutoFree=true;
    public int FinishSeconds=12;
    public int HealAt=40,HealRadius=320;
    public static string FileName=>Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"RTD.json");
    public Step[][] Queue(){
        var waves=Order.Split('/');
        if(waves.Length>5)throw new Exception("В раунде до пяти волн. Разделитель волн — /.");
        return waves.Select(w=>{
            if(w.Trim()=="-")return new Step[0];
            var values=w.Split(new[]{' ',',',';','\t'},StringSplitOptions.RemoveEmptyEntries);
            if(values.Length==0 || values.Length>300)
                throw new Exception("От 1 до 300 шагов в волне. Для пропуска поставь прочерк.");
            return values.Select(Step.Parse).ToArray();
        }).ToArray();
    }
    public static Options Load(){
        return File.Exists(FileName) ? new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(FileName)) : new Options();
    }
    public void Save(){
        var tmp=FileName+".tmp";
        File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this),Encoding.UTF8);
        if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
    }
}
}
