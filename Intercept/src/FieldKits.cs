namespace CadDustLab;

// The selector belongs to the local player. Only actual crates, field jobs
// and their costs enter the shared match state.
internal readonly record struct KitView(bool Available,bool Open,int Choice,V Pointer,
    double[]? Wait,V? Ground,string Issue,double OpenTime,bool Blocked)
{
    internal bool Placing=>Ground.HasValue;
    internal double? Construction {get;init;}=null;
    internal bool Assembling=>Construction.HasValue;
    internal CareWork? Care {get;init;}=null;
    internal bool Equipped {get;init;}=false;
    internal bool InHand=>Equipped||Placing||Assembling||Care!=null;
}

public sealed partial record CombatSnapshot
{
    internal KitView Tools {get;init;}
}

public sealed partial class Combat
{
    internal const int CachePrice=150,CacheEnergy=5;
    private const double ToolHold=.19;
    private bool ChoosingKit,placingKit,toolEquipped;
    private (V Cursor,V Pointer,TacticalView View)? beforeFieldBuild;
    private bool fieldBuild=>beforeFieldBuild.HasValue;
    private double toolHoldTime;
    private V toolPointer,kitGround;
    private string kitIssue="";

    // Match the existing 6/7/8/9 skills. 5 remains a tap action.
    private int HoverKit=>toolPointer.Length<31?-1:
        Math.Abs(toolPointer.X)>Math.Abs(toolPointer.Y)?(toolPointer.X>0?0:2):
        toolPointer.Y>0?1:3;
    private bool FieldKitAvailable=>Progression&&!IsGuest&&!Dead&&!Driving&&CanFight&&
        !InSupport&&!DroppingTube&&!MatchComplete&&!landingPlayer&&!MapOpen&&!callsOpen&&Menu<0;

    internal void CancelFieldKit()
    {
        CloseRing();toolEquipped=ChoosingKit=placingKit=false;toolHoldTime=0;toolPointer=default;kitIssue="";
    }

    private string KitProblem(int slot)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        if(slot==2)return "";
        if(slot==3&&Infiltrator)return L("Только ближний бой","Melee only");
        if(Time<toolReady[slot])return L("Готово через ","Ready in ")+
            (int)Math.Ceiling(toolReady[slot]-Time)+L(" с"," s");
        if(slot==3)return MineIssue(Side);
        if(TeamCredits<CachePrice)return L("Не хватает влияния","Need influence");
        if(home.Power<CacheEnergy)return L("Не хватает энергии","Need energy");
        var held=MaterialsHeld();
        return TeamCredits-CachePrice<held.Cash||home.Power-CacheEnergy<held.Energy||home.HQ.Metal<held.Metal
            ?L("Резерв инженера","Builder reserve"):"";
    }

    private KitView KitSnapshot()
    {
        if(!FieldKitAvailable)return default;
        bool open=ChoosingKit&&toolHoldTime>=ToolHold;
        int choice=open?HoverKit:classId;
        double[]? wait=null;
        if(open)
        {
            wait=new double[4];
            for(int i=0;i<4;i++)wait[i]=Math.Max(0,toolReady[i]-Time);
        }
        string problem=placingKit?kitIssue:open&&choice>=0?KitProblem(choice):"";
        return new(true,open,choice,toolPointer,wait,placingKit?kitGround:null,problem,
            toolHoldTime-ToolHold,Infiltrator||classId==3&&MineIssue(Side)!="")
        {
            Equipped=toolEquipped,
            Care=fieldCare?.View(this),
            Construction=classId==2&&!ChoosingKit&&toolSite is {} job&&toolTick==Time?
                ProgressAt(Side<0,job)/job.Duration:null
        };
    }

    // Consume a selection before movement and aiming, including the frame
    // that releases 5. A physical edge is required to reopen after a pause.
    private bool ReadFieldKit(ref GameInput input,double dt)
    {
        if(!FieldKitAvailable)
        {
            if(ChoosingKit||placingKit||toolEquipped)CancelFieldKit();
            return false;
        }
        var keys=input.Actions??Array.Empty<int>();
        if(toolEquipped)
        {
            if(input.Aim||keys.Contains(27))
            {
                CancelFieldKit();
                input=input with{Actions=null,Aim=false,RightHeld=false,Fire=false,UseHeld=false};
                return true;
            }
            if(keys.Any(k=>k!='E'&&k!='J'))
            {
                toolEquipped=false;
                input=input with{Fire=false,Middle=false,RightHeld=false};
            }
            else
            {
                // Keep E and movement live while holding a tool. Choosing or using it
                // must never discharge the gun under it, including a dual mount.
                bool deploy=input.Fire&&!input.UseHeld&&!mouseHeld&&!latchFire;
                input=input with{Fire=false,Middle=false,RightHeld=false};
                if(deploy)
                {
                    if(classId==2){toolEquipped=false;OpenFieldBuild();}
                    else
                    {
                        string error=KitProblem(1);
                        if(error.Length>0)Show(error,error);
                        else {toolEquipped=false;placingKit=true;noticeUntil=0;Cue(Sound.Order);}
                    }
                    return true;
                }
                return false;
            }
        }
        if(!ChoosingKit&&!placingKit)
        {
            if(!keys.Contains((int)'5'))return false;
            if(input.Score)
            {
                input=input with{Actions=keys.Where(k=>k!='5').ToArray()};
                return false;
            }
            if(!input.ToolHeld)return false;
            ChoosingKit=true;
        }
        bool cancel=input.Aim||keys.Contains(27);
        if(!cancel&&(input.Score||keys.Any(k=>k is 'M' or 'B' or 'H' or 'Q' or 'C' or 0x74 or KeyActions.LanguageKey)))
        {
            CancelFieldKit();
            input=input with{Actions=keys.Where(k=>k!='5').ToArray(),Fire=false,Aim=false,Middle=false,UseHeld=false,Dx=0,Dy=0};
            return true;
        }
        if(placingKit&&!cancel)
        {
            input=input with{Middle=false,UseHeld=false};
            if(keys.Length==0)return false;
            CancelFieldKit();
            input=input with{Actions=keys.Where(k=>k!='5'&&k!='E').ToArray(),Fire=false};
            return true;
        }
        bool click=input.Fire&&!mouseHeld&&!latchFire;
        double k=input.PointerScale>0?input.PointerScale:1;
        V motion=new(input.Dx*k,-input.Dy*k,0);
        bool held=input.ToolHeld;
        input=new GameInput(Duck:input.Duck);
        if(cancel){CancelFieldKit();return true;}
        bool opening=toolHoldTime<ToolHold;
        toolPointer+=motion;
        if(toolPointer.Length>186)toolPointer=toolPointer.Unit*186;
        if(held)toolHoldTime+=dt;
        if(opening&&held&&(HoverKit>=0||keys.Any(i=>i is >= '6' and <= '9' or KeyActions.NextWeapon or KeyActions.PreviousWeapon)))
            toolHoldTime=ToolHold;
        if(toolHoldTime<ToolHold)
        {
            if(!held){CancelFieldKit();FieldAbility();}
            return true;
        }
        if(opening){Scoped=false;noticeUntil=0;Cue(Sound.Panel);}
        foreach(int key in keys)
        {
            if(key is KeyActions.NextWeapon or KeyActions.PreviousWeapon)
            {
                int from=HoverKit<0?classId:HoverKit;
                int next=(from+(key==KeyActions.NextWeapon?3:1))%4;
                toolPointer=KitDirection(next)*158;
            }
            if(key is >= '6' and <= '9')toolPointer=KitDirection(key-'6')*158;
        }
        if(held&&!click)return true;
        int choice=HoverKit;
        CancelFieldKit();
        if(choice<0)return true;
        var problem=KitProblem(choice);
        if(choice==3&&problem.Length!=0){Show(problem,problem);return true;}
        SelectClass(choice);
        if(choice==2)OpenFieldBuild();
        else if(choice==3)FieldAbility();
        else if(problem.Length==0)
        {
            noticeUntil=0;placingKit=true;Cue(Sound.Order);
        }
        else Show(problem,problem);
        return true;
    }

    internal static V KitDirection(int id)=>id switch
    {
        0=>new(1,0,0),1=>new(0,1,0),2=>new(-1,0,0),_=>new(0,-1,0)
    };

    private void LeaveFieldBuild()
    {
        if(beforeFieldBuild is not {} saved)return;
        // An automatic focus on a work site must not replace the player's
        // deployment or support target with the site under construction.
        (cursor,pointer,mapView)=saved;
        beforeFieldBuild=null;
    }

    private void OpenFieldBuild()
    {
        // Prefer a nearby owned pad. Preview only. Neither selecting the
        // engineer nor opening the map assigns a worker or pays for a job.
        beforeFieldBuild=(cursor,pointer,mapView);
        OpenCommand();OpenDesk(Desk.Build);delegateWork=false;
        double best=double.MaxValue;
        bool available=false;
        int choice=2;
        V anchor=lastEye;
        void Consider(V point,int mode)
        {
            double d=Across(point,lastEye);
            if(available&&d>=best)return;
            cursor=point;buildMode=mode;
            bool ready=PreviewBuild(Language,out _,out _).Ready;
            if(!ready&&(available||d>=best))return;
            best=d;anchor=point;choice=mode;available=ready;
        }
        foreach(var s in sectors)
        {
            if(s.Owner!=Side||s.Contested)continue;
            Consider(s.Center,2);
            Consider(s.Center,1);
            Consider(s.Center,4);
        }
        foreach(var node in grid)
            if(node.Owner!=-Side&&Intel(node.Point,Side<0))Consider(node.Point,3);
        cursor=anchor;buildMode=choice;
        mapView=new TacticalView(2,0,0).CenterAt(cursor);
        pointer=mapView.Plot(cursor);LocatePointer();
    }

    private string KitLocation(Player player,out V floor)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        double height=player.Crouched?30:64;
        var ahead=new V(Math.Sin(player.Yaw),Math.Cos(player.Yaw),0);
        V target=player.Eye+ahead*Math.Clamp(height/Math.Max(.05,-Math.Tan(player.Pitch)),58,132)+BoxHeight-new V(0,0,height);
        floor=target-BoxHeight;
        if(!scene.TryWalk(target,default,out var stand,82)||Math.Abs(stand.Z-target.Z)>35)
            return L("Нет ровной опоры","No level ground");
        floor=stand-BoxHeight+new V(0,0,1.5);
        var center=floor+new V(0,0,13);
        if(scene.Trace(player.Eye,center)<.999)return L("Место за преградой","Site obstructed");
        for(int i=-1;i<=1;i+=2)
        for(int j=-1;j<=1;j+=2)
        {
            var edge=center+new V(i*21,j*15,0);
            if(scene.Trace(center,edge)<.999||scene.Trace(edge,edge-new V(0,0,22))>=1)
                return L("Нужна ровная площадка","Find level ground");
        }
        if(classId==3)
        {
            string busy=MineIssue(Side,floor);
            if(busy!="")return busy;
            if(scene.Trace(floor+new V(0,0,9),floor-new V(0,0,12),out var n)>=1||n.Z<.76)
                return L("Нужна ровная площадка","Find level ground");
        }
        return KitOccupancy(stand);
    }

    private string KitOccupancy(V stand)
    {
        string L(string a,string b)=>Language.Pick(a,b);
        var floor=stand-BoxHeight;
        if(ExtractorReserved(stand,19))return L("Площадка экстрактора","Extractor site");
        if(Strongholds.Reserved(stand,19))return L("Проход к ядру","Core approach");
        foreach(var s in sectors)
            if(Across(stand,s.Center)<60)return L("Рядом с башней","Tower site");
        foreach(var node in grid)
            if(Across(stand,node.Point)<56)return L("Площадка генератора","Generator site");
        foreach(var station in postsInPlay)
            if(Across(stand,station.Eye)<56)return L("Рядом станция","Station nearby");
        if(PodNearby(stand,CapsuleHull.Box))return L("Высадка капсулы","Incoming pod");
        foreach(var c in crates)
            if(Across(floor,c.Ground)<54&&Math.Abs(floor.Z-c.Ground.Z)<46)return L("Рядом ящик","Crate nearby");
        foreach(var b in Bots)
            if(b.Alive&&Across(b.Eye,stand)<40&&Math.Abs(stand.Z-b.Eye.Z)<80)return L("Здесь боец","Soldier in the way");
        for(int i=0;i<2;i++)
            foreach(var v in (i==0?home:rival).Vehicles)
                if(v.Unit>0&&Across(v.Position,stand)<Clearance(v.Unit)+24&&Math.Abs(stand.Z-v.Position.Z)<90)
                    return L("Рядом техника","Vehicle nearby");
        return "";
    }

    private void ConfirmFieldKit(Player body,GameInput input)
    {
        var obstruction=KitLocation(body,out kitGround);
        kitIssue=KitProblem(classId);
        if(kitIssue.Length==0)kitIssue=obstruction;
        if(!input.Fire||mouseHeld||latchFire)return;
        latchFire=true;
        if(kitIssue.Length==0&&(classId==3?PlaceMine(kitGround):DeployCache(kitGround,classId==1)))CancelFieldKit();
    }
}
