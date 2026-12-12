namespace CadDustLab;

public readonly record struct BaseView(bool East,int Research,int Generator,int Gear,int Power,int Unit,V Position,int Hull);
public readonly record struct Industry(BaseView Home,BaseView Rival,int TowerTier);
public sealed partial record CombatSnapshot { public Industry Economy {get;init;} }

public sealed partial class Combat
{
    private sealed class Base
    {
        public int Research=1,Generator,Gear,Unit,Hull;
        public double Power=30,NextAttack;
        public V Position;
        public List<V> Route=new();
        public int Waypoint;
        public BaseView View(bool east)=>new(east,Research,Generator,Gear,(int)Power,Unit,Position,Hull);
    }
    private Base home=new(),rival=new();
    private int towerTier;
    private double aiAt;
    private Base BaseFor(bool east)=>east==(PlayerTeam==Team.CT)?home:rival;
    private Industry EconomyView()=>new(home.View(Side<0),rival.View(Side>0),tower>0?towerTier:0);
    public static readonly int[] Prices={0,0,0,1200,600,900,650,850,1350,1750};
    public static readonly int[] Energy={0,0,0,0,0,0,0,20,45,65};
    private void StartIndustry(bool reset)
    {
        if(reset){home=new();rival=new();}
        towerTier=1;aiAt=Time+5;
        foreach(var b in new[]{home,rival}){b.Unit=b.Hull=0;b.Route.Clear();}
    }
    private void Invest(int key,bool local)
    {
        var b=local?home:rival;
        int available=local?TeamCredits:enemyCredits;
        void Note(string ru,string en){if(local)Show(ru,en);}
        if(available<Prices[key]){Note("Недостаточно очков отряда","Not enough squad credits");return;}
        if(key>=7)
        {
            if(b.Generator==0 || b.Research<key-6){Note("Нужны генератор и исследование базы","Generator and research required");return;}
            if(b.Power<Energy[key]){Note("Мало энергии","More power required");return;}
            if(b.Unit!=0){Note("Место техники занято","Vehicle slot occupied");return;}
            bool east=(local?Side:-Side)<0;
            var spawn=(east?scene.CounterSpawns:scene.TerroristSpawns)[0];
            b.Route=scene.Navigation.Path(spawn,Terminal.Center);
            if(b.Route.Count==0)return;
            b.Position=spawn;b.Waypoint=0;b.Unit=key-6;b.Hull=key==8?245:135;
            b.Power-=Energy[key];b.NextAttack=Time+.5;
        }
        else
        {
            int level=key==4?b.Generator:key==5?b.Research:b.Gear;
            if(level>=3){Note("Максимальный уровень","Maximum level");return;}
            if(key!=5&&level>=b.Research){Note("Сначала улучшите базу","Upgrade headquarters first");return;}
            if(key==4)b.Generator++;
            else if(key==5)b.Research++;
            else b.Gear++;
        }
        if(local)TeamCredits-=Prices[key];else enemyCredits-=Prices[key];
        if(local){Cue(Sound.Buy);Note("Заказ выполнен","Order complete");}
    }
    private void EconomyTick(double dt,Player player)
    {
        foreach(var b in Bots)
        {
            if(b.Alive||b.Taken||b.DeadAt<0||Time-b.DeadAt<10)continue;
            b.Health=100+BaseFor(b.IsCt).Gear*10;b.DeadAt=-1;b.Eye=b.Home;
            b.Magazine=30;b.ReserveAmmo=90;b.ReloadUntil=0;b.NextShot=Time+.6;
            b.TargetId=b.Waypoint=b.Burst=0;b.Path.Clear();b.Avoid.Clear();b.RepathAt=Time;b.Fragment=false;
        }
        if(Time>=aiAt)
        {
            aiAt=Time+6;
            if(enemyCredits>=1850)
                Invest(rival.Generator==0?4:rival.Gear==0?6:rival.Research==1?5:rival.Unit==0?7:rival.Gear<2?6:4,false);
        }
        UnitTick(home,Side,dt,player);UnitTick(rival,-Side,dt,player);
    }
    private void UnitTick(Base b,int side,double dt,Player player)
    {
        b.Power=Math.Min(100,b.Power+dt*b.Generator*2.5);
        if(b.Unit==0)return;
        var d=b.Route[b.Waypoint]-b.Position;
        double step=dt*(b.Unit==2?88:b.Unit==1?185:155);
        b.Position+=d.Unit*Math.Min(d.Length,step);
        if(d.Length<=step&&b.Waypoint+1<b.Route.Count)b.Waypoint++;
        if(Time<b.NextAttack)return;
        var origin=UnitCenter(b);
        b.NextAttack=Time+.25;
        bool local=side==Side;
        bool Visible(V eye)=>(eye-origin).Length<430&&scene.Trace(origin,eye)>.999;
        var target=Bots.FirstOrDefault(e=>e.Alive&&e.Enemy==local&&Visible(e.Eye));
        bool you=!local&&!Dead&&Visible(player.Eye)&&(target==null||(player.Eye-origin).Length<(target.Eye-origin).Length);
        if(target==null&&!you)return;
        b.NextAttack=Time+.75;
        var p=you?player.Eye:target!.Eye;
        TraceLight(origin,p,side==1?0xFFBB55:0x79FDFD,true);
        int cost=b.Unit==1?12:b.Unit==2?27:21;
        if(you){HurtPlayer(cost,player,origin);if(Dead)Record(-1,0,side<0,"AUTO");}
        else Damage(target!,cost,false,p,item:"AUTO");
        // A vehicle can draw automatic return fire from nearby opposing bots.
        if(target!=null)HitUnit(b,12,false);
    }
    private static V UnitCenter(Base b)=>b.Position+new V(0,0,b.Unit==3?62:-38);
    private void HitUnit(Base b,double damage,bool personal)
    {
        b.Hull=Math.Max(0,b.Hull-(int)Math.Ceiling(damage));
        if(personal)Confirm(damage,b.Hull==0);
        if(b.Hull==0){b.Unit=0;Cue(Sound.Pulse);if(personal)Award(650);}
    }
}
