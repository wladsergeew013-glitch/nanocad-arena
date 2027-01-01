namespace CadDustLab;
public sealed partial class Combat
{
    internal void TestBay(Player body,V eye,bool expected)
    {
        RestartRound(body);
        Time=8.5;
        var target=Bots.First(x=>x.Enemy);
        target.Eye=new V(eye.X,eye.Y-128,64.03);
        if(!Fire(new CameraPose(eye,Math.PI,0))||(Hits>0)!=expected)
            throw new InvalidOperationException("Window interaction "+eye);
    }
    internal void TestSupport(Player body,Action<string> save)
    {
        static void Check(bool ok,string step){if(!ok)throw new InvalidOperationException(step);}
        void Key(int key)=>Advance(body,new GameInput(Actions:new[]{key}),.02);
        Time=8.5;
        body.Place(scene,new V(852,328,64.03),0);
        lastEye=body.Eye;lastYaw=0;
        var foe=Bots.First(x=>x.Enemy);
        var friend=Bots.First(x=>!x.Enemy);
        Damage(foe,999,true,foe.Eye);
        Check(Drops.Count==0&&run==1,"Machine death created an item");
        Damage(friend,999,false,friend.Eye,foe);
        Check(Drops.Count==1,"Human loot");
        foreach(var b in Bots.Where(b=>b.Enemy&&b.Alive).ToArray())Damage(b,999,true,b.Eye);
        Check(run==5&&tickets==CallRules.StrikePass&&Radar(false).Scanning,"Streak thresholds");
        Check(suit==1&&SupportsHeavy(false,suit),"Assault can carry a two-handed weapon");
        SuitAction('1');
        Check(suit==0&&!Buy(Kits["m249"]),"Light suit rejects heavy gun");
        Key('Q');Check(callsOpen,"Q key");save("calls");
        int free=TeamCredits;
        body.Place(scene,new V(852,116,64.03),0);body.Look(0,164);
        Key('1');Check(projecting&&clearPad&&!singleReady&&tickets==CallRules.StrikePass&&suit==0,"Drop in light armour "+problem);
        save("launcher-preview");
        Advance(body,new GameInput(Fire:true),.02);
        Check(crates.Count==1&&crates[0].Launcher&&!singleReady&&TeamCredits==free-CallRules.Price(1),"Launcher paid at drop");
        var cargo=crates[0];
        Time=cargo.Ready-.18;save("launcher-inbound");
        Time=cargo.Ready+.55;
        body.Place(scene,cargo.Ground+new V(0,-83,64),0);body.Look(0,142);save("launcher-landed");
        Key('E');Check(singleReady&&crates.Count==0&&suit==0,"Pickup on foot");
        Key('Q');Check(!singleReady&&tubeCarried&&tickets==CallRules.StrikePass,"Stow the paid weapon");
        body.Place(scene,new V(852,328,64.03),0);
        Key('B');Key('8');Key('3');Key('B');
        Check(suit==2&&Mobility==.82&&Buy(Kits["m249"]),"Suit and weapon");
        SuitAction('1');Check(suit==2,"Cannot carry a heavy item in light armor");
        Advance(body,new GameInput(Forward:1,Walk:true),.02);
        Check(!Sprinting,"No sprint");
        DropCurrent();SuitAction('1');
        Time+=1.3;
        Check(!PickupNearby(true,true,Drops.Last())&&suit==0,"Ground suit check");
        SuitAction('3');Key('Q');Key('1');
        Check(singleReady&&tickets==CallRules.StrikePass,"Single use");save("icebreaker");
        rival.Position=body.Eye+new V(0,243,0);rival.Unit=2;rival.Hull=245;rival.AirUntil=0;
        nextShot=Time;int before=Ammo;free=TeamCredits;
        rival.Autonomous=false;rival.NextAttack=rival.ReassignAt=rival.ReservedUntil=Time+2;
        Check(Fire(body.Camera)&&rival.Hull==245&&Ammo==before&&!singleReady&&TeamCredits==free&&
            FlightView() is [{Rocket:true,Guided:false,Source:0}],"One direct launch with no instant damage or inventory cost");
        for(int i=0;i<24;i++)Advance(body,default,.02);
        Check(rival.Unit==0&&Ammo==before&&roundsInFlight.Count==0&&bursts.Count>0,"Rocket reached target before equipment change");
        free=TeamCredits;Key('Q');Key('2');Check(projecting&&postsInPlay.Count==0&&TeamCredits==free,"Station preview");save("projection");
        Advance(body,new GameInput(Aim:true),.02);
        Check(!projecting&&TeamCredits==free,"Cancel is free");Key('Q');Key('2');
        Advance(body,new GameInput(Fire:true),.02);
        Check(postsInPlay.Count==1&&tickets==CallRules.StrikePass&&TeamCredits==free-CallRules.Price(2),"Station delivery");
        body.Place(scene,postsInPlay[0].Eye,0);Time+=2;Key('E');Check(chair!=null&&!CanMove,"Station seat");
        Check(Fire(body.Camera)&&chair?.Charge==89,"Station discharge");save("station");
        Key('E');Check(chair==null&&CanMove,"Station exit");
        var collector=Bots.First(x=>x.Alive&&!x.Enemy);
        collector.Eye=body.Eye;collector.WeaponId="galil";
        AddDrop("scout",body.Eye,0,5,11,0);int count=drops.Count;
        Scavenge(collector);
        Check(drops.Count==count-1&&collector.WeaponId=="scout"&&collector.Magazine==5,"Scavenge nearest compatible gear");
        collector.Streak=2;Earn(collector);
        Check(collector.Rewards==0&&collector.Streak==3&&tickets==CallRules.StrikePass,"Independent bot rewards");
        Equip(Kits["aug"],true);count=drops.Count;
        HurtPlayer(10000,body);
        Check(Dead&&run==0&&tickets==0&&drops.Count>count&&!Owns("aug"),"Lost kit on death");
        ReturnPlayer(body,new V(824,405,64.03),false);
        Check(Owns("aug")&&Weapon.Id=="aug","Reissue selected rifle on redeployment");
        ChangeTeam(Team.CT,body);count=drops.Count;
        HurtPlayer(10000,body);
        Check(Dead&&drops.Count==count&&Owns("aug"),"Machine keeps equipment");
    }
}
