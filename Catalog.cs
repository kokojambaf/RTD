using System;
using System.Collections.Generic;
using System.Linq;
namespace RTD {
sealed class CardInfo {
    public readonly string Name,Effect,Limit,Key;
    public readonly bool Red;
    public CardInfo(string name,string effect,string limit,bool red){
        Name=name;Effect=effect;Limit=limit;Red=red;Key=Curse.Clean(name);
    }
}
static class Catalog {
    // https://reversetd.com/endless/ и снимки реального интерфейса Endless.
    static CardInfo C(string name,string effect,string limit="∞")=>new CardInfo(name,effect,limit,false);
    static CardInfo D(string name,string effect,string limit="∞")=>new CardInfo(name,effect,limit,true);
    public static readonly CardInfo[] All={
        C("Mutation","Одна случайная башня получает 3 уровня."),
        C("Reinforced","У каждой башни на старте 2 дополнительных щита."),
        C("Wounded","Всё лечение ослабевает на 25%, включая помощь союзникам.","4"),
        C("Hesitation","Перезарядка призыва юнитов длится на 20% дольше.","5"),
        C("Sturdy","Максимальное здоровье базы и башен растёт на 20%."),
        C("Wrath","Башни и база наносят на 20% больше урона."),
        C("Sluggish","Все юниты двигаются на 25% медленнее.","2"),
        C("Undead","Каждую волну одна разрушенная башня оживает с 50% HP.","5"),
        C("Shortage","Максимальный запас энергии уменьшается на 2.","2"),
        C("Fate","Игра выдаёт случайное проклятие."),
        C("Indecisive","Игра сама выбирает последующие карты Curse.","1"),
        C("Hopeless","Игра сама выбирает последующие карты Downfall.","1"),
        D("Impatience","Дополнительное время боя сокращается на 50 секунд.","2"),
        D("Abomination","Одна случайная башня получает 6 уровней."),
        D("Bulwark","Одна случайная башня начинает с 25 щитами."),
        D("Resistance","Негативные эффекты на башнях длятся вдвое меньше.","1"),
        D("Celestial Bastion","Новая башня защищает другие башни в радиусе 25."),
        D("Heartroot","Новая башня лечит все башни на 1% каждую секунду."),
        D("Blackhole","Башня раз в 10 секунд притягивает и убивает юнита в радиусе 25."),
        D("Final Pulse","При разрушении башня убивает юнитов в радиусе 20."),
        D("Revenge","Юнит, добивший башню, погибает. На босса не действует.","1"),
        D("Overcharged","Башни и база получают +40% к урону и максимуму HP."),
        D("Shattered Recall","При гибели башни оживают 3 другие, а юниты отступают."),
        D("Inflation","Призыв каждого юнита стоит на 1 энергию больше.","2"),
        D("Energy Leak","Каждые 4 секунды теряется 1 единица энергии.","2"),
        D("Unknown Broadcast","Башня блокирует случайный слот каждого игрока на волну."),
        D("Restraint","Каждую волну блокируется случайный слот юнитов.","1"),
        D("The Watcher","Пока глаз открыт, новые юниты гибнут. Босс защищён."),
        D("Self-Repair","В начале каждой волны башни и база восстанавливают все HP.","1")
    };
    public static List<CardInfo> Ordered(string[] order,bool red){
        var group=All.Where(x=>x.Red==red).ToList();
        return (order??Array.Empty<string>()).Select(n=>group.Find(x=>x.Name==n))
            .Where(x=>x!=null).Concat(group).Distinct().ToList();
    }
    static bool Near(string a,string b){
        if(b.Length<5||Math.Abs(a.Length-b.Length)>1)return false;
        int i=0,j=0,errors=0;
        while(i<a.Length&&j<b.Length){
            if(a[i]==b[j]){i++;j++;continue;}
            if(++errors>1)return false;
            if(a.Length>=b.Length)i++;
            if(a.Length<=b.Length)j++;
        }
        return errors+a.Length-i+b.Length-j<=1;
    }
    public static CardInfo Match(string name,string description,bool red){
        string key=Curse.Clean(name),body=Curse.Clean(description);
        var group=All.Where(x=>x.Red==red);
        var exact=group.FirstOrDefault(x=>x.Key==key);
        if(exact!=null)return exact;
        var near=group.Where(x=>Near(key,x.Key)).ToArray();
        if(near.Length==1)return near[0];
        string guess=null;
        if(!red){
            if(body.Contains("maxenergy"))guess="Shortage";
            else if(body.Contains("movespeed"))guess="Sluggish";
            else if(body.Contains("randomcurse"))guess="Fate";
            else if(body.Contains("healing")||body.Contains("heatingsources"))guess="Wounded";
            else if(body.Contains("revived"))guess="Undead";
            else if(body.Contains("spawncooldown"))guess="Hesitation";
            else if(body.Contains("nocontrol"))guess=body.Contains("downfall")?"Hopeless":body.Contains("curse")?"Indecisive":null;
        }else{
            if(body.Contains("regenerate")&&body.Contains("full"))guess="Self-Repair";
            else if(body.Contains("randomtower")&&body.Contains("shield"))guess="Bulwark";
            else if(body.Contains("randomunitslot")&&!body.Contains("player"))guess="Restraint";
        }
        return group.FirstOrDefault(x=>x.Name==guess);
    }
}
}
