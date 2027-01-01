namespace CadDustLab;

// The ground footprint used in the map, warning and hit test is identical.
// Positions are world units (36 per metre) at the surface, not eye height.
public readonly partial record struct AirPass(int Id,int Side,V From,V To,bool Line,double At,V[] Impacts,int Done)
{
    internal const double AreaRadius=360,HalfWidth=180,Minimum=288,Maximum=1296;
    internal const double Warning=3.6;
    internal static double Span(V a,V b)
    {
        double x=b.X-a.X,y=b.Y-a.Y;
        return Math.Sqrt(x*x+y*y);
    }
    internal double Radius=>Line?HalfWidth:AreaRadius;
    internal V Nearest(V p)
    {
        var path=(To-From) with{Z=0};
        double length=path.Dot(path);
        return length==0?From:From+path*Math.Clamp((p-From).Dot(path)/length,0,1);
    }
    internal double Distance(V p)=>Span(p,Nearest(p));
    internal bool Valid(bool finished=false)=>Side is -1 or 1&&Impacts is {Length:>=1 and <=12}&&
        (finished?Done==Impacts.Length:Done>=0&&Done<Impacts.Length)&&double.IsFinite(At)&&double.IsFinite(From.Length)&&
        double.IsFinite(To.Length)&&Impacts.All(v=>double.IsFinite(v.Length));
}

public readonly record struct StrikeSelection(int Slot,TacticalView View,V? From,V? To,V? Hover,string Problem)
{
    public bool Blind {get;init;}=false;
    public int Redirect {get;init;}=default;
    public CruiserLeg? Course {get;init;}=default;
    internal bool Ready=>From.HasValue&&(Slot!=6||To.HasValue)&&string.IsNullOrEmpty(Problem);
    private const double DisplayScale=1.30;
    private static readonly V Mid=new(-285,-17,0);
    internal static V FromChart(V p)=>Mid+(p-TacticalView.Mid)*DisplayScale;
    internal static V OnChart(V p)=>TacticalView.Mid+(p-Mid)*(1/DisplayScale);
    internal static bool Submit(V p)=>p.X>=242&&p.X<=732&&p.Y>=-219&&p.Y< -148;
    internal static bool Cancel(V p)=>p.X>=242&&p.X<=732&&p.Y>=-287&&p.Y< -230;
}

public sealed partial record CombatSnapshot
{
    public AirPass[] Incoming {get;init;}=Array.Empty<AirPass>();
}

public sealed partial class Combat
{
    private sealed class AttackWave
    {
        public AirPass Path;
        public readonly Bot? Issuer;
        public readonly Dictionary<object,double> Force=new();
        public bool Warned,Heard;
        public AttackWave(AirPass path,Bot? issuer){Path=path;Issuer=issuer;}
        // One wave, one total damage ceiling per target, even on the
        // inside of a turn or where two overlapping charges detonate.
        public double Take(object target,double force,double limit)
        {
            double before=Force.GetValueOrDefault(target);
            double result=Math.Min(force,limit-before);
            if(result<=0)return 0;
            Force[target]=before+result;
            return result;
        }
    }
    private readonly List<AttackWave> attacks=new(4);
    private StrikeSelection strike;
    private int strikeSerial;
    private bool resolvingStrike;
    private V StrikeContact(V mark,int team)
    {
        var sky=mark with{Z=Math.Min(Scene.DropCeiling,mark.Z+244)};
        double t=FirstSolid(sky,mark,team).Fraction;
        return t>=1?mark:sky+(mark-sky)*t+new V(0,0,2.4);
    }
    private AirPass[] AirView()
    {
        if(attacks.Count==0)return Array.Empty<AirPass>();
        var paths=new AirPass[attacks.Count];
        for(int i=0;i<paths.Length;i++)
        {
            var p=attacks[i].Path;
            // Keep the aim fixed in the world. The falling charge meets the
            // roof of the current hull rather than vanishing into the ground.
            V[]? points=null;
            for(int j=p.Done;j<p.Impacts.Length&&p.When(j)-Time<=AirPass.Fall;j++)
            {
                V mark=p.Impacts[j],contact=StrikeContact(mark,p.Side);
                if(contact==mark)continue;
                points??=(V[])p.Impacts.Clone();
                points[j]=contact;
            }
            paths[i]=points==null?p:p with{Impacts=points};
        }
        return paths;
    }

    private void LeaveStrike(bool back)
    {
        strike=default;callPointer=default;callsOpen=back&&!MapOpen;
    }
    private bool StrikeKey(int key)
    {
        if(key is 'Q' or 27 or '0'||MapOpen&&key is 'M' or 'K'){LeaveStrike(false);return true;}
        if(key is KeyActions.PreviousWeapon or KeyActions.NextWeapon)
        {
            strike=strike with{View=strike.View.Resize(key==KeyActions.PreviousWeapon?1:-1,StrikeSelection.OnChart(callPointer))};
            AimStrike();
        }
        else if(key==8)strike=strike with{View=default};
        else if(key==13)CommitStrike();
        return true;
    }
    private void AimStrike()
    {
        var chart=StrikeSelection.OnChart(callPointer);
        V? hover=TacticalView.Contains(chart)?strike.View.At(chart):null;
        strike=strike with{Hover=hover};
        V? a=strike.From??hover;
        V? b=strike.Slot!=6?a:strike.To??(strike.From!=null&&strike.From!=hover?hover:null);
        bool blind=false;
        CruiserLeg? path=null;
        string reason=a==null?"":strike.Redirect>0?PlanCruiserOrder(a.Value,strike.Redirect,out path,out blind):
            StrikeProblem(strike.Slot,a.Value,b,Side,out blind);
        strike=strike with{Problem=reason,Blind=blind,Course=path};
    }
    private void StrikePointer(GameInput input)
    {
        if(input.Aim){LeaveStrike(true);return;}
        AimStrike();
        if(!input.Fire||mouseHeld)return;
        latchFire=true;
        if(StrikeSelection.Cancel(callPointer)){LeaveStrike(true);return;}
        if(StrikeSelection.Submit(callPointer)){CommitStrike();return;}
        if(strike.Hover is not V point)return;
        bool start=strike.Slot!=6||strike.From==null||strike.To!=null;
        strike=start?strike with{From=point,To=null}:strike with{To=point};
        AimStrike();
        if(strike.Problem.Length>0)
        {
            Cue(Sound.Locked);
            // An invalid endpoint should be correctable without losing
            // the start. Keep its reason while the cursor is over it.
            if(!start)strike=strike with{To=null};
            else strike=strike with{From=null};
        }
        else Cue(Sound.Panel);
    }
    private string StrikeProblem(int slot,V a,V? end,int side,bool observer=false)=>
        StrikeProblem(slot,a,end,side,out _,observer);

    private string StrikeProblem(int slot,V a,V? end,int side,out bool blind,bool observer=false)
    {
        if(slot==7)return CruiserProblem(a,side,out blind,observer);
        blind=false;
        bool line=slot==6;
        V b=line?end??a:a;
        var path=new AirPass(0,side,a,b,line,0,Array.Empty<V>(),0);
        string L(string ru,string en)=>Language.Pick(ru,en);
        double length=AirPass.Span(a,b),r=path.Radius;
        if(line&&end!=null&&(length<AirPass.Minimum||length>AirPass.Maximum))
            return L("Длина прохода от 8 до 36 м","Use a run of 8 to 36 m");
        if(Math.Min(a.X,b.X)-r<TacticalView.West||Math.Max(a.X,b.X)+r>TacticalView.East||
           Math.Min(a.Y,b.Y)-r<TacticalView.South||Math.Max(a.Y,b.Y)+r>TacticalView.North)
            return L("Зона выходит за край карты","Footprint crosses map edge");
        if(path.Distance(Strongholds.Position(false))<r+342||path.Distance(Strongholds.Position(true))<r+342)
            return L("Защищённая зона штаба","HQ protected zone");
        if(attacks.Count>=4||attacks.Any(w=>w.Path.Side==side&&w.Path.Distance(a)<r+w.Path.Radius))
            return L("Удар уже в пути","Strike already inbound");
        int count=Math.Max(1,(int)Math.Ceiling(length/108));
        for(int i=0;i<=count;i++)
        {
            V spot=a+(b-a)*((double)i/count);
            if(!blind&&!Intel(spot,side<0))blind=true;
            if(observer&&blind)return L("Нет разведки по маршруту","No sight along this route");
            if(!OpenAirSite(spot,out _))return L("Нет открытой площадки","Target is under cover");
        }
        return "";
    }
    private bool OpenAirSite(V hint,out V at)
    {
        at=default;
        if(!scene.TryGroundAt(hint,out var eye))return false;
        at=eye-new V(0,0,54);
        return scene.Trace(at,eye+new V(0,0,282))>=.999;
    }
    private void CommitStrike()
    {
        AimStrike();
        if(strike.Redirect>0){RedirectCruiser();return;}
        int slot=strike.Slot,ticket=slot==7?CallRules.CruiserPass:CallRules.StrikePass;
        if(!strike.Ready||(tickets&ticket)==0||!CanFight||Dead||Driving||!Progression)
        {Cue(Sound.Locked);return;}
        V a=strike.From!.Value,b=strike.To??a;
        if(!(slot==7?DispatchCruiser(a,null):DispatchStrike(slot,a,b,null))){Cue(Sound.Locked);return;}
        stock.Spend(ticket);
        LeaveStrike(false);latchFire=true;
        Cue(Sound.Order);
        if(slot==7)Show("Крейсер в пути   /   4 с","Cruiser inbound   /   4s");
        else Show("Удар подтверждён   /   3,6 с","Air support confirmed   /   3.6s");
    }
    private bool DispatchStrike(int slot,V a,V b,Bot? issuer)
    {
        int team=issuer==null?Side:issuer.IsCt?-1:1;
        if(slot is not (5 or 6)||StrikeProblem(slot,a,b,team,observer:issuer!=null)!="")return false;
        bool line=slot==6;
        if(!line)b=a;
        var hits=new List<V>(12);
        void Mark(V p){if(OpenAirSite(p,out var hit))hits.Add(hit);}
        if(line)
        {
            int steps=(int)Math.Ceiling(AirPass.Span(a,b)/126);
            for(int i=0;i<=steps;i++)Mark(a+(b-a)*((double)i/steps));
        }
        else
        {
            var axis=new AirPass(0,team,a,a,false,0,Array.Empty<V>(),0);
            for(int row=0;row<4;row++)
            {
                if(row==2)Mark(a);
                double angle=(7-2*row)*Math.PI/8;
                var mid=a+axis.Heading*(Math.Cos(angle)*AirPass.ClusterRing);
                var wing=axis.Wing*(Math.Sin(angle)*AirPass.ClusterRing);
                int sign=hits.Count%2==0?1:-1;
                Mark(mid+wing*sign);Mark(mid-wing*sign);
            }
        }
        if(hits.Count==0)return false;
        var path=new AirPass(++strikeSerial,team,a,b,line,Time+AirPass.Warning,hits.ToArray(),0);
        attacks.Add(new(path,issuer));
        JournalEvent(FormattableString.Invariant($"#{issuer?.Id??0}   {(line?"Проход":"Налёт")}   {a.X:0} {a.Y:0} → {b.X:0} {b.Y:0}"));
        return true;
    }

    private void StrikeTick(Player player)
    {
        if(!CanFight||!Progression){attacks.Clear();departing.Clear();return;}
        ExpireFlyovers();
        if(attacks.Count==0)return;
        for(int i=attacks.Count-1;i>=0;i--)
        {
            var wave=attacks[i];
            var pass=wave.Path;
            double near=pass.Distance(HearingEye);
            if(!wave.Warned&&near<pass.Radius+340)
            {
                wave.Warned=true;
                Cue(Sound.AirAlert);
            }
            if(!wave.Heard&&Time>=pass.Rush)
            {
                wave.Heard=true;
                WorldSound(Sound.Flyby,pass.Jet(pass.Rush+.42).Center,true,1.42f);
            }
            while(pass.Done<pass.Impacts.Length&&pass.When(pass.Done)<=Time)
            {
                V impact=StrikeContact(pass.Impacts[pass.Done],pass.Side);
                pass=pass with{Done=pass.Done+1};
                wave.Path=pass;
                ShellBurst(impact,pass.Side,true);
                resolvingStrike=true;
                try { StrikeDamage(wave,impact,player); }
                finally { resolvingStrike=false; }
            }
            if(pass.Done==pass.Impacts.Length){LeaveAirspace(pass);attacks.RemoveAt(i);}
        }
    }

    private void StrikeDamage(AttackWave wave,V hit,Player player)
    {
        var pass=wave.Path;
        bool local=pass.Side==Side,personal=wave.Issuer==null&&local;
        double Force(V center,double radius,Base? vehicle=null)
        {
            if(pass.Distance(center)>pass.Radius)return 0;
            double d=(center-hit).Length;
            if(d>=radius)return 0;
            var block=FirstSolid(hit,center,pass.Side);
            if(block.Fraction<.99999&&(vehicle==null||block.Vehicle!=vehicle))return 0;
            double u=d/radius;
            return Math.Min(1,1.27*(1-u*u));
        }
        const int cap=235;
        var cover=ExposedCover(hit,pass.Side,AirPass.ChargeRadius,cap);
        foreach(var b in Bots)
        {
            if(!b.Alive||b.Enemy!=local||b.Pilot)continue;
            double raw=Force(b.Eye-new V(0,0,24),AirPass.ChargeRadius);
            if(raw==0)continue;
            double amount=wave.Take(b,raw*cap,cap);
            if(amount==0)continue;
            Damage(b,amount,personal,b.Eye,wave.Issuer,"STRIKE",source:hit,shotModules:Module.None,impact:DamageType.Siege);
            if(!b.Alive&&wave.Issuer is {} actor){actor.Kills++;PayBot(actor,280);}
        }
        if(!local&&!Dead&&!Driving&&!landingPlayer)
        {
            double amount=wave.Take(player,Force(player.Eye-new V(0,0,24),AirPass.ChargeRadius)*cap,cap);
            if(amount>0)
            {
                HurtPlayer(amount,player,hit,DamageType.Siege,EndEffect.Burst);
                if(Dead&&wave.Issuer is {} actor)
                {actor.Kills++;PayBot(actor,280);Record(actor.Id,0,actor.IsCt,"STRIKE");}
            }
        }
        foreach(var unit in (local?rival:home).Vehicles)
        {
            if(unit.Unit==0||unit.Unit==3||unit.AirUntil>Time)continue;
            double amount=wave.Take(unit,Force(UnitCenter(unit),AirPass.VehicleRadius,unit)*170,205);
            if(amount>0)HitUnit(unit,amount,personal);
        }
        BlastCover(cover);
    }
}
