namespace CadDustLab;
public sealed partial class Combat
{
    // Match the sweep in the shared first- and third-person meshes.
    private const double KnifeWindup=.37*10/24;
    private double? bladeAt;
    private double bladeYaw,bladePitch;
    private int bladeForm;
    private bool BeginCut(CameraPose camera)
    {
        bladeForm=Infiltrator?edgeKit:-1;
        bladeYaw=camera.Yaw;
        bladePitch=camera.Pitch;
        bladeAt=Time+(Infiltrator?Windup:KnifeWindup);
        nextShot=Time+(Infiltrator?Edges[edgeKit].Delay:Weapon.Interval);
        lastShot=Time;Shots++;
        if(!Infiltrator||edgeKit==0)leftEdge=!leftEdge;
        Cue(bladeForm switch{1=>Sound.Lance,2=>Sound.Cleaver,0=>Sound.Shard,
            _=>Armory.Report(Weapon,!Demolition&&Side<0)});
        return true;
    }

    private void ResolveCut(CameraPose camera)
    {
        if(bladeAt is not double at)return;
        // Switching weapon, entering a seat or dying cancels the swing.
        if(Dead||!CanFight||Driving||InSupport||MenuOpen||WeaponHidden||
           Weapon.Shape!="knife"||bladeForm!=(Infiltrator?edgeKit:-1))
        {bladeAt=null;return;}
        if(Time+1e-9<at)return;
        bladeAt=null;
        if(Time-at>.12)return;
        // Follow the moving attacker but do not redirect a committed
        // attack with a mouse flick. Resolve intersections on contact.
        var aim=new CameraPose(camera.Eye,bladeYaw,bladePitch);
        if(bladeForm>=0){Swipe(aim);return;}
        var direction=HeatDirection(aim);
        LastShotDirection=direction;
        var origin=aim.Eye;
        var hit=FirstContact(origin,origin+direction*Weapon.Range,Side,null,origin,null,1,1,true);
        if(hit.Fraction>=1||hit.Kind is MossTarget.Range or MossTarget.Ally)return;
        var point=origin+direction*(hit.Fraction*Weapon.Range);
        double damage=Weapon.Damage;
        bool electric=!Demolition&&Side<0;
        if(hit.Kind==MossTarget.Actor&&hit.Victim is {} victim)
        {
            electric|=victim.Vest>0;
            Hits++;
            Damage(victim,damage*(point.Z>hit.Eye.Z-10?2.5:1),true,point,source:origin);
        }
        else if(hit.Kind is MossTarget.Surface or MossTarget.Breach)
            AddImpact(new(point,Time,false){Normal=hit.Normal,Spark=hit.Vehicle!=null});
        else
        {
            var change=StrikeSolid(hit.Kind,hit.Id,hit.Vehicle,Side,Weapon,damage,true);
            if(change.Before>change.After&&hit.Kind is not (MossTarget.Hull or MossTarget.Station or MossTarget.Base))
                Confirm(change.Before-change.After,change.After==0);
        }
        CloseSound(electric?Sound.EdgeHit:Sound.Scrape,point,true);
    }

    // Melee and cloak effects should not mute a distant gun in the
    // same sector. A suit does not reveal a hidden actor downrange.
    private void CloseSound(Sound kind,V point,bool own=false,CombatSnapshot? listener=null)
    {
        if(!SoundOn||planning)return;
        bool field=kind is Sound.Cloak or Sound.Reveal;
        double range=field?155:435;
        var ear=listener?.PlayerEye??HearingEye;
        var delta=point-ear;
        double distance=own?0:delta.Length;
        if(distance>=range)return;
        double volume=(own?.69:field?.39:.85)*Math.Pow(1-distance/range,1.35);
        bool covered=!own&&distance>39&&scene.Trace(ear,point)<.988;
        if(covered)volume*=.21;
        if(volume<.012)return;
        double yaw=listener?.PlayerYaw??HearingYaw;
        var right=new V(Math.Cos(yaw),-Math.Sin(yaw),0);
        double pan=own?0:delta.Dot(right)/Math.Max(distance,56);
        if(Stepped==null){if(own)Cue(kind);return;}
        Stepped(new(kind,(float)volume,(float)Math.Clamp(pan,-.97,.97),covered?.18f:.97f,!own,
            Speed:(float)(1+.034*Math.Sin(Time*8.15+point.Y*.017))));
    }
}
