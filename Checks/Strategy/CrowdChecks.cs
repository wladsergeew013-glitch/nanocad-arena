namespace CadDustLab;
public sealed partial class Combat
{
    private static int CrowdChecks()
    {
        int count=0,broken=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            var me=new Player(scene);
            foreach(bool ct in new[]{false,true})
            {
                var g=new Combat(scene,true,new CombatPreferences(9,1,4,10,ct?Team.CT:Team.T,UiLanguage.English,false),16044);
                g.RestartRound(me,true);g.Time=120;
                void Check(bool ok,string part)
                {
                    count++;
                    if(ok)return;
                    if(broken<32)Console.WriteLine($"FAIL snow={map.Snow} east={ct} {part}");
                    broken++;
                }
                g.CrowdCases(me,ct,Check);
            }
        }
        Console.WriteLine($"Infantry: {count-broken}/{count} passed");
        return broken>0?1:0;
    }
    private void CrowdCases(Player me,bool ct,Action<bool,string> check)
    {
        var clear=Straight();
        V Spot(double x,double y=0)
        {
            V hint=clear+new V(x,y,0);
            if(!scene.TryGroundAt(hint with{Z=scene.RoadLevel(hint)+20},out var foot))throw new InvalidOperationException("Bad fixture "+hint);
            return foot;
        }
        void Set(double x,double y=0)
        {
            me.Place(scene,Spot(x,y),Math.PI/2);lastEye=me.Eye;lastCrouched=false;
        }
        Bots.Clear();
        var friend=new Bot{Id=1,IsCt=ct,Eye=Spot(0)};
        Bots.Add(friend);
        foreach(bool duck in new[]{false,true})foreach(bool jump in new[]{false,true})
        foreach(bool enemy in new[]{false,true})
        {
            Set(-118);
            friend.IsCt=enemy?!ct:ct;friend.Enemy=enemy;
            double least=500;
            for(int i=0;i<80;i++)
            {
                me.Move(scene,1,0,false,.04,230,i==9&&jump,duck,this);
                least=Math.Min(least,Across(me.Eye,friend.Eye));
            }
            check(least>=31.95&&me.Eye.X<friend.Eye.X,$"player duck={duck} jump={jump} enemy={enemy} gap={least:F1}");
        }
        Set(-252);
        var crew=new Bot{Id=2,IsCt=ct,Eye=Spot(55)};
        friend.Enemy=false;friend.IsCt=ct;
        Bots.Add(crew);
        var blocker=new Bot{Id=3,IsCt=!ct,Enemy=true,Eye=Spot(10)};
        Bots.Add(blocker);
        check(!PlaceStation(friend.Eye,0,friend),"cannot call on another body");
        postsInPlay.Clear();
        blocker.Eye=Spot(225);
        check(scene.OpenColumn(friend.Eye),"hilltop below sky");
        scene.Shelters=new[]{new ShelterWall(friend.Eye+new V(-61,-61,81),friend.Eye+new V(61,61,97),0)};
        check(!scene.OpenColumn(friend.Eye)&&!PlaceStation(friend.Eye,0,friend),"real roof blocks landing");
        scene.Shelters=Array.Empty<ShelterWall>();
        string cause=StationProblem(friend.Eye,friend.Eye,friend);
        check(PlaceStation(friend.Eye,0,friend),"bot calls on clear ground "+cause+" "+friend.Eye);
        if(postsInPlay.Count==0)return;
        check(!PlaceStation(crew.Eye,0,crew)&&postsInPlay.Count==1,"one drop per pad");
        Time+=2;StationTick();
        foreach(var bot in new[]{crew,friend,crew})BotCall(bot,me);
        check(postsInPlay.Count==1&&(ct?postsInPlay[0].Driver==-1:postsInPlay[0].Driver==friend.Id),"owner goes first, no second operator");
        if(!ct)
        {
            postsInPlay[0]=postsInPlay[0] with{Driver=-1};
            Set(-54);
            AccessStation(me,true);
            check(chair==null,"cannot seat on standing infantry");
            chair=null;postsInPlay[0]=postsInPlay[0] with{Driver=-1};
            friend.Eye=Spot(-116);
            AccessStation(me,true);
            check(chair.HasValue,"one player on clear seat");
            CallKey('E');
        }
        if(!ct)
        {
            var empty=postsInPlay[0] with{Driver=-1,Claimant=crew.Id,ApproachBy=Time+.5};
            postsInPlay[0]=empty;
            crew.Health=0;StationTick();
            check(postsInPlay[0].Claimant<0&&postsInPlay[0].Driver<0,"dead claimant releases seat");
            crew.Health=100;friend.Eye=empty.Eye;postsInPlay[0]=empty;
            StationTick();Time+=.6;StationTick();
            check(postsInPlay[0].Claimant<0&&postsInPlay[0].Driver<0&&crew.StationRetry>Time,"blocked operator times out and backs off");
            postsInPlay[0]=empty with{Driver=friend.Id,Claimant=-1,Charge=1};
            SpendPulse(0,0);
        }
        else { Time=postsInPlay[0].Ends+.1;StationTick(); }
        check(postsInPlay[0].Fold>0&&postsInPlay[0].Driver<0&&!StationBody(friend.Eye,friend.Eye),"expired station has no occupant or collision");
        Time+=1.3;StationTick();
        check(postsInPlay.Count==0,"folded station removed");
        Set(-205);
        friend.Eye=Spot(0);crew.Eye=Spot(43);
        blocker.Health=0;blocker.DeadAt=Time;blocker.WaveDelay=14;blocker.Eye=friend.Eye;
        check(RestoreAt(me,blocker,1)&&Across(blocker.Eye,friend.Eye)>=32&&Across(blocker.Eye,crew.Eye)>=32,
            "revive beside helper, not inside");
        friend.Eye=Spot(0);crew.Eye=Spot(-80);blocker.Eye=Spot(150);
        peerBody=new Player(scene);peerBody.Place(scene,crew.Eye,Math.PI/2);seat=crew;
        for(int i=0;i<36;i++){peerBody.Move(scene,1,0,false,.04,225,false,false,this);crew.Eye=peerBody.Eye;}
        check(crew.Eye.X<=friend.Eye.X-31.95&&crew.Eye.X>Spot(-80).X+5,"room guest respects bodies without colliding with self");
        seat=null;peerBody=null;
        // A gun already occupied by the commander must be passed on foot.
        // Test a straight crossing, an idle ally in front of the shield, a
        // new landing on a soldier, an obstructed shoulder and an empty seat.
        Bots.Clear();Bots.Add(friend);
        friend.Enemy=false;friend.IsCt=ct;friend.Priority=friend.Goal=Spot(185);
        var gun=new Emplacement(Spot(0),ct,Time-2,Time+90,ct?-1:0,Math.PI/2,80){Landed=true};
        postsInPlay.Add(gun);
        Set(ct?-400:0);
        friend.Eye=Spot(-175);
        double minimum=500;
        for(int i=0;i<180&&friend.Eye.X<Spot(166).X;i++)
        {
            Time+=.04;
            if(!ClearGun(friend,.04))WalkBot(friend,me,.04,(friend.Goal-friend.Eye).Unit,179);
            minimum=Math.Min(minimum,Across(friend.Eye,gun.Eye));
        }
        check(friend.Eye.X>=Spot(166).X&&minimum>=37.99,$"walk past gun gap={minimum:F2}, end={friend.Eye}");
        friend.Eye=gun.Eye;
        for(int i=0;i<24;i++)ClearGun(friend,.04);
        check(Across(friend.Eye,gun.Eye)>=ShoulderGap,"leave the base after landing");
        if(!ct)
        {
            foreach(int sign in new[]{-1,1})
            {
                friend.Eye=Spot(42);
                crew.Eye=Spot(42,sign*34);Bots.Add(crew);
                var hold=friend.Priority;
                bool safe=true;
                for(int i=0;i<24;i++)
                {
                    var previous=friend.Eye;
                    ClearGun(friend,.04);
                    safe&=Across(friend.Eye,crew.Eye)>=31.99&&Across(friend.Eye,previous)<13;
                }
                check(safe&&(friend.Eye.Y-clear.Y)*sign<=-ShoulderGap&&friend.Priority==hold,"leave player muzzle past unblocked shoulder "+sign);
                Bots.Remove(crew);
            }
            friend.Eye=Spot(46);friend.IsCt=true;
            check(!ClearGun(friend,.04),"enemy does not give the gunner a free lane");
            friend.IsCt=false;friend.Eye=Spot(80);
            postsInPlay[0]=gun with{Heading=0};
            check(!ClearGun(friend,.04),"changed yaw releases former lane");
            postsInPlay[0]=gun with{Driver=friend.Id};friend.Eye=gun.Eye;
            check(!ClearGun(friend,.04),"operator keeps the seat");
            postsInPlay[0]=gun with{Driver=-1,Claimant=friend.Id};
            check(!ClearGun(friend,.04),"claimant can mount");
            postsInPlay[0]=gun with{Fold=Time,Driver=-1};
            check(!ClearGun(friend,.04),"folding station no longer pushes");
        }
        postsInPlay.Clear();
        foreach(int count in new[]{12,60})
        {
            Bots.Clear();
            for(int i=0;i<count;i++)
            {
                double offset=(i%2==0?1:-1)*(110+51*(i/12));
                Bots.Add(new Bot{Id=i+1,IsCt=i%2==1,Enemy=(i%2==1)!=ct,Eye=Spot(offset,((i/2)%6-2.5)*53),Goal=clear});
            }
            Set(-570);
            double separation=100;
            for(int i=0;i<88;i++)
            {
                Time+=.04;
                if(LargeBattle)AssembleMarch(.04,false);
                foreach(var bot in Bots)
                {
                    var aim=(clear-bot.Eye) with{Z=0};
                    if(aim.Length>15)WalkBot(bot,me,.04,aim.Unit,177);
                }
                for(int l=1;l<Bots.Count;l++)for(int k=0;k<l;k++)
                    separation=Math.Min(separation,Across(Bots[k].Eye,Bots[l].Eye));
            }
            check(separation>=31.99&&Bots.Count(b=>Across(b.Eye,clear)<136)>=Math.Min(count,10),
                $"crowd n={count} gap={separation:F2}");
        }
    }
}
