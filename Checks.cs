using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
namespace RTD {
static class Checks {
    static void Expect(bool valid,string label){
        if(!valid)throw new Exception("FAIL "+label);Console.WriteLine("OK "+label);
    }
    static void SimulateCost(Graphics g,int x){
        g.FillEllipse(Brushes.Orange,x-18,1031,36,36);
    }
    public static void Run(){
        CheckFreeUnits();
        CheckFinishWave();
        Expect(Catalog.All.Length==29&&Catalog.All.Select(x=>x.Key).Distinct().Count()==29,"catalog 29");
        var oldSettings=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Options>("{\"Order\":\"1 2 2\"}");
        Expect(oldSettings.Heal&&oldSettings.HealAt==40&&oldSettings.HealRadius==320,"upgrade from 1.4");
        Expect(oldSettings.AutoFree,"auto free enabled for existing settings");
        var custom=new Options{AutoFree=false,HealAt=30,HealRadius=255,CardOrder=new[]{"Restraint","Wounded","Fate"}};
        custom.Save();var saved=Options.Load();
        Expect(!saved.AutoFree,"auto free setting saved");
        Expect(saved.HealAt==30&&saved.HealRadius==255&&Catalog.Ordered(saved.CardOrder,true)[0].Name=="Restraint"&&
            Catalog.Ordered(saved.CardOrder,false)[0].Name=="Wounded","catalog and pulse settings roundtrip");
        foreach(var c in Catalog.All)Expect(Catalog.Match(c.Name,"",c.Red)==c,"title "+c.Name);
        if(System.IO.File.Exists("heal.png"))
        using(var screenshot=new Bitmap("heal.png"))
        using(var client=screenshot.Clone(new Rectangle(0,23,screenshot.Width,1010),System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
            var frame=new Frame(client);
            var pulse=new Pulse(frame);
            var match=pulse.Find(40,320);
            Console.WriteLine($"icon {pulse.Icon()} boss {pulse.Boss} ally {pulse.Target} hp {pulse.Health} distance {pulse.Distance}");
            var healBot=new Bot(new Options());
            var d=healBot.Check(frame,0);
            Console.WriteLine($"{d.Title} {d.Location} {d.Detail}");
            Expect(match&&d.Kind=="pulse"&&d.Location==frame.At(1201,832),"Vital Pulse on real frame");
            Expect(!new Pulse(frame).Find(40,60),"too far");
            Expect(!new Pulse(frame).Find(5,320),"healthy for lower threshold");
            Expect(new Bot(new Options{Heal=false}).Check(frame,0).Kind!="pulse","disabled");
            healBot.Sent(d,200);
            Expect(healBot.Check(frame,800).Kind!="pulse","pulse debounce");
            using(var missing=(Bitmap)client.Clone()){
                using(var g=Graphics.FromImage(missing))g.FillRectangle(Brushes.Black,625,430,121,165);
                Expect(!new Pulse(new Frame(missing)).Find(40,320),"no visible boss");
            }
            using(var missing=(Bitmap)client.Clone()){
                using(var g=Graphics.FromImage(missing))g.FillRectangle(Brushes.Red,805,405,54,10);
                Expect(!new Pulse(new Frame(missing)).Find(40,320),"do not heal enemy bars");
            }
            using(var sim=(Bitmap)client.Clone()){
                using(var g=Graphics.FromImage(sim)){
                    g.FillRectangle(Brushes.Black,805,405,54,10);
                    g.FillRectangle(Brushes.Black,784,397,52,7);
                    g.FillRectangle(Brushes.SpringGreen,785,398,19,5);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(42,42,42)),804,398,31,5);
                }
                Expect(new Pulse(new Frame(sim)).Find(40,320)&&!new Pulse(new Frame(sim)).Find(35,320),"38 percent health threshold");
            }
            using(var g=Graphics.FromImage(client))g.FillRectangle(Brushes.Black,frame.Box(1152,780,98,102));
            Expect(!new Pulse(new Frame(client)).Find(40,320),"cooldown or no icon");
            Expect(healBot.Check(new Frame(client),1000).Title.Contains("перезарядка"),"cooldown acknowledgment");
        }
        if(System.IO.File.Exists("downfall.png"))
        using(var screenshot=new Bitmap("downfall.png"))
        using(var client=screenshot.Clone(new Rectangle(0,23,screenshot.Width,1010),System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
            foreach(int height in new[]{1010,720,900,1080}){
                using(var image=height==1010?(Bitmap)client.Clone():new Bitmap(client,client.Width*height/1010,height)){
                    var f=new Frame(image);
                    var vision=new Vision();
                    var h=new Hud(f,vision);
                    Expect(h.Cards()&&h.Downfall,"Downfall screen "+height);
                    var cards=Curse.Scan(f,vision,"");
                    foreach(var card in cards)Console.WriteLine($"{card.Name} {card.Description} {card.Score}");
                    Expect(cards[0].Score==22&&cards[1].Score==125&&cards[2].Score==110,"three Downfall effects");
                    var bot=new Bot(new Options());
                    Expect(!bot.Check(f,0).Location.HasValue,"two scans required");
                    var pick=bot.Check(f,650);
                    Console.WriteLine(pick.Title+" "+pick.Location);
                    Expect(pick.Kind=="card"&&pick.Location==f.At(622,541),"choose Bulwark on left");
                    bot.Sent(pick,800);
                    Expect(!bot.Check(f,1300).Location.HasValue,"no duplicate click");
                    if(height==1010){
                        var ranked=new Bot(new Options{CardOrder=new[]{"Self-Repair","Restraint","Bulwark"}});
                        ranked.Check(f,0);
                        Expect(ranked.Check(f,800).Location==f.At(960,541),"custom catalog order");
                        var other=new Bot(new Options{Rules="Restraint"});
                        other.Check(f,0);
                        Expect(other.Check(f,800).Location==f.At(1298,541),"priority override Downfall");
                        Expect(!new Bot(new Options{Cards=false}).Check(f,0).Location.HasValue,"manual mode");
                    }
                }
            }
        }
        if(System.IO.File.Exists("cards2.png"))
        using(var screenshot=new Bitmap("cards2.png"))
        using(var client=screenshot.Clone(new Rectangle(0,23,screenshot.Width,1010),System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
            var frame=new Frame(client);
            var vision=new Vision();
            Console.WriteLine("New cards visible: "+new Hud(frame,vision).Cards());
            foreach(var item in Curse.Scan(frame,vision,""))
                Console.WriteLine($"{item.Name}  {item.Description}  {item.Score}");
            var trial=new Bot(new Options{Order="1 2 2 2 2 2"});
            trial.Check(frame,0);
            var result=trial.Check(frame,650);
            Console.WriteLine($"{result.Title} {result.Location} {result.Detail}");
            Expect(result.Kind=="card"&&result.Title.Contains("Shortage")&&result.Location==frame.At(960,541),"Shortage selected in window");
            Expect(new Curse(1,"","Your Max Energy is reduced by -2","").Score==65,"energy description");
            Expect(new Curse(2,"","Random Curse","").Score==85,"random description");
            Expect(new Curse(0,"","You have no control over which Curses are chosen","").Score==150,"control description");
            var userChoice=new Bot(new Options{Rules="Fate"});
            userChoice.Check(frame,0);
            Expect(userChoice.Check(frame,600).Location==frame.At(1298,541),"user priority Fate");
            foreach(int height in new[]{720,900,1080}){
                using(var small=new Bitmap(client,client.Width*height/client.Height,height)){
                    var scaled=new Frame(small);
                    var bot2=new Bot(new Options());
                    bot2.Check(scaled,0);
                    var vote=bot2.Check(scaled,600);
                    Console.WriteLine(vote.Detail);
                    Expect(vote.Location==scaled.At(960,541),"Shortage at "+height);
                }
            }
            using(var g=Graphics.FromImage(client)){
                foreach(int x in new[]{622,960,1298}){
                    g.FillRectangle(Brushes.Black,frame.Box(x-140,343,280,315));
                    using(var font=new Font("Arial",24,FontStyle.Bold))
                        g.DrawString("Unknown",font,Brushes.White,frame.At(x-85,352));
                }
            }
            var unfamiliar=new Frame(client);
            var manual=new Bot(new Options());
            manual.Check(unfamiliar,10);
            Expect(manual.Check(unfamiliar,900).Title=="Неизвестные карты","manual default");
            var fallback=new Bot(new Options{UnknownCard=1});
            Expect(!fallback.Check(unfamiliar,10).Location.HasValue&&fallback.Check(unfamiliar,900).Location==unfamiliar.At(622,541),"optional fallback");
        }
        var o=new Options{Order="1 2 3 / 2 3",Interval=350};
        Expect(o.Queue().Length==2&&o.Queue()[1][0].Slot==2,"waves");
        var q=new Options{Order="1@800 2 / - / 3 2 1 / 2 / 1 3@2500"}.Queue();
        Expect(q.Length==5&&q[1].Length==0&&q[4][1].Wait==2500&&q[0][0].Wait==800,"custom scenario");
        bool caught=false;
        try{new Options{Order="1 4"}.Queue();}catch{caught=true;}
        Expect(caught,"automatic boss excluded");
        var ser=new System.Web.Script.Serialization.JavaScriptSerializer();
        var sample=new Scenario.FileData{Order="2@1500 1 / - / 3 2 / 1 / 3",Loop=true,Interval=500};
        string path=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"trial.rtd");
        System.IO.File.WriteAllText(path,ser.Serialize(sample));
        var copy=ser.Deserialize<Scenario.FileData>(System.IO.File.ReadAllText(path));
        Expect(copy.Order==sample.Order&&copy.Loop&&copy.Interval==500,"scenario file roundtrip");
        new Options().Save();new Options().Save();
        Expect(Options.Load().Order==new Options().Order,"settings roundtrip");
        using(var b=new Bitmap("battle.png"))
        using(var ready=new Bitmap("ready.png"))
        using(var c=new Bitmap("cards.png")){
            var bot=new Bot(o);
            var f=new Frame(b);
            var h=new Hud(f,new Vision());
            Expect(h.Battle()&&h.One&&!h.Fast&&h.Cooldown(2)&&!h.Cooldown(1)&&h.Elixir()==0&&h.Wave()==1,"battle / cooldown / energy / wave");
            Expect(bot.Check(new Frame(ready),0).Kind=="ready","ready");
            if(System.IO.File.Exists("readyWindow.jpg"))
            using(var desktop=new Bitmap("readyWindow.jpg"))
            using(var client=desktop.Clone(new Rectangle(0,23,desktop.Width,desktop.Height-23),System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
                var pre=new Frame(client);
                var start=new Bot(new Options());
                var first=start.Check(pre,0);
                Console.WriteLine(first.Title+" "+first.Location);
                Expect(first.Kind=="ready"&&first.Location.Value.X<1115,"live window Ready identified");
                start.Sent(first,500);
                Expect(!start.Check(pre,900).Location.HasValue,"debounce Ready");
                var again=start.Check(pre,3400);
                Expect(again.Kind=="ready"&&again.Location!=first.Location,"retry inside button");
                start.Sent(again,3900);
                Expect(start.Check(f,4300).Title=="Ready принят"&&start.Check(f,4500).Kind=="speed","Ready confirmed in battle");
                Expect(!new Bot(new Options{Ready=false}).Check(pre,0).Location.HasValue,"manual Ready");
            }
            var speed=bot.Check(f,500);
            Expect(speed.Kind=="speed"&&speed.Location==f.At(1273,54),"speed button center");
            string trace="";
            string err=Game.ClickButton(speed.Kind,()=>null,down=>trace+=down?"D":"U",ms=>trace+=ms,100);
            Expect(err==null&&trace=="D100U140D100U","1.5x exactly two clicks with gap");
            int calls=0;
            trace="";
            err=Game.ClickButton(speed.Kind,()=>++calls==1?null:"stop",down=>trace+=down?"D":"U",ms=>{},100);
            Expect(err=="stop"&&trace=="DU","cancel second click when stopped");
            foreach(var kind in new[]{"ready","card","pulse","retry","autoFree"}){
                trace="";
                Game.ClickButton(kind,()=>null,down=>trace+=down?"D":"U",ms=>{},100);
                Expect(trace=="DU","single click "+kind);
            }
            var speedBot=new Bot(new Options{Units=false});
            speedBot.Sent(speed,1000);
            Expect(speedBot.Check(f,5000).Kind!="speed","no repeated pairs within round");
            speedBot.Check(new Frame(ready),5500);
            Expect(speedBot.Check(f,6000).Kind=="speed","new round may request speed again");
            Expect(new Bot(new Options{Speed=false}).Check(f,0).Kind!="speed","speed disabled");
            foreach(int height in new[]{720,900,1080}){
                using(var small=new Bitmap(b,height*16/9,height))
                using(var r=new Bitmap(ready,height*16/9,height)){
                    var hud=new Hud(new Frame(small),new Vision());
                    Console.WriteLine($"{height} Battle {hud.Battle()} Wave {hud.Wave()} CD {hud.Cooldown(2)} Ready {new Hud(new Frame(r),new Vision()).Ready()}");
                }
            }
            using(var g=Graphics.FromImage(b)){
                g.FillRectangle(Brushes.DarkSlateBlue,1184,29,50,50);
                g.FillRectangle(Brushes.LimeGreen,1249,29,50,11);
                g.FillRectangle(Brushes.LimeGreen,1249,68,50,11);
            }
            f=new Frame(b);
            Expect(bot.Check(f,1000).Title.Contains("эликсир"),"no click at zero / already fast");
            using(var g=Graphics.FromImage(b)){SimulateCost(g,714);SimulateCost(g,877);SimulateCost(g,1040);}
            f=new Frame(b);
            Decision d=bot.Check(f,1600);
            Expect(d.Kind=="unit"&&d.Key==1,"slot 1 by keyboard");
            var retry=new Bot(new Options{Order="1 2 2 2 2 2"});
            foreach(int t in new[]{0,1600,3200}){
                var step=retry.Check(f,t);
                Expect(step.Key==1,"same key until confirmed");
                retry.Sent(step,t);
            }
            Expect(!retry.Check(f,5000).Location.HasValue&&retry.Check(f,7000).Key==1,"retry after three attempts");
            bot.Sent(d,1600);
            Expect(!bot.Check(f,2000).Location.HasValue,"wait for acknowledgment");
            Expect(bot.Check(f,3100).Location==d.Location,"retry same slot");
            bot.Sent(d,3100);
            using(var g=Graphics.FromImage(b)){g.FillRectangle(Brushes.Black,696,1031,36,36);}
            f=new Frame(b);
            Expect(bot.Check(f,3300).Title.Contains("отправлен"),"accept changed price indicator");
            Expect(bot.Check(f,3600).Title.Contains("перезарядка"),"do not skip cooldown");
            using(var g=Graphics.FromImage(b)){g.FillRectangle(Brushes.Black,840,943,71,66);}
            f=new Frame(b);
            d=bot.Check(f,3900);
            Expect(d.Kind=="unit"&&d.Key==2,"slot 2 by keyboard");
            Expect(new Bot(new Options{Order="3"}).Check(f,0).Key==3,"slot 3 by keyboard");
            if(System.IO.File.Exists("overtime.jpg"))using(var extra=new Bitmap("overtime.jpg")){
                Expect(bot.Check(new Frame(extra),4100).Title.StartsWith("Overtime"),"overtime recognized");
            }
            f=new Frame(c);
            Expect(!bot.Check(f,4300).Location.HasValue&&bot.Check(f,4800).Location==f.At(960,541),"Wounded after two scans");
            var rules=new Bot(new Options{Rules="Undead\r\nSluggish"});
            rules.Check(f,10);
            Expect(rules.Check(f,410).Location==f.At(1298,541),"priority override");
            foreach(int height in new[]{720,900,1080}){
                using(var small=new Bitmap(c,height*16/9,height)){
                    var resized=new Frame(small);
                    var auto=new Bot(new Options());
                    auto.Check(resized,10);
                    var vote=auto.Check(resized,510);
                    Console.WriteLine(height+" "+vote.Title+" "+vote.Detail);
                    Expect(vote.Location==resized.At(960,541),"card scale "+height);
                }
            }
        }
    }
    static void CheckFreeUnits(){
        using(var screenshot=new Bitmap("heal.png"))
        using(var client=screenshot.Clone(new Rectangle(0,23,screenshot.Width,1010),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        using(var strip=new Bitmap("free.png")){
            using(var g=Graphics.FromImage(client))g.DrawImageUnscaled(strip,626,802);
            var vision=new Vision();
            foreach(int height in new[]{1010,720,900,1080}){
                using(var b=height==1010?(Bitmap)client.Clone():new Bitmap(client,client.Width*height/1010,height)){
                    var frame=new Frame(b);
                    var h=new Hud(frame,vision);
                    Console.WriteLine($"free {height}: {h.Price(1)} {h.Price(2)} {h.Price(3)} {h.AutoState(3)} {h.Cooldown(3)}");
                    Expect(h.Price(3)==0&&h.AutoState(3)==AutoButton.Off&&h.Cooldown(3),"free Mummy with CD "+height);
                    Expect(h.CanEnableAuto(3)&&!h.CanEnableAuto(1)&&!h.CanEnableAuto(2)&&!h.CanEnableAuto(4),"verify price and button before click "+height);
                    var bot=new Bot(new Options{Order="1 2 2 2 2 2 2 2",Heal=false});
                    Expect(!bot.Check(frame,0).Location.HasValue,"two scans before switching "+height);
                    var d=bot.Check(frame,160);
                    Expect(d.Kind=="autoFree"&&d.ToggleSlot==3&&d.Key==0&&d.Location==frame.At(1102,1044),"click gray slot 3 only "+height);
                    bot.Sent(d,450);
                    Expect(bot.Check(frame,900).Key==1,"main order unchanged "+height);
                    if(height!=1010)continue;
                    Expect(Math.Abs(d.Location.Value.X-1092)<=2&&Math.Abs(d.Location.Value.Y-976)<=2,"actual arrow center");
                    var blocked=new Bot(new Options{Order="1 2",Heal=false});
                    blocked.Check(frame,0);
                    blocked.Blocked(blocked.Check(frame,160),350);
                    Expect(blocked.Check(frame,860).Key==1,"failed mouse input does not block queue");
                    Expect(new Bot(new Options{AutoFree=false,Heal=false}).Check(frame,0).Key==1,"disabled uses original queue");
                    foreach(var o in new[]{new Options{Units=false,Heal=false},new Options{Order="-",Heal=false}}){
                        var idle=new Bot(o);
                        idle.Check(frame,0);Expect(!idle.Check(frame,180).Location.HasValue,"disabled units or empty wave");
                    }
                    var button=frame.Box(1086,1028,32,32);
                    for(int y=button.Top;y<button.Bottom;y++)for(int x=button.Left;x<button.Right;x++){
                        var c=b.GetPixel(x,y);
                        if(c.R>110&&c.B>130&&c.B>c.R+10)b.SetPixel(x,y,Color.LimeGreen);
                    }
                    var green=new Hud(new Frame(b),vision);
                    Expect(green.AutoState(3)==AutoButton.On&&!green.CanEnableAuto(3),"only arrows turned green");
                    using(var g=Graphics.FromImage(b))g.FillRectangle(Brushes.Black,button);
                    Expect(new Hud(new Frame(b),vision).AutoState(3)==AutoButton.Unknown,"covered arrows");
                    using(var g=Graphics.FromImage(b))g.FillRectangle(Brushes.LimeGreen,button);
                    var enabled=new Frame(b);
                    Expect(bot.Check(enabled,1250).Title.Contains("включена"),"green confirmation");
                    Expect(bot.Check(enabled,5200).Key==1,"no second toggle on green");
                    var mixed=new Bot(new Options{Order="3 1",Heal=false});
                    Expect(mixed.Check(enabled,0).Key==1,"skip green cooldown in queue");
                    var all=new Bot(new Options{Order="3 3",Heal=false});
                    Expect(!all.Check(enabled,0).Location.HasValue,"only green units in loop");
                    using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(strip,626,802);
                    var cleared=new Frame(b);
                    all.Check(cleared,200);
                    Expect(all.Check(cleared,400).ToggleSlot==3,"enable after game resets switch");
                }
            }
            using(var g=Graphics.FromImage(client)){
                foreach(int dx in new[]{-305,-152})
                    g.DrawImage(strip,new Rectangle(626+380+dx,802+153,106,49),new Rectangle(380,153,106,49),GraphicsUnit.Pixel);
            }
            var three=new Frame(client);
            var multi=new Bot(new Options{Heal=false});
            multi.Check(three,0);
            foreach(var slot in new[]{1,2,3}){
                var d=multi.Check(three,slot*400);
                Expect(d.ToggleSlot==slot,"multiple free slot "+slot);
                multi.Sent(d,slot*400+100);
            }
        }
    }
    static void CheckFinishWave(){
        using(var screenshot=new Bitmap("defeat.png"))
        using(var client=screenshot.Clone(new Rectangle(0,23,screenshot.Width,1010),System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
            foreach(int height in new[]{1010,720,900,1080}){
                using(var b=height==1010?(Bitmap)client.Clone():new Bitmap(client,client.Width*height/1010,height)){
                    var frame=new Frame(b);
                    var bot=new Bot(new Options());
                    Expect(!bot.Check(frame,0).Location.HasValue,"one result frame is not enough");
                    var d=bot.Check(frame,400);
                    Console.WriteLine(d.Title+" "+d.Location);
                    Expect(d.Kind=="retry"&&d.Location==frame.At(766,1042),"Retry at "+height);
                    bot.Sent(d,1000);
                    Expect(!bot.Check(frame,1500).Location.HasValue&&!bot.Check(frame,6000).Location.HasValue,"Retry debounce");
                    using(var ready=new Bitmap("ready.png"))Expect(bot.Check(new Frame(ready),7000).Kind=="ready","Retry to Ready");
                    var disabled=new Bot(new Options{Retry=false});
                    disabled.Check(frame,0);Expect(!disabled.Check(frame,500).Location.HasValue,"disabled retry");
                }
            }
            using(var g=Graphics.FromImage(client))g.FillRectangle(Brushes.Black,690,942,176,63);
            Expect(!new Hud(new Frame(client),new Vision()).Defeat(),"cannot click Lobby or Previous if Retry missing");
        }
        using(var file=new Bitmap("heal.png"))
        using(var client=file.Clone(new Rectangle(0,23,file.Width,1010),System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
            var f=new Frame(client);
            var h=new Hud(f,new Vision());
            Expect(h.SecondsLeft()==14&&h.Elixir()==3&&h.CooldownSeconds(2)==3&&h.Price(1)==3&&h.Price(3)==1,"HUD time cost and CD");
            var settings=new Options{Heal=false,Order="2 2 2"};
            var bot=new Bot(settings);
            Expect(!bot.Check(f,0).Location.HasValue,"14s normal queue");
            // Скрываем ведущую единицу таймера, оставляя исходные 4s и перезарядку 3s.
            using(var g=Graphics.FromImage(client))g.FillRectangle(Brushes.Black,940,79,11,22);
            f=new Frame(client);
            h=new Hud(f,new Vision());
            Console.WriteLine($"clock {h.ClockText()} funds {h.Funds(1)} {h.Funds(2)} {h.Funds(3)}");
            Expect(h.SecondsLeft()==4,"single digit timer");
            using(var warning=(Bitmap)client.Clone()){
                for(int y=78;y<103;y++)for(int x=936;x<987;x++){
                    var px=warning.GetPixel(x,y);
                    if(px.R>172&&px.G>170&&px.B>209)warning.SetPixel(x,y,Color.Red);
                }
                Expect(new Hud(new Frame(warning),new Vision()).SecondsLeft()==4,"red countdown");
            }
            var d=bot.Check(f,1000);
            Console.WriteLine(d.Title+" "+d.Detail);
            Expect(d.Kind=="extra"&&d.Key==3,"spend on available slot 3 when 2 on CD");
            Expect(!new Bot(new Options{Order="2 2",Heal=false,Spend=false}).Check(f,0).Location.HasValue,"no spend if disabled");
            Expect(!new Bot(new Options{Order="-",Heal=false}).Check(f,0).Location.HasValue,"skip empty wave");
            Expect(!new Bot(new Options{Order="2 2",Heal=false,Units=false}).Check(f,0).Location.HasValue,"units disabled");
            Expect(!new Bot(new Options{Order="2 2",Heal=false,FinishSeconds=3}).Check(f,0).Location.HasValue,"outside finish window");
            Expect(new Bot(new Options{Heal=false,Order="1 2"}).Check(f,0).Key==1,"ready planned slot first");
            var strict=new Bot(new Options{Heal=false,Order="2 1"});
            var first=strict.Check(f,0);
            Expect(first.Kind=="extra"&&first.Key==3,"unplanned slot does not replace queue");
            strict.Sent(first,100);
            using(var g=Graphics.FromImage(client))g.FillRectangle(Brushes.Black,f.Box(1020,1028,40,44));
            f=new Frame(client);
            Expect(strict.Check(f,400).Title.Contains("дополнительно"),"supplement acknowledged");
            using(var g=Graphics.FromImage(client))g.FillRectangle(Brushes.Black,f.Box(844,957,66,46));
            f=new Frame(client);
            Expect(strict.Check(f,800).Key==2,"return to queued 2");
            using(var g=Graphics.FromImage(client))g.FillRectangle(Brushes.Black,f.Box(913,82,94,34));
            f=new Frame(client);
            Expect(new Hud(f,new Vision()).SecondsLeft()==-1,"unreadable clock");
        }
        var plan=new Options{Order="2 2 2"}.Queue()[0];
        Expect(FinishWave.Forecast(plan,0,true,3,12,new[]{0,3,1,1},new[]{0,0,1,0},new[]{0,10,4,4},1.5,350,0)==0,"enough time for three");
        Expect(FinishWave.Forecast(plan,0,true,3,4,new[]{0,3,1,1},new[]{0,0,1,0},new[]{0,10,4,4},1.5,350,0)==2,"two elixir will remain");
    }
}
}
