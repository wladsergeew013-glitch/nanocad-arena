namespace CadDustLab;
public readonly record struct SiegeWave(V Origin,double Age)
{
    internal const double Radius=324,Duration=.84;
}
public sealed partial record CombatSnapshot
{
    public SiegeWave[] Slams {get;init;}=Array.Empty<SiegeWave>();
}
public sealed partial class Combat
{
    private readonly List<(V Point,double Time)> tremors=new();
    private SiegeWave[] Tremors()
    {
        if(tremors.Count==0)return Array.Empty<SiegeWave>();
        tremors.RemoveAll(t=>Time<t.Time||Time-t.Time>=SiegeWave.Duration);
        return tremors.Count==0?Array.Empty<SiegeWave>():tremors.Select(t=>new SiegeWave(t.Point,Time-t.Time)).ToArray();
    }
    private void BastionPulse()
    {
        if(!WalkingRig||!CanFight||EntryLeft>0||home.AirUntil>Time)return;
        if(!BeginSlam(home,true))
        {
            if(home.GearSet.Left.Kind!=0&&home.GearSet.Right.Kind!=0)
                Show("Для удара по земле нужна клешня","Ground slam needs a power claw");
            else if(home.SlamReady<=Time)Show("Клешня занята","Claw busy");
        }
    }

    private bool BeginSlam(Base b,bool personal)
    {
        if(b.SlamReady>Time)return false;
        for(int i=1;i<=2;i++)
        {
            var s=b.Servos[i-1];
            if(b.GearSet.At(i).Kind!=0||s.Punch||s.Next>Time)continue;
            s.SlamStart=Time;s.SlamPending=true;s.Personal=personal;
            s.Next=Time+RamStroke.Duration;s.TapUntil=0;s.State=DriveTracking.Ready;
            b.SlamReady=Time+RamStroke.Reset;
            VehicleVoice(Sound.ServoLoad,UnitCenter(b),personal,true);
            return true;
        }
        return false;
    }
    private void QuakeTick(Base b,int slot,Player player)
    {
        var s=b.Servos[slot-1];
        if(!s.SlamPending||Time-s.SlamStart<RamStroke.Hit)return;
        s.SlamPending=false;
        if(b.Unit!=4||b.Hull<=0||b.GearSet.At(slot).Kind!=0)return;
        var frame=FrameFor(b,false);
        V root=Hardpoint.Turn(Hardpoint.Center(4,false,slot),b.Course);
        V elbow=frame.World(root);
        V strike=frame.World(root+Hardpoint.Direction(b.Course,RamStroke.Incline)*RamStroke.Contact);
        V floor=strike with{Z=scene.RoadLevel(strike)-64+3.5};
        if(Math.Abs(floor.Z-strike.Z)>46)floor=strike;
        var obstruction=FirstSolid(elbow,floor,1,ignore:b);
        var center=elbow+(floor-elbow)*Math.Max(0,obstruction.Fraction-.036);
        if(tremors.Count>=8)tremors.RemoveAt(0);
        tremors.Add((center,Time));
        VehicleVoice(Sound.PowerFist,center,s.Personal,true);
        WorldSound(Sound.ShellImpact,center,true);
        AddImpact(new(center,Time,false){Normal=new V(0,0,1),Spark=true});
        CrushArea(b,center,s.Personal,b.GearSet.At(slot).Boost,player);
    }

    private void CrushArea(Base b,V center,bool personal,double boost,Player player)
    {
        const double radius=SiegeWave.Radius;
        // Gather against the intact defences. All sections of a structure share
        // one HP pool, so only its nearest exposed face can take this blow.
        var damage=new Dictionary<(MossTarget kind,int id),double>();
        double Reach(V q)
        {
            V d=q-center;
            return Math.Abs(d.Z)>102?0:Math.Max(0,1-d.Dot(d)/(radius*radius));
        }
        void Surface(MossTarget what,int slot,V q,double power)
        {
            double force=power*Reach(q)*boost;
            if(force<=0)return;
            var hit=FirstSolid(center,q,1,ignore:b);
            if(hit.Fraction<.999&&(hit.Kind!=what||hit.Id!=slot))return;
            if(force>damage.GetValueOrDefault((what,slot)))damage[(what,slot)]=force;
        }
        foreach(var wall in scene.Shelters)
            if(wall.Side<0&&endurance[wall.Slot]>0)Surface(MossTarget.Facility,wall.Slot,NearestFace(wall,center),615);
        foreach(var t in sectors)
            if(t.Owner==-1&&t.Hull>0)Surface(MossTarget.Flag,t.Id,t.Center,250);
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var post=postsInPlay[i];
            if(post.East&&post.Active(Time))Surface(MossTarget.Station,i,post.Eye,405);
        }
        if(factory is {} spot)Surface(MossTarget.Factory,0,NearestFace(AssemblyHull(spot),center),305);
        var covers=ExposedCover(center,1,radius,510*boost,ignore:b);
        var vehicles=new List<(Base Unit,double Pressure)>();
        foreach(var unit in BaseFor(true).Vehicles)
        {
            if(unit.Unit==0||unit.AirUntil>Time||InFlight(unit))continue;
            V target=UnitCenter(unit);
            double power=Reach(target);
            if(power<=0)continue;
            var barrier=FirstSolid(center,target,1,ignore:b);
            if(barrier.Fraction>=.999||barrier.Vehicle==unit)vehicles.Add((unit,245*power*boost));
        }
        double Infantry(V eye)
        {
            V chest=eye-new V(0,0,24);
            double strength=Reach(chest);
            return strength>0&&FirstSolid(center,chest,1,ignore:b).Fraction>=.999?strength:0;
        }
        bool recorded=false;
        foreach(var bot in Bots)
        {
            if(!bot.Alive||!bot.IsCt||bot.Pilot)continue;
            double power=Infantry(bot.Eye);
            if(power<=0)continue;
            if(personal&&!recorded){recorded=true;Hits++;}
            bot.DisruptedUntil=Math.Max(bot.DisruptedUntil,Time+2.9*power);
            Damage(bot,245*boost*power,personal,bot.Eye-new V(0,0,24),item:"BASTION",source:center,
                impact:DamageType.Standard,shotModules:Module.None);
        }
        double powerOnFoot=Side<0&&!Dead&&!Driving&&!landingPlayer?Infantry(player.Eye):0;
        if(powerOnFoot>0)
        {
            HurtPlayer(245*powerOnFoot*boost,player,center,DamageType.Standard,EndEffect.Burst);
            if(Dead){FocusVehicle(b,Language.Pick("Ударная волна","Shock wave"));Record(-1,0,false,"BASTION");}
        }
        foreach(var (unit,loss) in vehicles)HitUnit(unit,loss,personal);
        int broken=0;
        foreach(var (surface,value) in damage)
        {
            var change=StrikeSolid(surface.kind,surface.id,null,1,Kits["comet"],value,personal);
            if(change.Before>0&&change.After==0)broken++;
        }
        BlastCover(covers);
        if(personal&&broken>0)Show($"Пролом    /    Разрушено   {broken}",$"Breach    /    Destroyed   {broken}");
        JournalEvent(FormattableString.Invariant($"Бастион   Удар по земле   {center.X:0} {center.Y:0}   Разрушено {broken}"));
    }
}
internal static partial class WorldArt
{
    private static IEnumerable<Patch> SiegeRing(Scene scene,SiegeWave wave)
    {
        const int steps=48;
        double age=Math.Clamp(wave.Age/SiegeWave.Duration,0,1);
        double radius=12+(SiegeWave.Radius-12)*(1-Math.Pow(1-age,3));
        int bright=(int)(236*Math.Min(1,(1-age)*1.66));
        V center=wave.Origin;
        V At(int i)=>new(Math.Cos(i*Math.Tau/steps),Math.Sin(i*Math.Tau/steps),0);
        V Bed(V dir,double distance)
        {
            V q=center+dir*distance;
            return q with{Z=Math.Clamp(scene.RoadLevel(q)-59,center.Z-20,center.Z+22)};
        }
        var prev=At(0);
        for(int i=1;i<=steps;i++)
        {
            var next=At(i);
            V a=Bed(prev,radius),b=Bed(next,radius);
            if(scene.Trace(center+Z*14,(a+b)*.5+Z*14)>.999)
            {
                double height=(7+2*(i%4))*(1-age)+1;
                yield return new Patch(new[]{a,b,b-next*24,a-prev*24},0xFF7238,FaceId:-5961){Opacity=(byte)(bright*.58)};
                yield return new Patch(new[]{a,b,b+Z*height,a+Z*height},0xFFDA76,FaceId:-5961){Opacity=(byte)bright};
                yield return new Patch(new[]{a+Z*height,b+Z*height,b+Z*(height+3),a+Z*(height+3)},0xFFF9E3,FaceId:-5961){Opacity=(byte)bright};
                if(i%2==1)
                {
                    var q=Bed(next,radius*(.42+.05*(i%9)))+Z*(Math.Sin(age*Math.PI)*(17+13*(i%5)));
                    yield return new Patch(new[]{q,q+prev*7+Z*4,q-next*8-Z*5},i%3==0?0xF9B851:0x754533,FaceId:-5961){Opacity=(byte)bright};
                    yield return new Patch(new[]{a,b,a-prev*16+Z*height*3.5},0xE79761,FaceId:-5961){Opacity=(byte)(bright*.49)};
                }
            }
            prev=next;
        }
    }
}
