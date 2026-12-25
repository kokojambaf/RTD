using System;
using System.Drawing;
using System.Linq;
namespace RTD {
class Bot {
    readonly Options o;
    readonly Step[][] plans;
    int interval;
    readonly Vision vision=new Vision();
    readonly FinishWave finish=new FinishWave();
    readonly FreeUnits free=new FreeUnits();
    int defeatFrames;
    long retryAt=-99999,mainAt=-99999;
    bool extraPending;
    int index,wave,pending,before,attempts,seenCards;
    int readyTries;
    long pulseAt=-100000;
    int pulseTries;
    bool pulseSpent;
    bool speedClicked;
    long sent=-99999,readyAt=-99999,cardAt=-99999,readWave=-99999;
    string lastCard;
    public Bot(Options options) {
        o=options;plans=o.Units?o.Queue():new[]{new Step[0]};
    }
    void Reset(){
        index=wave=pending=attempts=0;sent=readWave=-99999;speedClicked=false;
        extraPending=false;mainAt=-99999;interval=0;finish.Reset();free.Reset();
        pulseTries=0;pulseSpent=false;pulseAt=-100000;
    }
    public void Blocked(Decision d,long now){
        if(d.ToggleSlot!=0)free.Blocked(d.ToggleSlot,now);
    }
    public void Sent(Decision d,long now){
        switch(d.Kind){
            case "ready":readyAt=now;readyTries++;Reset();break;
            case "speed":speedClicked=true;break;
            case "autoFree":free.Clicked(d.ToggleSlot,now);break;
            case "card":cardAt=now;Reset();break;
            case "unit":pending=d.Key;extraPending=false;mainAt=sent=now;attempts++;break;
            case "extra":pending=d.Key;extraPending=true;sent=now;break;
            case "retry":Reset();readyTries=defeatFrames=seenCards=0;readyAt=cardAt=-99999;retryAt=now;break;
            case "pulse":pulseAt=now;pulseTries++;break;
        }
    }
    Step[] Plan=>plans[Math.Max(0,Math.Min(wave,plans.Length)-1)];
    void Next(){
        interval=Plan[index].Wait==0?o.Interval:Plan[index].Wait;
        pending=0;attempts=0;
        if(++index==Plan.Length&&o.Loop)index=0;
    }
    public Decision Check(Frame f,long now){
        var hud=new Hud(f,vision);
        if(hud.Defeat()){
            Reset();readyTries=seenCards=0;
            if(!o.Retry)return new Decision("Поражение","Retry вручную",delay:500);
            if(now-retryAt<7000)return new Decision("Жду перезапуск","Retry уже нажат",delay:400);
            if(++defeatFrames<2)return new Decision("Проверяю поражение","ищу Retry",delay:280);
            return new Decision("Поражение · Retry","начать заново",f.At(766,1042),"retry",600);
        }
        defeatFrames=0;
        if(hud.Cards()){
            Reset();
            if(!o.Cards)return new Decision("Выбери карточку вручную");
            if(now-cardAt<2500)return new Decision("Ожидаю новый раунд");
            var list=Curse.Scan(f,vision,o.Rules,o.CardOrder);
            var best=list.OrderBy(c=>c.Priority).First();
            string info=string.Join("  /  ",list.Select(c=>c.Name+" "+c.Label));
            bool fallback=double.IsInfinity(best.Score);
            if(fallback){
                if(o.UnknownCard<1||o.UnknownCard>3||list.Any(c=>Curse.Clean(c.Name).Length<3)){
                    seenCards=0;
                    return new Decision("Неизвестные карты","выбери вручную",delay:800,detail:info);
                }
                best=list[o.UnknownCard-1];
            }
            string kind=hud.Downfall?"Downfall":"Curse";
            string key=kind+" "+best.Index+" "+fallback+" "+string.Join("/",list.Select(c=>Curse.Clean(c.Name)));
            if(key!=lastCard){seenCards=0;lastCard=key;}
            if(++seenCards<2)return new Decision("Сравниваю карточки",kind,detail:info);
            return new Decision("Карта "+(best.Index+1)+" · "+best.Name,fallback?"резервный выбор":kind,f.At(622+338*best.Index,541),"card",480,info+"   "+best.Description);
        }
        seenCards=0;
        if(hud.Ready()){
            Reset();
            if(!o.Ready)return new Decision("Ready вручную","автостарт выключен");
            if(now-readyAt<2400)return new Decision("Проверяю Ready","жду начало боя");
            int x=new[]{1046,875,960}[readyTries%3];
            return new Decision("Нажать Ready","попытка "+(readyTries+1),f.At(x,83),"ready",350);
        }
        if(readyTries>0){
            if(hud.Battle()){
                readyTries=0;
                return new Decision("Ready принят","бой начался",delay:100);
            }
            if(now-readyAt<4000)return new Decision("Проверяю Ready","жду начало боя");
            readyTries=0;
        }
        bool overtime=hud.Overtime();
        if(!overtime&&!hud.Battle())return now-retryAt<30000?new Decision("Жду новый матч","после Retry",delay:300):new Decision("Жду экран матча","Ready, бой или карты",delay:300);
        if(o.Heal){
            var pulse=new Pulse(f);
            long elapsed=now-pulseAt;
            if(pulseTries>0&&!pulseSpent&&elapsed>=300&&!pulse.Icon()){
                pulseSpent=true;
                return new Decision("Vital Pulse · перезарядка","кнопка погасла",delay:85);
            }
            if(elapsed>=(hud.Fast?38500:58000)){pulseTries=0;pulseSpent=false;}
            if(!pulseSpent&&pulseTries<2&&elapsed>2400&&pulse.Find(o.HealAt,o.HealRadius))
                return new Decision("Vital Pulse · HP "+pulse.Health+"%","рядом с боссом",f.At(1201,832),"pulse",180,
                    "Союзник "+pulse.Target+" · босс "+pulse.Boss+" · расстояние "+pulse.Distance+" px");
        }
        if(overtime)return new Decision("Overtime · жду итог",o.Heal?"слежу за HP":"волны закончились",delay:o.Heal?160:450);
        if(o.Speed&&!speedClicked&&hud.One&&!hud.Fast)
            return new Decision("Скорость 1.5×","два клика",f.At(1273,54),"speed",300);
        if(!o.Units)return new Decision("Бой · юниты вручную",hud.Fast?"скорость 1.5×":"скорость 1×");
        if(now-readWave>=450||wave==0||o.Spend&&now-readWave>=200&&finish.Remaining(hud,now)<=2){
            int n=hud.Wave();readWave=now;
            if(n==0){readWave=-99999;return new Decision("Читаю номер волны");}
            if(wave!=n){
                finish.NewWave();free.NewWave();
                if(n<wave||o.ResetWave||plans.Length>1){index=pending=attempts=0;sent=mainAt=-99999;extraPending=false;}
                else if(extraPending){pending=0;extraPending=false;}
                wave=n;
            }
        }
        if(wave==0)return new Decision("Читаю номер волны");
        string hint="волна "+wave+"/5";
        int left=o.Spend?finish.Remaining(hud,now):-1;
        if(left>=0)hint+=" · "+left+" с";
        if(pending!=0){
            bool used=hud.Cooldown(pending)||hud.Funds(pending)<.11;
            if(!used&&before>0){
                int energy=hud.Elixir();used=energy>=0&&energy<before;
            }
            if(used){
                int ok=pending;
                if(o.Spend)finish.Confirmed(ok,hud);
                if(extraPending){
                    extraPending=false;pending=0;
                    return new Decision("Слот "+ok+" · дополнительно",hint,delay:85);
                }
                Next();
                return new Decision("Слот "+ok+" · отправлен",hint,delay:100);
            }
            if(now-sent<(left>0&&left<=4?650:1400))return new Decision("Проверяю слот "+pending,hint);
            if(extraPending){finish.Failed(pending,now);extraPending=false;pending=0;}
            else if(attempts>=3&&now-sent<3500)return new Decision("Нет ответа на "+pending,"повтор через паузу");
            if(attempts>=3)attempts=0;
            pending=0;
        }
        if(o.AutoFree&&Plan.Length>0){
            var change=free.Check(f,hud,now);
            if(change!=null)return change;
            // Игровая автоотправка работает и во время пауз сценария.
            // Не ждём перезарядки такого слота и не дублируем его клавишей.
            for(int n=0;n<Plan.Length&&index<Plan.Length&&free.Active[Plan[index].Slot];n++){
                attempts=0;
                if(++index==Plan.Length&&o.Loop)index=0;
            }
        }
        int slot=index<Plan.Length&&!free.Active[Plan[index].Slot]?Plan[index].Slot:0;
        long pauseLeft=Math.Max(0,interval-(now-mainAt));
        if(o.Spend&&left>0&&left<=o.FinishSeconds&&Plan.Length>0&&now-sent>=300&&
           (slot==0||pauseLeft>0||hud.Cooldown(slot)||hud.Funds(slot)<.20)){
            int energy=hud.Elixir();
            int bonus=finish.Pick(hud,Plan,index,o,energy,left,now,pauseLeft/1000.0*(hud.Fast?1.5:1),out var why,free.Active);
            if(bonus>0){
                before=energy;
                return new Decision("Остаток · слот "+bonus,hint,f.At(Hud.X(bonus),975),"extra",140,why){Key=bonus};
            }
        }
        if(slot==0)return new Decision("Очередь выполнена",hint);
        if(pauseLeft>0)return new Decision("Пауза перед слотом "+slot,hint);
        if(hud.Cooldown(slot))return new Decision("Слот "+slot+" · перезарядка",hint);
        if(hud.Funds(slot)<.20)return new Decision("Слот "+slot+" · жду эликсир",hint);
        before=hud.Elixir();
        string extra=before<0?"":" · эликсир "+before;
        return new Decision("Нажать цифру "+slot,hint+extra,f.At(Hud.X(slot),975),"unit",165,"попытка "+(attempts+1)){Key=slot};
    }
}
}
