namespace CadDustLab;

public sealed partial class Combat
{
    private static void CheckAssault(Scene scene,bool east)
    {
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Bots.Clear();g.Health=0;g.Time=g.freezeEnds+60;
        int side=g.Side;
        void Require(bool ok,string rule)
        {
            if(!ok)throw new InvalidOperationException($"Assault / snow={scene.Arena.Snow} east={east} / {rule}");
        }
        foreach(int i in Enumerable.Range(0,Sector.Count))
        {
            g.ResetSectors();
            var flag=g.sectors[i]=new(i,-side,-side,false);
            V c=flag.Center;
            Bot Add(int id,int gap)
            {
                var b=new Bot{Id=id,IsCt=east,Eye=c-new V(side*gap,0,0),Lane=id,Goal=c,LastSeen=-100};
                g.Bots.Add(b);
                return b;
            }
            var lead=Add(1,182);var wing=Add(2,249);
            var hidden=Add(3,60);hidden.Enemy=true;hidden.IsCt=!east;
            lead.Role=1;
            g.sectors[i]=new(i,side,side,true);
            Require(g.FlagApproach(lead,c)==c&&lead.Covering<0,"guard responds to alarm without inventing a target");
            wing.LastSeen=g.Time;wing.LastKnown=c;
            Require(!flag.Contains(g.FlagApproach(lead,c))&&g.OrderFor(lead).Task==SectorTask.Sweep,
                "guard screens a confirmed threat");
            wing.LastSeen=-100;lead.Role=0;g.sectors[i]=flag;
            Require(flag.Contains(g.FlagApproach(lead,c)),"an unobserved defender gives no warning");
            for(int t=0;t<10;t++)
            {
                wing.LastSeen=g.Time;wing.LastKnown=c;wing.TargetId=hidden.Id;
                lead.Goal=g.FlagApproach(lead,c);wing.Goal=g.FlagApproach(wing,c);
                Require(!flag.Contains(lead.Goal)&&!flag.Contains(wing.Goal)&&
                    g.OrderFor(lead).Task==SectorTask.Sweep&&g.OrderFor(wing).Task==SectorTask.Sweep,
                    $"continuous contact at {flag.Name} t={t}");
                g.Time+=.6;
            }
            Require(Across(lead.Goal,wing.Goal)>60,$"separate lanes {flag.Name}");
            lead.Eye=c-new V(side*150,0,0);
            var step=new V(side*8,0,0);
            Require(!flag.Contains(lead.Eye+g.ScreenStep(lead,step)),"strafe at boundary");
            lead.Priority=c;
            Require(g.FlagApproach(lead,c)==c&&g.ScreenStep(lead,step)==step,"manual override");
            lead.Priority=null;
            g.Time+=1.2;
            lead.Goal=g.FlagApproach(lead,c);
            Require(flag.Contains(lead.Goal)&&g.OrderFor(lead).Task!=SectorTask.Sweep,"contact expires");
            lead.Eye=lead.Goal;
            Require(!flag.Contains(g.FlagApproach(wing,c))&&g.OrderFor(wing).Task==SectorTask.Cover,"guard operator");
            lead.Health=0;
            Require(flag.Contains(g.FlagApproach(wing,c)),"replace fallen operator");
            g.TowerState(i,true);
            Require(!flag.Contains(g.FlagApproach(wing,c))&&g.OrderFor(wing).Task==SectorTask.Sweep,"tower denial");
            g.TowerState(i,false);g.Bots.Clear();
        }
        g.ResetSectors();
        var v=g.home;var bay=Strongholds.Bay(east);
        var control=g.sectors[Sector.Control];
        var pilot=new Bot{Id=1,IsCt=east,Pilot=true,Eye=control.Center};
        v.Unit=1;v.Hull=HullCapacity(1);v.Driver=pilot;v.Position=control.Center;
        g.Bots.Add(pilot);g.SectorTick(8,player);
        Require(g.sectors[Sector.Control].Lift==0,"crew cannot capture");
        g.Bots.Clear();v.Driver=null;g.cabin=player;g.Health=100;
        player.Place(scene,control.Center,0);g.SectorTick(8,player);
        Require(g.sectors[Sector.Control].Lift==0,"commander cannot capture in a vehicle");
        g.cabin=null;g.SectorTick(8,player);
        Require(g.sectors[Sector.Control].Owner==side,"capture after leaving vehicle");
        g.Health=0;g.ResetSectors();v.Autonomous=true;
        foreach(int type in new[]{1,2,3,4})
        {
            v.Unit=type;v.Hull=HullCapacity(type);v.Position=bay;v.HQ.Works=0;v.Mask=0;v.SetTrip(control.Center);
            g.AssignVehicle(v,side,null);
            Require(v.Assignment==Sector.Control&&!control.Contains(v.Destination)&&Across(v.Destination,control.Center)<420,
                $"support position {type} at {v.Destination}");
            g.RouteAround(v);
            Require(v.Route.Count>0,$"path from bay {type} to {v.Destination}");
            var previous=bay;
            foreach(var p in v.Route)
            {
                int n=(int)Math.Ceiling(Across(p,previous)/8);
                for(int j=1;j<=n;j++)
                {
                    var q=previous+(p-previous)*((double)j/n);
                    Require(!g.sectors.Any(s=>s.Contains(q)),$"automatic route through flag {type}");
                }
                previous=p;
            }
            v.Position=v.Destination;
            v.Hull=HullCapacity(type)/4;g.Time+=2;g.AssignVehicle(v,side,null);
            Require(v.Standoff&&!control.Contains(v.Destination)&&Across(v.Destination,control.Center)>332,
                $"damaged vehicle should increase range {type} {v.Destination}");
            v.Mask=1<<16;g.Time+=2;g.AssignVehicle(v,side,null);
            Require(v.Assignment!=ServiceOrder,"research alone cannot create a repair bay");
            v.HQ.Works=1;v.Mask=0;g.Time+=2;g.AssignVehicle(v,side,null);
            Require(v.Assignment==ServiceOrder&&Across(v.Destination,bay)<300,
                $"repair at the bay {type} goal {v.Assignment} at {v.Destination} from {bay}");
            v.Position=v.Destination;
            int damaged=v.Hull;g.careAt=0;g.FacilitiesTick();
            Require(v.Hull==damaged+5&&g.TravelStatus(v)==TravelState.Repair,"service radius and real repair tick");
            v.Mask=1<<16;
            int restored=v.Hull;g.Time+=1.01;g.FacilitiesTick();
            Require(v.Hull==restored+8,"research accelerates factory repair");
            v.Hull=HullCapacity(type)/2;
            g.Time+=2;g.AssignVehicle(v,side,null);Require(v.Assignment==ServiceOrder,"wait for repair");
            v.Hull=HullCapacity(type)*3/4;
            g.Time+=2;g.AssignVehicle(v,side,null);Require(!v.Standoff&&v.Assignment==Sector.Control,"rejoin after repair");
        }
    }
}
