using System;
using System.Linq;
namespace RTD {
sealed class FinishWave {
    // Значения в игровых секундах. Перезарядку уточняем по таймеру после отправки.
    readonly int[] learned={0,0,0,0};
    readonly int[] costs={0,-1,-1,-1};
    readonly long[] failedUntil=new long[4];
    long readingAt=-9999;
    int seconds=-1;
    public void NewWave(){
        readingAt=-9999;seconds=-1;
        Array.Clear(failedUntil,0,4);
    }
    public void Reset(){
        NewWave();
        Array.Clear(learned,0,4);
        for(int i=1;i<=3;i++)costs[i]=-1;
    }
    public void Failed(int slot,long now){failedUntil[slot]=now+1700;}
    public void Confirmed(int slot,Hud hud){
        int cd=hud.CooldownSeconds(slot);
        if(cd>0&&cd<=60)learned[slot]=cd;
    }
    public int Remaining(Hud hud,long now){
        if(now-readingAt>=380){
            int value=hud.SecondsLeft();
            if(value>=0){
                seconds=value;readingAt=now;
            }
        }
        if(seconds<0||now-readingAt>1400)return -1;
        return Math.Max(0,seconds-(int)((now-readingAt)*(hud.Fast?1.5:1)/1000));
    }
    // Учитываем время до готовности каждого слота и паузы между отправками.
    public static int Forecast(Step[] plan,int index,bool loop,int energy,int seconds,int[] costs,int[] wait,int[] cd,double rate,int pause,double blocked,bool[] automatic=null){
        if(automatic!=null&&automatic.Any(x=>x)){
            index=plan.Take(index).Count(s=>!automatic[s.Slot]);
            plan=plan.Where(s=>!automatic[s.Slot]).ToArray();
        }
        var free=wait.Select(x=>(double)x).ToArray();
        double at=blocked;
        for(int i=0;i<80&&index<plan.Length&&energy>0;i++){
            var step=plan[index];int slot=step.Slot;
            if(costs[slot]<0)return -1;
            if(energy<costs[slot])break;
            at=Math.Max(at,free[slot]);
            if(at+.35*rate>=seconds)break;
            energy-=costs[slot];
            free[slot]=at+cd[slot];
            at+=Math.Max(.45,(step.Wait==0?pause:step.Wait)/1000.0+.12)*rate;
            if(++index==plan.Length&&loop)index=0;
        }
        return energy;
    }
    public int Pick(Hud hud,Step[] plan,int index,Options o,int energy,int left,long now,double blocked,out string why,bool[] automatic){
        why="";
        if(energy<=0||plan.Length==0||left<1||left>o.FinishSeconds)return 0;
        int next=index<plan.Length?plan[index].Slot:0;
        var wait=new int[4];var cd=new int[4];var ready=new bool[4];
        int unknown=left+1;
        for(int i=1;i<=3;i++){
            int cost=hud.Price(i);
            if(cost>=0)costs[i]=cost;
            bool cooling=hud.Cooldown(i);
            bool lit=hud.Funds(i)>=.20;
            int remain=cooling?hud.CooldownSeconds(i):0;
            if(remain>0)learned[i]=Math.Max(learned[i],remain);
            cd[i]=Math.Max(1,learned[i]);
            wait[i]=!lit||failedUntil[i]>now?unknown:cooling?(remain>=1?remain:Math.Min(3,unknown)):0;
            ready[i]=lit&&!cooling&&failedUntil[i]<=now&&cost>0&&cost<=energy;
        }
        double rate=hud.Fast?1.5:1;
        int spare=Forecast(plan,index,o.Loop,energy,left,costs,wait,cd,rate,o.Interval,blocked,automatic);
        if(spare==0||spare<0&&left>3)return 0;
        int best=0,score=0,backup=0;
        for(int i=1;i<=3;i++){
            if(!ready[i]||i==next)continue;
            int value=costs[i];
            if(spare>=0&&value>spare&&next!=0&&wait[next]<left&&left>2){
                if(energy-value<spare&&(backup==0||value>costs[backup]))backup=i;
                continue;
            }
            if(value>score){score=value;best=i;}
        }
        if(best==0)best=backup;
        if(best!=0)why="осталось "+left+" с · эликсир "+energy+" · цена "+costs[best]+(spare<0?"":" · прогноз остатка "+spare);
        return best;
    }
}
}
