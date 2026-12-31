namespace CadDustLab;

public sealed partial class Combat
{
    // Use real game input and snapshots. The fixture controls the battle clock,
    // a friendly scout and a last-second crowd on the landing pad.
    internal void CheckTransfer(Player pilot,Action<string> save)
    {
        static void Require(bool ok,string part)
        {
            if(!ok)throw new InvalidOperationException("Deployment / "+part);
        }
        V site=new(-1144,973,64.03);
        void Key(int k)=>Advance(pilot,new GameInput(Actions:new[]{k}),.016);
        void Pointer(V point,bool down=false,bool right=false)
        {
            V delta=point-pointer;
            Advance(pilot,new GameInput(Dx:delta.X,Dy:-delta.Y,Fire:down,Aim:right),.016);
        }
        void Prepare()
        {
            RestartRound(pilot,true);
            autoEconomy=false;Time=freezeEnds+1;incomeAt=Time+30;
            Health=0;deadAt=Time-11;OpenCommand();
            var observer=Bots.First(x=>!x.Enemy);
            observer.Eye=site+new V(63,-97,0);
            home.Power=48;TeamCredits=1800;
            Pointer(CommandScreen.MapPoint(site),true);Pointer(CommandScreen.MapPoint(site));
            Require(deployIndex==5&&dropPin is {} p&&(p-site).Length<.01,"pin by click");
        }
        Prepare();
        Key('R');Pointer(CommandScreen.MapPoint(new V(1000,530,64)));Key('R');
        Require((DropMark-site).Length<.01,"no drift after orders");
        Pointer(CommandScreen.MapPoint(site),right:true);
        Require(dropPin==null,"remove pin");
        Pointer(CommandScreen.MapPoint(new V(2250,1200,64)));
        Require(FrontView().Issue.Length>0&&(FrontView().Available&32)==0,"fog");
        Pointer(CommandScreen.MapPoint(new V(-771,1052,64.03)));
        Require(FrontView().Issue.Length>0&&(FrontView().Available&32)==0,"roof");
        Pointer(CommandScreen.MapPoint(site),true);Pointer(CommandScreen.MapPoint(site));
        TeamCredits=200;
        Require(FrontView().Issue.Length>0&&(FrontView().Available&32)==0,"budget");
        TeamCredits=1800;
        Pointer(CommandScreen.MapPoint(new V(1300,620,64)));
        // The extra turret appears only after explicitly selecting the pod.
        V toggle=new(123,-95,0);
        Require(CommandScreen.OverSupport(toggle)&&deployIndex==5&&!armored,"pod turret toggle");
        Pointer(toggle,true);Pointer(toggle);
        Require(armored&&FrontView().Issue==""&&(FrontView().Available&32)!=0,"support selection: "+FrontView().Issue);
        int start=TeamCredits;double power=home.Power;
        save("pinned");
        Pointer(new V(282,-252,0),true);Pointer(new V(282,-252,0));
        Require(Dead&&Inbound.HasValue&&!MapOpen&&(Inbound.Value.Position-site).Length<1,"confirmed pin");
        Require(TeamCredits==start-Fare-GuardFee&&Math.Abs(home.Power-(power-GuardPower+.032*Generation(1)))<1e-6,"one payment");
        Key('M');Key(13);
        Require(!MapOpen&&pods.Count==1,"cannot double launch");
        double last=double.PositiveInfinity;
        for(int i=0;i<115;i++)
        {
            Advance(pilot,new GameInput(Score:true),.025);
            var view=RenderCamera(pilot);
            Require(Dead&&view.Eye.Z<last&&scene.Trace(site,view.Eye)>.999,"descent "+i+" "+view.Eye);
            Require(!score&&Math.Abs(view.Eye.Z-Inbound!.Value.Height(Time)-Inbound.Value.Position.Z)<1e-5,"match pod");
            last=view.Eye.Z;
            if(i==32)save("dropping");
            if(i==109)save("approach");
        }
        for(int i=0;i<7;i++)Advance(pilot,default,.025);
        Require(!Dead&&Inbound==null&&!MapOpen&&dropPin==null&&(pilot.Eye-site).Length<53,"live landing");
        Require(posts.Any(p=>p.Hull>0)&&Ready(0)>Time,"post and cooldown");
        save("landed");
        Prepare();
        Key('X');start=TeamCredits;power=home.Power;Key(13);
        Require(Inbound!=null&&armored,"second launch");
        Time=Inbound!.Value.Arrival-.01;
        for(int i=0;i<8;i++)Bots[i].Eye=site+Heading(i*Math.PI/4)*49;
        Advance(pilot,default,.02);
        Require(Dead&&Inbound==null&&MapOpen&&TeamCredits==start&&Math.Abs(home.Power-(power+.036*Generation(1)))<1e-6&&Ready(0)<=Time,"refund");
        Require(posts.Count==0&&pods.Count==0,"no post after abort");
        Require((FrontView().Available&32)==0&&FrontView().Issue.Length>0,"occupied exits on map");
        save("refunded");
        Key(13);Require(pods.Count==0&&TeamCredits==start,"no relaunch into crowd");
        Prepare();Key(13);Require(Inbound!=null&&!armored,"ordinary launch");
        RestartRound(pilot,true);
        Require(!landingPlayer&&pods.Count==0&&dropPin==null&&!Dead,"clean restart");
        ChangeTeam(Team.CT,pilot);Health=0;deadAt=Time-11;OpenCommand();
        Key('2');Require(deployIndex==0,"no human gate for machines");
        Key('5');Require(FrontView().Issue.Length>0&&(FrontView().Available&32)==0,"plant required");
    }
}
