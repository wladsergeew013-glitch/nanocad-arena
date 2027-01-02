namespace CadDustLab;
public sealed partial class Combat
{
    // Same idle player, map, seed and observation interval in each comparison.
    // Sample all vehicles, including those outside the selected garage card.
    internal static void DispatchTrial(string folder)
    {
        Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"dispatch.tsv"),false){AutoFlush=true};
        report.WriteLine("map\tbots\tplayer\tpanel\tfaction\tactive_s\tno_vehicle_s\topen_seat_s\theld_s\twalking_s\tpilot_s\tdelayed_s\tengineer_pilot_s\tengineer_walk_s\tengineer_work_s\tengineer_purchases\tgrid_levels\tflags\ttowers\tcover\tfirst_crew_s\tframes_built\tmed_drops\tammo_drops\tmed_charges\tammo_charges");
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        foreach(int count in new[]{9,15})
        foreach(var own in new[]{Team.T,Team.CT})
        foreach(bool hangar in new[]{false,true})
        {
            var scene=Scene.Load(map);
            var p=new Player(scene);
            var g=new Combat(scene,true,new CombatPreferences(count,1,4,10,own,UiLanguage.English,false));
            g.RestartRound(p);
            var results=new[]{new DispatchSample(),new DispatchSample()};
            for(int step=0;step<3850&&!g.MatchComplete;step++)
            {
                g.Advance(p,default,.08);
                if(!g.CanFight)continue;
                if(hangar&&!g.Dead&&!g.garageOpen&&g.home.HQ.Works>0)
                {
                    bool east=own==Team.CT;
                    p.Place(scene,CampusPad(CampusSlot(east,false))+new V(east?-185:185,0,64.03),east?Math.PI/2:-Math.PI/2);
                    g.Advance(p,new GameInput(Actions:new[]{(int)'E'}),.025);
                }
                for(int team=0;team<2;team++)results[team].Read(g,team!=0,.08);
            }
            for(int team=0;team<2;team++)
            {
                var faction=g.BaseFor(team!=0);
                report.WriteLine($"{(map.Snow?"Winter":"Port")}\t{count}\t{own}\t{(hangar?"visit-after-build":"closed")}\t{(team==0?"T":"CT")}\t"+results[team].Row(faction));
            }
        }
    }

    private sealed class DispatchSample
    {
        private readonly Dictionary<(int caller,double ready),CacheBox> shipments=new();
        private int med,ammo;
        private void ObserveKits(Combat g)
        {
            foreach(var c in g.crates)
            {
                if(!c.Airlift)continue;
                var key=(c.Source,c.Ready);
                if(!shipments.ContainsKey(key)){if(c.Health)med++;else ammo++;}
                shipments[key]=c;
            }
            // In an idle simulation, a missing crate before its timeout has run out.
            foreach(var pair in shipments)
            {
                var old=pair.Value;
                if(old.Uses==0||g.Time>=old.Ready+CrateLifetime)continue;
                if(!g.crates.Contains(old))shipments[pair.Key]=old with{Uses=0};
            }
        }
        private double active,absent,idle,held,path,crewed,blocked,engineerPilot,walking,working,first=-1;
        private readonly HashSet<Payment> seen=new();
        public void Read(Combat g,bool east,double dt)
        {
            var faction=g.BaseFor(east);
            active+=dt;bool live=false;
            foreach(var v in faction.Vehicles)
            {
                if(v.Unit==0||v.AirUntil>g.Time)continue;
                live=true;
                if(v.Driver is {} bot)
                {
                    if(first<0)first=active;
                    crewed+=dt;
                    if(bot.Role==3)engineerPilot+=dt;
                    if(v.Stalled||v.YieldSince>=0)blocked+=dt;
                }
                else if(v.Pickup!=null)path+=dt;
                else if(v.ReservedUntil>g.Time)held+=dt;
                else idle+=dt;
            }
            if(!live)absent+=dt;
            if(!east)ObserveKits(g);
            foreach(var member in g.Bots)
            {
                if(member.IsCt!=east||member.Role!=3||!member.Alive||member.Project==null)continue;
                if(member.WorkTime>0)working+=dt;else walking+=dt;
            }
            foreach(var entry in faction.Funds.Entries)
            {
                if(!seen.Add(entry))break;
            }
        }
        public string Row(Base b)
        {
            int Count(Purchase kind)=>seen.Count(e=>e.Kind==kind);
            return FormattableString.Invariant($"{active:F1}\t{absent:F1}\t{idle:F1}\t{held:F1}\t{path:F1}\t{crewed:F1}\t{blocked:F1}\t{engineerPilot:F1}\t{walking:F1}\t{working:F1}\t{seen.Count(e=>e.Worker>0)}\t{Count(Purchase.Grid)}\t{Count(Purchase.Flag)}\t{Count(Purchase.Tower)}\t{Count(Purchase.Cover)}\t{first:F2}\t{Count(Purchase.Vehicle)}\t{med}\t{ammo}\t{shipments.Values.Where(c=>c.Health).Sum(c=>4-c.Uses)}\t{shipments.Values.Where(c=>!c.Health).Sum(c=>4-c.Uses)}");
        }
    }
}
