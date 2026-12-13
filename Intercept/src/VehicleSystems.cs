namespace CadDustLab;
public sealed partial class Combat
{
    internal static readonly int[] VehicleFees={0,300,450,350};
    internal static string Attachment(int n,UiLanguage lang)=>n switch{
        1=>lang.Pick("Против пехоты","Crowd control"),2=>lang.Pick("Против брони","Anti-armor"),
        3=>lang.Pick("ПВО","Air only"),_=>lang.Pick("Спаренный","Twin")};
    internal static string Loadout(int n,int unit,UiLanguage lang)=>unit!=3?Attachment(n,lang):n switch
    {
        1=>lang.Pick("Поддержка","Support"),2=>lang.Pick("Тяжёлый импульс","Heavy pulse"),
        3=>lang.Pick("Перехватчик","Interceptor"),_=>lang.Pick("Патруль","Patrol")
    };
    private void FitVehicle(int type)
    {
        if((home.Blueprints&(1<<type))==0)
        {
            if(TeamCredits<VehicleFees[type]){Show("Недостаточно влияния","Need more influence");return;}
            if(!Pay(home,Purchase.Module,VehicleFees[type],item:type))return;
            home.Blueprints|=1<<type;
        }
        home.CustomModule=true;home.Module=type;home.Lock=0;home.Seeker=null;
        home.NextAttack=Math.Max(home.NextAttack,Time+.6);
        Cue(Sound.Order);
        Show("Модуль   /   "+Loadout(type,home.Unit,UiLanguage.Russian),"Module   /   "+Loadout(type,home.Unit,UiLanguage.English));
    }
    private static bool InFlight(Base b)=>b.Unit==3&&b.AirUntil==0&&b.Position.Z>76;
    private void ChooseModule(Base b,Base other)
    {
        b.EvaluateModuleAt=Time+2;
        bool east=b.HQ==BaseFor(true).HQ;
        other=Chassis(other,3) is {} flyer&&InFlight(flyer)&&Intel(flyer.Position,east)&&Across(flyer.Position,b.Position)<980
            ?flyer:NearestVehicle(other,b.Position,1100,false)??other;
        bool detected=other.Unit!=0&&Intel(other.Position,east);
        bool committed=b.Assignment==4;
        int choice=!committed&&detected&&InFlight(other)&&Across(b.Position,other.Position)<1000?
            3:(detected&&other.Unit is 2 or 4||b.Unit is 2 or 4)?2:b.Unit==3?1:0;
        if(choice==b.Module)return;
        int fee=(b.Blueprints&(1<<choice))!=0?0:VehicleFees[choice];
        if(fee!=0)
        {
            if(b.Order>0||(Allied(b)?TeamCredits:enemyCredits)<fee+600||!Pay(b,Purchase.Module,fee,item:choice,automatic:true))
            {
                // A failed purchase must not leave the pilot with an air-only
                // profile when no aircraft is present. The basic profile is free.
                if(b.Module!=3||choice==3)return;
                choice=0;
            }
            else b.Blueprints|=1<<choice;
        }
        b.Module=choice;b.Lock=0;b.Seeker=null;
    }
    private void SkyTick(Base b,Base opponent,double dt)
    {
        if(Chassis(opponent,3) is not {} air||!InFlight(air))
        {b.Lock=0;b.Seeker=null;return;}
        opponent=air;
        var p=UnitCenter(b);
        var goal=UnitCenter(opponent);
        if(b.Seeker is {} spark)
        {
            V next=spark+(goal-spark).Unit*(dt*620);
            if(scene.Trace(spark,next)<.999){b.Seeker=null;return;}
            if((goal-spark).Length<Math.Max(12,dt*620))
            {
                b.Seeker=null;HitUnit(opponent,37*Balance.Factor(DamageType.Air,Plating.Flyer),false);
                Cue(Sound.Pulse);return;
            }
            b.Seeker=next;TraceLight(spark,next,0x9CFAFF);
            return;
        }
        if(Time<b.NextAttack||(p-goal).Length>980||scene.Trace(p,goal)<.999){b.Lock=0;return;}
        b.Lock=Math.Min(1,b.Lock+dt/1.1);
        if(b.Lock>=1)
        {
            b.Lock=0;b.Seeker=p;b.NextAttack=Time+1.6;
            if(Allied(b))Cue(Sound.Arc);
        }
    }
}
internal static partial class WorldArt
{
    private static void FitVisual(Mesh m,int type,int unit,bool east,V center,V x,V y)
    {
        V p=center+Z*(unit is 2 or 4?29:unit==3?16:21);
        if(!east&&unit==1)p-=x*4;
        int trim=east?0x65F4D6:0xFF9953;
        if(unit==3)
        {
            foreach(int sign in new[]{-1,1})
            {
                var node=center+y*(sign*31)-Z*6;
                m.Part(node+Z*9,node,x,10,4,0x30435B);
                for(int j=0;j<(type==3?2:1);j++)
                {
                    var q=node+y*(j*sign*7);
                    m.Round(q-x*11,q+x*16,y,4,4,type==3?0xB9CBD5:0x39435B,.85);
                    m.Round(q+x*16,q+x*23,y,3.8,3.8,type==3?0x70F1FF:trim,.35);
                }
            }
            return;
        }
        m.Round(p,p+Z*5,x,10,8,0x263646,.84);
        if(type==3)
        {
            foreach(int k in new[]{-1,1})
            {
                V q=p+y*(6*k);
                m.Part(q,q+x*5+Z*15,y,4,4,0x688190,.94);
                m.Part(q+x*5+Z*15,q+x*6+Z*17,y,3.8,3.8,0x6CE8FC);
            }
        }
        else if(type==2)
        {
            m.Round(p+Z*5,p+x*29+Z*8,y,5,5,0x615B93,.7);
            m.Round(p+x*20+Z*7,p+x*25+Z*7.5,y,4.7,4.7,0xCDBBFF);
        }
        else if(type==1)
        {
            m.Round(p+Z*4,p+Z*12,x,9,8,trim,.72);
            m.Round(p+Z*8,p+x*16+Z*8,y,4,4,0x213246);
        }
        else foreach(int k in new[]{-1,1})
        {
            V q=p+y*(k*4)+Z*5;
            m.Part(q-x*3,q+x*18,y,2,2,0x435564);
            m.Part(q+x*15,q+x*19,y,2.1,2.1,trim);
        }
    }
}
