namespace CadDustLab;
public sealed partial class Combat
{
    internal void CheckOrders(Player player,string folder,Action<string> save)
    {
        static void Require(bool ok,string name){if(!ok)throw new InvalidOperationException("Command: "+name);}
        RestartRound(player);
        var allies=Squad().ToArray();
        var roadStart=new V(-1190,672,64.03);
        var roadEnd=new V(-378,672,64.03);
        var normal=scene.Navigation.Path(roadStart,roadEnd);
        var where=normal[normal.Count/2];
        NoteLoss(false,where);NoteLoss(false,where);
        var detour=scene.Navigation.Path(roadStart,roadEnd,null,westRoutes.At(Time));
        Require(detour.Count>0&&!detour.SequenceEqual(normal)&&detour[^1]==normal[^1],"alternative route");
        Require(eastRoutes.At(Time)==null&&westRoutes.At(Time+17)==null,"loss expiry and faction isolation");
        var a=allies[0];var b=allies[1];var c=allies[2];
        a.Eye=new(-930,685,64.03);b.Eye=new(-685,699,64.03);
        c.Eye=new(-313,702,64.03);
        void Key(char k,bool shift=false,bool control=false)=>Advance(player,new GameInput(Walk:shift,Duck:control,Actions:new[]{(int)k}),.016);
        void Mouse(V p,bool press=false,bool right=false,bool shift=false,bool ctrl=false)
        {
            var diff=CommandScreen.MapPoint(p)-pointer;
            Advance(player,new GameInput(Dx:diff.X,Dy:-diff.Y,Fire:press,Aim:right,Walk:shift,Duck:ctrl),.016);
        }
        Key('M');
        Mouse(new V(-1030,550,64),true);Mouse(new V(-600,842,64),true);
        Require(Field.BoxStart.HasValue&&rally==null,"drag clears no goals");save("box");
        Mouse(new V(-600,842,64));
        Require(direct&&Picked(a)&&Picked(b)&&!Picked(c)&&!Field.BoxStart.HasValue,"two units by drag");
        Key('3',control:true);Require(Picked(c),"toggle member");Key('3',control:true);
        Mouse(Sector.Location(0),right:true);
        Require(a.Priority!=null&&b.Priority!=null&&c.Priority==null&&a.Tasks[0].Flag==0,"right click to A");
        Mouse(new V(-644,970,0));Key('B',true);
        Require(a.Tasks[1].Window>=0&&b.Tasks[1].Window>=0&&a.Tasks[1].Window!=b.Tasks[1].Window,"different cover");
        Mouse(grid[1].Point,right:true,shift:true);
        Require(a.Tasks[2].Node==1&&b.Tasks[2].Node==1,"economy order");
        Mouse(Sector.Location(2),right:true,shift:true);
        Require(a.Tasks.Count==4&&b.Tasks.Count==4&&c.Tasks.Count==0,"queue size");save("route");
        Mouse(Sector.Location(3),right:true,shift:true);
        Mouse(Sector.Location(1),right:true,shift:true);
        Require(b.Tasks.Count==5&&b.Tasks[4].Flag==3,"cap");
        a.Eye=a.Goal;
        sectors[0]=new(0,0,.8,false);
        StepTasks(a);Require(a.Tasks.Count==5,"waiting for capture");
        sectors[0]=new(0,1,1,true);
        StepTasks(a);Require(a.Tasks.Count==5,"disputed flag");
        sectors[0]=new(0,1,1,false);
        StepTasks(a);Require(a.Tasks.Count==4&&b.Tasks.Count==5&&a.Watch>=0,"independent steps");
        a.Eye=a.Goal;StepTasks(a);Time+=3.8;StepTasks(a);
        Require(a.Tasks.Count==4,"hold interval");Time+=.25;StepTasks(a);
        Require(a.Tasks.Count==3,"end hold");
        a.Eye=a.Goal;grid[1]=grid[1] with{Tier=1,Owner=-1};StepTasks(a);
        Require(a.Tasks.Count==3,"node defended");
        grid[1]=grid[1] with{Tier=0,Owner=0};StepTasks(a);Require(a.Tasks.Count==2,"node clear");
        Key('X');Require(a.Priority==null&&b.Priority==null&&a.Tasks.Count==0&&b.Tasks.Count==0,"cancel orders");
        Key('1');Mouse(Sector.Location(2),right:true);Key('0');Mouse(Sector.Location(3),right:true);
        Require(a.Tasks[0].Flag==2&&rally==Sector.Location(3),"personal outranks global");
        Key('1');Key('X');Key('0');Key('X');
        Key('1');Mouse(grid[0].Point,right:true);
        a.Eye=a.Goal+new V(51,0,0);
        Require(!AtGoal(a),"keep the generator pad clear");
        Key('X');Key('0');
        var guard=allies.First(x=>x.Role==1);
        Decide(guard);Require(guard.Watch>=0,"guard at safe flag "+guard.Goal+" "+guard.Role+" "+sectors[0].Owner);
        guard.Eye=guard.Goal;sectors[0]=sectors[0] with{Contested=true};Decide(guard);
        Require(guard.Watch<0&&guard.Goal==Sector.Location(0),"leave window on alert");
        Key('R');Key('M');
        // When an automatic call succeeds it is for a waiting bot, even when
        // the human commander happens to be waiting to deploy as well.
        Health=0;OpenCommand();
        var site=new V(-1144,973,64.03);
        var observer=allies[1];observer.Eye=site+new V(63,-97,0);
        Time=freezeEnds+1;
        c.Health=0;c.DeadAt=Time;c.WaveDelay=10;
        int balance=TeamCredits;
        planning=true;
        try
        {
            Require(CheckPad(site,out _)==PadStatus.Open,"visible pad for squad");
            Deploy(false,site,true);
            Require(pods.Count==0&&TeamCredits==balance,"no early pod before the wave");
            Time=c.DeadAt+c.WaveDelay-DropPod.Duration;
            Deploy(false,site,true);
        }
        finally{planning=false;}
        Require(MapOpen&&!landingPlayer&&pods.Count==1&&pods[0].Id==c.Id&&TeamCredits==balance-Fare,
            $"pod for ally only ({Snapshot().Notice})");
        Require(Dead,"commander must choose spawn");Key('R');Key('2');Mouse(Sector.Location(2),right:true);
        Require(b.Tasks.Count==1&&b.Tasks[0].Flag==2,"dead commander");
        RestartRound(player,true);
        Require(Bots.All(x=>x.Tasks.Count==0)&&selectedMask==0&&dragOrigin==null,"clear match orders");
        // Walk the route in the live simulation, including a real capture and arrival inside.
        Bots.RemoveAll(bot=>bot!=a);
        a.Eye=new V(-920,672,64.03);
        RecordMatches("EXE",Path.Combine(folder,"squad"));
        Key('M');Key('R');Key('1');Mouse(Sector.Location(0),right:true);
        Mouse(new V(-637,957,64));Key('B',true);
        Mouse(new V(-1178,1080,64),right:true,shift:true);
        bool inHall=false,secured=false;
        double start=Time,arrival=0;
        for(int i=0;i<620;i++)
        {
            Advance(player,default,.08);
            if(a.Tasks.Count==2)
            {
                Require(sectors[0].Owner==1,"left an uncaptured sector");
                secured=true;
                if(Posted(a)&&!inHall){arrival=Time;inHall=true;save("watch");}
            }
            if(a.Tasks.Count==1&&AtGoal(a))break;
        }
        EndRecording();
        Require(secured&&inHall&&Time-arrival>=3.7&&a.Tasks.Count==1&&AtGoal(a),
            $"march {Time-start:F1}s / {a.Eye} to {a.Goal} / tasks {a.Tasks.Count}, occupied {inHall}");
    }
}
