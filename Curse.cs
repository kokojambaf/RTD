using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace RTD {
class Curse {
    public readonly int Index;
    public readonly string Name,Description;
    public readonly double Score;
    public readonly int Rank;
    public double Priority=>Score<0?Score:Rank>0?Rank:1000+Score;
    public string Label=>Score<0?"★":Rank>0?"№"+Rank:double.IsInfinity(Score)?"?":"≈"+Score.ToString("0.#");
    public static string Clean(string s)=>Regex.Replace(s.ToLowerInvariant(),@"[^a-z0-9]","");
    public Curse(int i,string title,string description,string rules,List<CardInfo> catalog=null){
        if(catalog!=null&&catalog.Count>0){
            var found=Catalog.Match(title,description,catalog[0].Red);
            if(found!=null){title=found.Name;Rank=1+catalog.IndexOf(found);}
        }
        Index=i;Name=title.Trim();Description=description;
        string text=Clean(title+" "+description);
        var order=rules.Split('\n').Select(Clean).Where(x=>x.Length>1).ToList();
        var match=order.FindIndex(x=>text.Contains(x));
        if(match>=0){Score=-10000+match;return;}
        bool Has(params string[] keywords)=>keywords.Any(x=>text.Contains(x));
        var m=Regex.Match(description,@"(\d{1,3})\s*%");
        var percent=m.Success?Math.Max(1,int.Parse(m.Groups[1].Value)):20;
        // Баллы отражают предполагаемый вред для отряда без выделенного лекаря.
        // Потеря контроля над будущими решениями хуже разового случайного эффекта.
        if(Has("indecisive","nocontroloverwhichcurses","nocontroloverwhichcurse"))Score=150;
        else if(Has("selfrepair","regeneratetofull","regainfullhealth","fullhealtheachwave"))Score=125;
        else if(Has("restraint","unitslotislocked","randomunitslot","lockedaunit"))Score=110;
        else if(Has("bulwark")||(Has("randomtower","towerstarts")&&Has("shield")))Score=22;
        else if(Clean(title)=="fate"||Has("randomcurse"))Score=85;
        else if(Has("shortage","maxenergy","maximumenergy","maxelixir","maximumelixir")){
            var loss=Regex.Match(description,@"[-−–]\s*(\d{1,2})\b");
            int amount=loss.Success?int.Parse(loss.Groups[1].Value):2;
            Score=35+15*amount;
        }
        else if(Has("wounded","healing","healingsources","heatingsources","healina"))Score=0.25*percent;
        else if(Has("undead","revived","resurrect"))Score=38+percent*.4;
        else if(Has("sluggish","movespeed","movementspeed"))Score=1.2*percent;
        else if(Has("elixir","energycost","unitcost","moreexpensive"))Score=55+percent;
        else if(Has("cooldown","deploy","spawnrate"))Score=15+percent;
        else if(Has("attackspeed","firerate","damage","attackrate","dps"))Score=10+percent*1.25;
        else if(Has("health","maxhp","hitpoints","armor","defense"))Score=10+percent;
        else if(Has("range","radius"))Score=6+.75*percent;
        else if(Has("stun","freeze","slow","poison","burn"))Score=28+percent;
        else Score=Rank>0?Rank:double.PositiveInfinity;
    }
    public static Curse[] Scan(Frame f,Vision v,string rules,string[] priorities=null){
        var catalog=Catalog.Ordered(priorities,Hud.IsDownfall(f));
        return new[]{622,960,1298}.Select((x,i)=>{
            int z=f.H<820?3:2;
            var title=v.Read(f.Image,f.Box(x-140,343,280,62),z,160);
            var body=v.Read(f.Image,f.Box(x-122,409,244,249),z,195);
            if(title.Length<3)title=v.Read(f.Image,f.Box(x-140,343,280,62),z);
            var card=new Curse(i,title,body,rules,catalog);
            if(card.Rank==0&&card.Score>=0){
                var second=v.Read(f.Image,f.Box(x-122,409,244,249),z,0);
                var alt=v.Read(f.Image,f.Box(x-140,343,280,62),z+1,180);
                var retry=new Curse(i,alt.Length>=3?alt:title,second,rules,catalog);
                if(retry.Rank>0||retry.Score<0||double.IsInfinity(card.Score))return retry;
            }
            return card;
        }).ToArray();
    }
}
}
