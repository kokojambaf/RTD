using System;
namespace RTD {
enum AutoButton { Unknown, Off, On }
sealed class FreeUnits {
    // У каждой карточки свой переключатель. Смена волны сама по себе не означает,
    // что игра сбросила его состояние.
    public readonly bool[] Active=new bool[4];
    readonly int[] samples=new int[4], attempts=new int[4];
    readonly long[] sent=new long[4];
    readonly long[] blockedUntil=new long[4];
    long lastFrame=-9999;
    public void Reset(){
        Array.Clear(Active,0,4);
        Array.Clear(blockedUntil,0,4);
        NewWave();
    }
    public void NewWave(){
        Array.Clear(attempts,0,4);
        Array.Clear(samples,0,4);
        lastFrame=-9999;
    }
    public void Blocked(int slot,long now){
        blockedUntil[slot]=now+3000;samples[slot]=0;
    }
    public void Clicked(int slot,long now){
        sent[slot]=now;attempts[slot]++;samples[slot]=0;
    }
    public Decision Check(Frame f,Hud hud,long now){
        if(now-lastFrame>1200)Array.Clear(samples,0,4);
        lastFrame=now;
        int click=0,waiting=0,confirmed=0;
        for(int i=1;i<=3;i++){
            int cost=hud.Price(i);
            AutoButton state=cost==0?hud.AutoState(i):AutoButton.Unknown;
            Active[i]=state==AutoButton.On;
            if(Active[i]&&attempts[i]>0)confirmed=i;
            if(Active[i]||cost>0)attempts[i]=0;
            if(state!=AutoButton.Off||attempts[i]>=2||now<blockedUntil[i]||
               (attempts[i]>0&&now-sent[i]<3000)){
                samples[i]=0;continue;
            }
            if(samples[i]<2)samples[i]++;
            if(samples[i]>=2&&click==0)click=i;
            else if(samples[i]==1)waiting=i;
        }
        if(click!=0)return new Decision("Автоотправка · слот "+click,"0 эликсира · серые стрелки",
            f.At(Hud.X(click)+62,1044),"autoFree",220){ToggleSlot=click};
        if(confirmed!=0)return new Decision("Автоотправка включена · "+confirmed,"зелёные стрелки",delay:65);
        if(waiting!=0)return new Decision("Проверяю цену 0 · "+waiting,"автоотправка",delay:110);
        return null;
    }
}
}
