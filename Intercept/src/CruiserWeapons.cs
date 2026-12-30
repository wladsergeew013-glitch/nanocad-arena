namespace CadDustLab;

public sealed partial class Combat
{
    // Each rack owns a physical round. The camera, room and collision sweep
    // all consume the same positions, even during a change of patrol course.
    private sealed class DeckRound
    {
        internal readonly V Start,Goal;
        internal readonly double Launched;
        internal MissileView View;
        internal DeckRound(int id,int side,V start,V goal,double launch)
        {
            Start=start;Goal=goal;Launched=launch;
            View=new(id,-1,start,(goal-start).Unit,0,side,true,false);
        }
    }
    private readonly List<DeckRound> deckRounds=new(2);
    private int gunRounds;
    private double gunNext;

    private void BeginVolley(CruiserView c,V point)
    {
        var pose=c.Pose(Time);
        V side=pose.Across with{Z=0};
        for(int k=-1;k<=1;k+=2)
        {
            V tip=CruiserView.Rack(pose,k);
            deckRounds.Add(new(++flightSerial,c.Side,tip,point+side*(k*20),Time));
        }
        gunRounds=CruiserView.BurstSize;
        gunNext=Time+.16;
        WorldSound(c.Side>0?Sound.Salvo:Sound.Triad,pose.Center,true);
    }

    private void FlyDeckRounds(CruiserView c,Player player)
    {
        for(int i=deckRounds.Count-1;i>=0;i--)
        {
            var missile=deckRounds[i];
            double t=Math.Clamp((Time-missile.Launched)/CruiserView.Lead,0,1);
            var view=missile.View;
            V from=view.Center,to=missile.Start+(missile.Goal-missile.Start)*(t*(.68+.32*t));
            if((to-from).Length<1e-8&&t<1)continue;
            double u=previousFrame>=missile.Launched?0:Math.Clamp((missile.Launched-previousFrame)/Math.Max(.000001,Time-previousFrame),0,1);
            var contact=FirstContact(from,to,c.Side,null,missile.Start,player,u,1,true,fromVehicle:true);
            if(contact.Fraction>=1&&t<1)
            {
                missile.View=view with{Center=to,Travel=(to-missile.Start).Length};
                continue;
            }
            deckRounds.RemoveAt(i);
            V impact=from+(to-from)*contact.Fraction;
            if(contact.Fraction<1)impact-=view.Axis*1.6;
            ShellBurst(impact,c.Side,true);
            resolvingStrike=true;
            try{CruiserDamage(c,impact,player);}
            finally{resolvingStrike=false;}
        }
    }

    private void GunPass(CruiserView ship,Player player)
    {
        if(CruiserTarget(ship,player,true) is not {} point)return;
        int barrel=gunRounds%2==0?1:-1;
        V origin=CruiserView.Muzzle(ship.Pose(Time),point,barrel);
        var hit=FirstContact(origin,point,ship.Side,null,origin,player,1,1,true,fromVehicle:true);
        if(hit.Kind==MossTarget.Ally||hit.Fraction>=1)return;
        V impact=origin+(point-origin)*hit.Fraction;
        cruiser=ship with{Aim=point,GunAt=Time,Barrel=barrel};
        EmplacedTrace(origin,impact,ship.Side<0);
        // The Air row is anti-air only. A deck cannon fires the faction's
        // normal rapid or plasma rounds against infantry.
        var kind=ship.Side>0?DamageType.Rapid:DamageType.Plasma;
        int damage=ship.Side>0?19:12;
        bool personal=ship.Side==Side&&ship.Caller==0;
        var issuer=cruiserCaller;
        resolvingStrike=true;
        try
        {
            if(hit.Kind==MossTarget.Actor)
            {
                if(hit.Victim is {} victim)
                {
                    if(!Exposed(victim.Eye))return;
                    Damage(victim,damage,personal,impact,issuer,"CRUISER",source:origin,shotModules:Module.None,impact:kind);
                    if(!victim.Alive&&issuer!=null){issuer.Kills++;PayBot(issuer,280);}
                }
                else if(!Dead&&Exposed(player.Eye))
                {
                    HurtPlayer(damage,player,origin,kind);
                    if(Dead&&issuer!=null){issuer.Kills++;PayBot(issuer,280);Record(issuer.Id,0,issuer.IsCt,"CRUISER");}
                }
            }
            else if(hit.Kind==MossTarget.Hull&&hit.Vehicle is {} unit&&unit.Unit!=3&&Exposed(unit.Position))
                HitUnit(unit,11,personal);
        }
        finally{resolvingStrike=false;}
    }
}
