namespace CadDustLab;
public sealed partial class Combat
{
    private static int CheckModuleTech()
    {
        int checks=0,fittings=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            foreach(bool east in new[]{false,true})
            {
                var player=new Player(scene);
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),732);
                g.RestartRound(player,true);
                g.Time=g.freezeEnds+10;
                g.Bots.Clear();
                g.TeamCredits=g.enemyCredits=0;
                var hq=g.home.HQ;
                void Check(bool ok,string action)
                {
                    if(!ok)throw new InvalidOperationException($"Module technology / snow={map.Snow} east={east} / {action}");
                    checks++;
                }
                Check(hq.Funds.Permits(Purchase.Module),"automatic fitting starts enabled");
                hq.Funds.Blocked|=1<<(int)Purchase.Module;
                hq.Lab=3;hq.Science=500;hq.Power=0;hq.Metal=0;
                hq.Works=2;g.VisitFactoryForCheck(player);
                void FitAll(int weapon,int plate)
                {
                    int payments=hq.Funds.Entries.Count;
                    double points=hq.Science;
                    for(int unit=1;unit<=4;unit++)
                    {
                        g.ViewVehicle(unit,fresh:true);
                        foreach(int slot in Rig.Sockets(unit,east))
                        {
                            g.ViewSocket(slot);
                            for(int kind=0;kind<Rig.Count(slot);kind++)
                            {
                                g.choice=kind;
                                var w=g.WorkshopState()!;
                                int rank=slot==0||kind>0||Rig.Bastion(unit,east)&&slot is 1 or 2?
                                    slot==4?plate:weapon:1;
                                Check(w.Preview.Grade==rank&&!w.Upgrade&&w.Fee==0&&w.Prices.All(price=>price==0),
                                    $"invalid preview {unit}/{slot}/{kind}");
                                g.WorkshopKey(13);g.WorkshopKey(13);
                                var part=g.CurrentRig(unit).At(slot);
                                Check(part.Kind==kind&&part.Grade==rank&&g.WorkshopState()!.Locked,
                                    $"fitting {unit}/{slot}/{kind}");
                                fittings++;
                            }
                        }
                    }
                    Check(g.TeamCredits==0&&hq.Metal==0&&hq.Science==points&&hq.Funds.Entries.Count==payments,"free switching");
                }
                FitAll(1,1);
                var first=new Base(hq){Unit=2,Design=2,Serial=9,GearSet=new(new(1,1),new(2,1),default,default,new(2,1))};
                var second=new Base(hq){Unit=2,Design=2,Serial=12,GearSet=new(new(2,1),new(1,1),default,default,new(1,1))};
                var original=second.GearSet;
                g.ViewVehicle(2,first);g.ViewSocket(0);g.choice=3;g.WorkshopKey(13);
                Check(first.Module==3&&second.GearSet==original&&hq.Equipment[2].Spec==first.GearSet,"serial isolation");
                g.ViewVehicle(2,fresh:true);g.ViewSocket(0);g.choice=0;g.WorkshopKey(13);
                Check(first.Module==3&&second.GearSet==original&&hq.Equipment[2].Spec.Main.Kind==0,"factory template isolation");
                first.NextAttack=123;first.Lock=.7;
                double power=first.GearSet.Impact(2);
                void StudyNode(int node,int weapon,int plate)
                {
                    double before=hq.Science;
                    g.Study(g.home,node,true);
                    Check(Tech.Has(hq.Mask,node)&&hq.Science==before-Tech.Price(node),"research "+node);
                    Check(first.Module==3&&second.Module==2&&first.GearSet.Left.Kind==2&&second.GearSet.Left.Kind==1,
                        "research replaced a weapon");
                    Check(first.GearSet.Main.Grade==weapon&&second.GearSet.Left.Grade==weapon&&
                        first.GearSet.Armor.Grade==plate&&second.GearSet.Armor.Grade==plate,
                        "live levels "+node);
                    Check(Math.Abs(first.GearSet.Impact(2)-power*(1+.2*(weapon-1)))<1e-6&&
                        Math.Abs(first.GearSet.Guard-(.18+.04*(plate-1)))<1e-6,"performance "+node);
                    Check(first.NextAttack==123&&first.Lock==.7&&hq.Equipment[3].Spec.Left.Grade==weapon,
                        "cooldown, tracking or factory preset "+node);
                }
                g.Study(g.home,8,true);
                Check(hq.Mask==0&&hq.Science==500,"research prerequisites");
                StudyNode(0,1,1);StudyNode(6,1,1);StudyNode(7,2,1);StudyNode(1,2,2);
                FitAll(2,2);
                StudyNode(2,2,3);StudyNode(8,3,3);
                FitAll(3,3);
                g.ViewVehicle(2,first);
                g.FitVehicle(1);g.FitVehicle(2);g.FitVehicle(3);
                Check(first.Module==3&&first.GearSet.Main.Grade==3&&g.TeamCredits==0&&second.Module==2,
                    "free quick swap at full tech");
                var keep=first.GearSet;
                g.ConfigureProduction(first,east);
                Check(first.GearSet==keep&&hq.Equipment[2].Customized,"manual profile protected");
                var opponent=g.rival;
                opponent.HQ.Lab=3;opponent.Science=500;
                opponent.Unit=2;
                foreach(int node in new[]{0,1,2,6,7,8})g.Study(opponent,node,false);
                g.ConfigureProduction(opponent,!east);
                Check(opponent.GearSet.Armor.Grade==3&&opponent.GearSet.Left.Grade==3&&opponent.GearSet.Main.Grade==3&&
                    g.enemyCredits==0,"AI free loadout at researched tier");
            }
        }
        Console.WriteLine($"PASS Module technology / {fittings} fittings, {checks} checks");
        return 0;
    }
}
