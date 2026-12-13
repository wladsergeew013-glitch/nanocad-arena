namespace CadDustLab;

public sealed partial class Combat
{
    internal enum Assignment { Guard, Reserve, Rotate, Carry, Escort, Split, Cross, Recover, Hold, Retake }
    private const double SwitchDelay=.24,BladeSpeed=288;
    private int destination,wing;
    private double ordersDue;
    private static int SectorOf(V pos)=>pos.Y<160?0:pos.Y>1180?1:-1;

    private void StartOrders()
    {
        if(!Demolition)return;
        // The opening is reproducible per seed. Vary it when the defense is ahead.
        int last=destination;
        destination=random.Next(2);
        if(RoundNumber>1&&CtWins>TWins&&destination==last)destination=1-last;
        wing=random.Next(2);
        int east=0,west=0;
        foreach(var b in Bots)
        {
            b.Post=b.IsCt?east++:west++;
            b.Crossed=false;b.WaitedAtSite=0;b.LastSeen=-100;b.LastKnown=default;
            b.AssignedSite=-1;b.LastOrder=-1;
        }
        RefreshOrders();
    }

    private void RefreshOrders()
    {
        ordersDue=Time+.18;
        // Only the attacking side has live carrier information. Defenders react
        // to the last report and the public planted objective.
        int side=SectorOf(lastEye);
        if(armed<0&&carrier==0&&side>=0)destination=side;
        int guardCount=0,primary=-1,secondary=-1,pickup=-1;
        double near=double.MaxValue,second=double.MaxValue,recovery=double.MaxValue;
        int left=-1,right=-1;
        foreach(var b in Bots)
        {
            if(!b.Alive)continue;
            if(!b.IsCt)
            {
                if(looseCharge is {} drop)
                {
                    double distance=(drop-b.Eye).Length;
                    if(distance<recovery){recovery=distance;pickup=b.Id;}
                }
                continue;
            }
            guardCount++;
            if((b.Post&1)==0){if(left<0)left=b.Id;}
            else if(right<0)right=b.Id;
            if(armed<0)continue;
            double d=(BombSite.Area(armed).Center-b.Eye).Length;
            if(d<near){second=near;secondary=primary;near=d;primary=b.Id;}
            else if(d<second){second=d;secondary=b.Id;}
        }
        if(guardCount>1&&(left<0||right<0))
            foreach(var b in Bots)
                if(b.IsCt&&b.Alive&&b.Id!=left&&b.Id!=right)
                {if(left<0)left=b.Id;else right=b.Id;break;}

        int support=0;
        double active=Time-freezeEnds;
        foreach(var b in Bots)
        {
            if(!b.Alive)continue;
            int post=b.Post;
            if(armed>=0)
            {
                bool enter=b.Id==primary||b.Id==secondary||b.IsCt&&roundEnds-Time<12;
                SetOrder(b,b.IsCt?Assignment.Retake:Assignment.Hold,armed,
                    enter?BombSite.Area(armed).Station(post+1):DefendSite(armed,2+post*2));
            }
            else if(b.IsCt)
            {
                int home=((b.Id==left?0:b.Id==right?1:post)+wing)&1;
                bool anchor=b.Id==left||b.Id==right;
                if(alertSite>=0&&Time>=respondAt+(post==2?0:.1*(1+post%4))&&Time<alertUntil&&(!anchor||guardCount<=2))
                {
                    // Keep the other approach watched until the plant is confirmed.
                    int slot=post==2?0:post>2?post-2:post;
                    SetOrder(b,Assignment.Rotate,alertSite,DefendSite(alertSite,2+2*slot));
                }
                else if(anchor)
                    SetOrder(b,Assignment.Guard,home,BombSite.Area(home).Station(1+((home+wing)%2)));
                else if(post==2)
                    SetOrder(b,Assignment.Reserve,-1,new V(2570,746,64.03));
                else
                    SetOrder(b,Assignment.Guard,home,DefendSite(home,post-1));
            }
            else if(b.Id==pickup&&looseCharge is {} spot)
                SetOrder(b,Assignment.Recover,SectorOf(spot),spot);
            else if(b.Id==carrier)
                SetOrder(b,Assignment.Carry,destination,BombSite.Area(destination).Station(b.Id));
            else
            {
                int slot=support++;
                // Cross the lower corridor once, then approach from the far side.
                // Timeouts also cover a blocked entrance or a late pickup.
                var passage=new V(2544,714,64.03);
                if((b.Eye-passage).Length<95||active>26)b.Crossed=true;
                if(slot%4==2&&!b.Crossed)
                    SetOrder(b,Assignment.Cross,destination,passage);
                else if(slot%4==1&&active<19+wing*3)
                    SetOrder(b,Assignment.Split,1-destination,DefendSite(1-destination,6));
                else SetOrder(b,Assignment.Escort,destination,DefendSite(destination,2+slot*2));
            }
        }
    }

    private void SetOrder(Bot b,Assignment order,int site,V goal)
    {
        if(b.LastOrder>=0&&b.Duty==order&&b.AssignedSite==site&&(b.Goal-goal).Length<4)return;
        b.Duty=order;b.AssignedSite=site;b.LastOrder=Time;
        if((b.Goal-goal).Length<4)return;
        b.Goal=goal;b.RepathAt=0;b.Avoid.Clear();b.Path.Clear();b.Waypoint=0;b.StuckTime=0;
    }

    private bool EvadeAtPost(Bot b)
    {
        if(b.Duty is Assignment.Carry or Assignment.Recover)return Time-b.ReactAt<1.4;
        if(b.Duty is Assignment.Rotate or Assignment.Retake)
        {
            // A close contact in the service corridor used to stall the reserve
            // until the end of the round. Move on after the first short exchange.
            if((b.Goal-b.Eye).Length>360||BombSite.At(b.Goal)==armed&&armed>=0)
                return Time-b.LastOrder<1.1&&Time-b.ReactAt<.8;
        }
        return true;
    }

    private double WatchDirection(Bot b)
    {
        V focus;
        if(Time-b.LastSeen<1.6)focus=b.LastKnown;
        else if(b.IsCt&&armed<0&&b.AssignedSite==alertSite&&reportedCharge is {} last)focus=last;
        else if(b.AssignedSite<0)focus=new V(2100,746,64);
        else
        {
            bool nearBase=b.IsCt?b.Post>=4&&b.Post%3==1:b.Post%3!=1;
            focus=b.AssignedSite==0?new V(nearBase?2130:892,b.Post%2==0?-1340:-960,232)
                :new V(nearBase?2064:1076,b.Post%2==0?2190:2770,64);
        }
        var dir=focus-b.Eye;
        return Math.Atan2(dir.X,dir.Y)+Math.Sin(Time*1.35+b.Id)*.58;
    }
    private string FoundryJob(Bot b)
    {
        string L(string a,string c)=>Language.Pick(a,c);
        if(b.Enemy)return b.IsCt?L("Защита","Defense"):L("Атака","Attack");
        return b.Duty switch
        {
            Assignment.Reserve=>L("Резерв","Reserve"),
            Assignment.Guard=>L("Пост ","Post ")+BombSite.Key(b.AssignedSite),
            Assignment.Rotate=>L("К точке ","Move ")+BombSite.Key(b.AssignedSite),
            Assignment.Carry=>L("Бомба","Carrier"),
            Assignment.Recover=>L("Подбор","Recover"),
            Assignment.Split=>L("Манёвр","Decoy"),
            Assignment.Cross=>L("Обход","Flank"),
            Assignment.Retake=>L("Возврат","Retake"),
            Assignment.Hold=>L("Контроль","Hold"),
            _=>L("Помощь","Support")
        };
    }
}
