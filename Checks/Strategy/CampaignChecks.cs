namespace CadDustLab;
public sealed partial class Combat
{
    private static void CheckCampaign(Scene scene,bool east)
    {
        int n=0;
        string run=(scene.Arena.Snow?"Glacier":"Port")+(east?" east":" west");
        void Check(bool success,string label)
        {
            if(!success)throw new InvalidOperationException($"Campaign / {run} / #{n+1} {label}");
            n++;
        }
        var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false),16044);
        var player=new Player(scene);
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        Check(g.Bots.Count==9&&g.Bots.Count(b=>b.Enemy)==5&&g.Manpower(g.home)==0&&g.Manpower(g.rival)==0,"five per side");
        int held=g.Side;
        Check(ProductionBonus(0,true,9,false)==0&&ProductionBonus(3,true,9,true)==0&&
            ProductionBonus(1,false,9,false)==0&&ProductionBonus(2,true,1,false)==0,"no bonus in competitive, network, practice or easy");
        Check(g.OpponentBonus==10&&g.TeamCredits==g.enemyCredits,"normal difficulty, equal start");
        for(int i=0;i<g.sectors.Length;i++)g.sectors[i]=new(i,0,0,false);
        g.sectors[1]=new(1,-held,-held,false);
        g.sectors[2]=new(2,held,held,false);
        g.yards[0]=g.yards[0] with{Owner=held,Lift=held,Hull=ExtractorHull};
        g.yards[1]=g.yards[1] with{Owner=-held,Lift=-held,Hull=ExtractorHull};
        g.grid[0]=g.grid[0] with{Owner=held,Tier=1};
        g.grid[1]=g.grid[1] with{Owner=-held,Tier=1};
        Check(Math.Abs(g.Generation(-held)/g.Generation(held)-1.10)<1e-8,"generator bonus");
        int beforeAI=g.rival.HQ.Metal,beforeUs=g.home.HQ.Metal,friendly=0,enemy=0;
        for(int turn=0;turn<10;turn++){friendly+=g.PayProduction(held,g.home.HQ);enemy+=g.PayProduction(-held,g.rival.HQ);}
        Check(friendly==5450&&enemy==5675&&g.home.HQ.Metal==beforeUs+120&&g.rival.HQ.Metal==beforeAI+129,"exact fractional bonus on captured production");
        g.sectors[1]=g.sectors[1] with{Contested=true};
        g.yards[1]=g.yards[1] with{Disputed=true};
        Check(g.PayProduction(-held,g.rival.HQ)==320&&g.rival.HQ.Metal==beforeAI+132,"no bonus when cut off");
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        foreach(int topic in new[]{3,18,19,20})
        {
            g.Time+=100;int before=g.Bots.Count;
            g.ExpandForce(g.home,true);
            if(topic==3)Check(before==g.Bots.Count,"even after 100 s, no population without research");
            g.home.Mask|=1<<topic;
            int extra=topic switch{3=>3,18=>11,19=>27,_=>59};
            Check(g.Manpower(g.home)==extra&&g.Manpower(g.rival)==0,"only the researched side grows");
            Check(HeadquartersIncome(g.BotCount,g.home.Mask)==320,"population grants no influence");
        }
        g.home.Mask=0;g.home.Science=44;g.home.HQ.Lab=1;
        for(int i=0;i<g.sectors.Length;i++)g.sectors[i]=new(i,0,0,false);
        int original=g.Income(held);
        g.Study(g.home,Tech.InfluenceII,true);
        Check(g.home.Mask==0&&g.home.Science==44,"no shortcut to influence II");
        g.Study(g.home,Tech.InfluenceI,true);
        Check(g.home.Science==28&&g.Income(held)==original+240&&g.Manpower(g.home)==0,"income I without population");
        g.Study(g.home,Tech.InfluenceI,true);g.Study(g.home,Tech.InfluenceII,true);
        Check(g.home.Science==28&&g.Income(held)==original+240,"no duplicate payment or lab bypass");
        g.home.HQ.Lab=2;g.Study(g.home,Tech.InfluenceII,true);
        Check(g.home.Science==0&&g.Income(held)==original+480&&g.Manpower(g.home)==0,"income II without population");
        g.rival.HQ.Lab=2;g.rival.Science=44;g.Study(g.rival,Tech.InfluenceII,false);
        Check(g.rival.Mask==0&&g.rival.Science==44,"income II requires income I even in a level two lab");
        g.Study(g.rival,Tech.InfluenceI,false);g.Study(g.rival,Tech.InfluenceII,false);
        Check(g.PayProduction(-held,g.rival.HQ)==800,"no difficulty multiplier on HQ grants");
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        for(int i=0;i<g.sectors.Length;i++)g.sectors[i]=new(i,0,0,false);
        Check(g.Income(held)==320&&g.Income(-held)==320,"economy with no income points");
        g.sectors[1]=new(1,held,held,true);
        Check(g.Income(held)==320&&Held(g.sectors,held)==0,"contested income paused");
        g.sectors[1]=g.sectors[1] with{Contested=false};
        Check(g.Income(held)==545&&Held(g.sectors,held)==1,"secure flags support replacements");
        g.sectors[1]=new(1,0,0,false);
        var peer=g.Bots.First(b=>!b.Enemy);
        foreach(int rank in new[]{0,2,3})
        {
            g.home.Gear=rank;
            FitTroop(peer,Troop.Medic);Check(g.BotArmor(peer)==Plating.Light,"medic stays mobile");
            FitTroop(peer,Troop.Engineer);Check(g.BotArmor(peer)==Plating.Light,"engineer stays mobile");
            FitTroop(peer,Troop.Line);Check(g.BotArmor(peer)==Plating.Medium,"assault has medium armor");
            peer.CrewKit=true;Check(g.BotArmor(peer)==Plating.Light&&g.SpecialtyOf(peer)==Specialty.Pilot,"pilot flight suit");
            FitTroop(peer,Troop.Heavy);Check(g.BotArmor(peer)==Plating.Heavy&&!peer.CrewKit,"new commission replaces flight suit");
        }
        foreach(var grade in new[]{Plating.Light,Plating.Medium,Plating.Heavy})
        {
            g.home.Gear=grade==Plating.Medium?2:0;
            FitTroop(peer,grade==Plating.Heavy?Troop.Heavy:grade==Plating.Light?Troop.Medic:Troop.Line);
            g.suit=(int)grade;
            Check(g.BotArmor(peer)==grade,"same class");
            foreach(DamageType kind in Enum.GetValues<DamageType>())
            foreach(int charge in new[]{0,1,SuitArmor(g.suit)})
            {
                peer.Health=g.Health=100;
                peer.Vest=g.Armor=charge;
                g.Damage(peer,24.6,false,peer.Eye,item:"TEST",impact:kind);
                g.HurtPlayer(24.6,player,null,kind);
                Check(peer.Health==g.Health&&g.Armor==peer.Vest,$"{kind} / {grade} / {charge} HP and shield");
                if(kind==DamageType.Standard&&grade==Plating.Heavy)
                    Check(100-g.Health==(charge==160?6:8),"heavy plates survive shield loss");
            }
        }
        Check(Kits["cyclone"].Damage==22,"minigun base damage");
        g.xp=500;g.home.Mask=(1<<Tech.Count)-1;
        var phase=Kits["phase"];
        int price=Army.EquipmentCost(phase.Id);
        g.TeamCredits=price-1;
        Check(!g.Buy(phase)&&g.TeamCredits==price-1&&!g.Owns(phase.Id),"no free PHASE");
        g.TeamCredits=price;
        Check(g.Buy(phase)&&g.TeamCredits==0&&g.Owns(phase.Id),"PHASE debited once");
        g.TeamCredits=price;
        Check(!g.Buy(phase)&&g.TeamCredits==price,"no duplicate issue");
        Check(Army.Cost(Troop.Marksman,g.home.Mask)-Army.Cost(Troop.Marksman,0)==
            Army.EquipmentCost("orion")-Army.EquipmentCost("scout"),"bot order pays for actual rifle");
        var victim=g.Bots.First(b=>b.Enemy);
        g.Damage(victim,5000,true,victim.Eye,critical:true);
        Check(!victim.Alive&&g.TeamCredits==price,"kill grants no influence");
        // A second worker picks up the same foundation. No material debit
        // while walking or under fire, no shared progress across sides or levels.
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        var crew=g.Bots.Where(b=>!b.Enemy&&b.Alive).Take(2).ToArray();
        var first=crew[0];var next=crew[1];
        first.Role=next.Role=3;
        int flag=east?3:0;
        g.sectors[flag]=new(flag,held,held,false);
        int metal=g.home.HQ.Metal;
        var work=g.NewSite(first,Purchase.Cover,flag,true)!;
        Check(work!=null,"grounded build site");
        first.Eye=work!.Site;
        g.StartJob(first,work);
        for(int i=0;i<80;i++)g.BuildAsEngineer(first,.025);
        Check(g.WorkProgress(first) is 49 or 50&&g.ProgressAt(!east,work)==0&&g.home.HQ.Metal==metal,"unpaid half built");
        first.Eye=first.Home;
        g.BuildAsEngineer(first,.025);
        Check(!g.OnSite(first)&&g.WorkProgress(first) is 49 or 50,"off site work pauses");
        first.Health=0;
        g.StopWork(first,"test");
        next.Eye=work.Site;
        g.StartJob(next,work);
        next.HitUntil=g.Time+1;
        g.BuildAsEngineer(next,.025);
        Check(!g.OnSite(next)&&g.WorkProgress(next) is 49 or 50,"handover while suppressed");
        next.HitUntil=0;
        for(int i=0;i<82;i++)g.BuildAsEngineer(next,.025);
        Check(g.HasWall(flag+Sector.Count,held)&&g.ProgressAt(east,work)==0&&
            g.home.HQ.Metal==metal-WorkSpecs.Metal(Purchase.Cover),"replacement completes, one charge");
        g.RestartRound(player,true);
        g.Time=g.freezeEnds+1;
        // Test strength on both sides of the former time/gate restrictions.
        foreach(int delay in new[]{0,800})
        foreach(int point in new[]{0,1,2,3,4,5,6})
        {
            var pad=Sector.Location(point);
            player.Place(scene,pad);
            g.Time=g.freezeEnds+delay+1;
            var allies=g.Bots.Where(b=>b.IsCt==east).ToArray();
            var foes=g.Bots.Where(b=>b.IsCt!=east).ToArray();
            foreach(var b in g.Bots){b.Health=100;b.Eye=b.Home;}
            g.sectors[point]=new(point,-held,-held,false);
            allies[0].Eye=foes[0].Eye=foes[1].Eye=pad;
            g.SectorTick(.025,player);
            Check(g.sectors[point].Contested&&g.sectors[point].Lift==-held,"2v2 holds");
            foes[1].Health=0;
            g.SectorTick(.025,player);
            Check(!g.sectors[point].Contested&&g.sectors[point].Lift*held>-.999,"2v1 captures, dead excluded");
            foreach(var ally in allies)ally.Eye=pad;
            for(int i=0;i<402;i++)g.SectorTick(.025,player);
            Check(g.sectors[point].Owner==held,"5v1 completes");
            player.Place(scene,Strongholds.Rear(east));
            foreach(var b in g.Bots)b.Eye=b.Home;
            g.SectorTick(.025,player);
            Check(!g.sectors[point].Contested&&g.sectors[point].Lift==held,"empty holds");
        }
        g.RestartRound(player,true);
        Console.WriteLine($"PASS campaign {run}, {n} assertions");
    }
}
