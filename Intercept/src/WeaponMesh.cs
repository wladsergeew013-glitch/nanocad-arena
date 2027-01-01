namespace CadDustLab;

// Coordinates in the operator's frame. Y points at the target, X to the right,
// Z upwards. The same parts feed all cameras. Lod removes detail, never a socket.
internal enum Mechanism : byte { Fixed, Rotor, Slide, Pump, Bolt, Cell, Jet, Knife }
internal enum Stock : byte { Both, Shoulder, Link, FactorySight, Magazine }

public readonly record struct WeaponMotion(double Rotor,double Kick,double Cycle)
{
    internal static WeaponMotion At(WeaponSpec model,double seconds,double trigger)
    {
        if(trigger<=0)return default;
        double spin=model.Shape=="rotor"?Math.Floor(seconds*48)%8*Math.PI/16:0;
        double count=model.Shape=="knife"?24:4;
        double step=Math.Clamp(Math.Ceiling(trigger*count)/count,0,1);
        return new(spin,step,Math.Sin(step*Math.PI));
    }

    internal V Apply(V v,Mechanism drive)
    {
        if(drive==Mechanism.Rotor&&Rotor!=0)
            return new(v.X*Math.Cos(Rotor)-v.Z*Math.Sin(Rotor),v.Y,v.Z*Math.Cos(Rotor)+v.X*Math.Sin(Rotor));
        return drive switch
        {
            Mechanism.Slide=>v-new V(0,1.22*Kick,0),
            Mechanism.Pump=>v-new V(0,2.1*Cycle,0),
            Mechanism.Bolt=>v-new V(0,1.66*Cycle,0),
            Mechanism.Cell=>v+new V(Math.Sign(v.X)*.55*Cycle,0,.2*Kick),
            Mechanism.Jet=>v+new V(0,.65*Cycle,0),
            _=>v
        };
    }
}

internal readonly record struct WeaponPiece(V A,V B,V Across,double Width,double Depth,int Color,
    double Tip,byte Corners,int Detail,Mechanism Motion,Stock Stock);

internal sealed partial class WeaponMesh
{
    internal const int Black=0x101A28, Seal=0x202E40, Alloy=0x496278, Iron=0x344557,
        Plate=0x9EB7C4, Frost=0xDCF2EF, Copper=0xDA783E, Brass=0xFFC668, Lamp=0x80F7E5;
    private static readonly V X=new(1,0,0),Y=new(0,1,0),Z=new(0,0,1);
    private readonly List<WeaponPiece> pieces=new(66);
    private readonly int c,trim,signal;
    private readonly WeaponSpec gun;
    internal readonly WeaponPiece[] Parts;
    internal readonly double Center;
    internal V Mouth {get;private set;}
    internal V Rest {get;private set;} // contact under the handguard
    internal double Radius {get;private set;}
    internal V FeedRoot {get;private set;}
    private void MagazineParts(int start,V root)
    {
        FeedRoot=root;
        for(int i=start;i<pieces.Count;i++)pieces[i]=pieces[i] with{Stock=Stock.Magazine};
    }
    internal V FeedPoint {get;private set;}
    internal double FeedWidth {get;private set;}
    internal Module ValidSights(Module m)=>Mounts.Allows(gun,m&Mounts.Optics)?m:m&~Mounts.Optics;
    internal double FrontPost {get;private set;}
    internal bool OpenSights=>!Blade&&!IntegralScope&&gun.Id!=Icebreaker.Id&&gun.Shape!="sniper";
    internal double Sight {get;private set;}
    internal double Height {get;private set;}
    internal readonly double GroundClearance;
    internal double Length {get;private set;}
    internal bool Collective {get;}
    // Anchor in weapon coordinates for both cameras. Keep fingers ahead of the magazine.
    internal V VerticalRoot=>new(0,Math.Max(Rest.Y+.85,FeedRoot.Y+5.25),Rest.Z+.24);
    internal V AngledHold=>Rest+new V(-.34,-.6,-1.56);
    internal V LauncherRoot=>new(0,Math.Max(13,Math.Min(Rest.Y-.89,Mouth.Y-9.67)),-Radius-1.42);
    internal bool IntegralScope=>gun.Id=="aug";
    internal const double IlosAxis=4.56;
    internal double LensLine=>IntegralScope?(Collective?4.33:IlosAxis):Sight+2.35;
    internal bool Pistol=>gun.Category==1;
    internal bool Blade=>gun.Category==0;
    internal bool Heavy=>gun.Category==5;
    internal bool Hip=>!Collective&&gun.Id is "cyclone" or "aurora";
    internal bool SideGrip=>Hip&&gun.Id=="aurora";
    // Palette choices are finite, including for network clients.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string,int,bool),WeaponMesh> Models=new();
    internal static WeaponSpec Resolve(string id)=>id==Icebreaker.Id?Icebreaker:Combat.Kits[id];
    internal static WeaponMesh Get(WeaponSpec spec,int paint=0,bool collective=false)
        =>Models.GetOrAdd((spec.Id,Math.Clamp(paint,0,3),collective),static k=>new(Resolve(k.Item1),k.Item2,k.Item3));

    private WeaponMesh(WeaponSpec spec,int paint,bool collective)
    {
        gun=spec;
        Collective=collective;
        c=KitArt.Color(spec,paint);
        trim=spec.Id==Icebreaker.Id?Copper:KitArt.Enamel(spec with{Color=c});
        signal=KitArt.Signal(spec);
        if(collective)
        {
            signal=Armory.Collective(spec.Id).Light;
            c=paint==0?0xB6CFD6:c;
            trim=0x197C87;
            Emitters();
        }
        else switch(spec.Id)
        {
            case "m3":Ram();break;
            case "xm1014":Gate();break;
            case "mp5":Swift();break;
            case "ump45":SwiftHeavy();break;
            case "tmp":Wren();break;
            case "vesper":Vesper();break;
            case "galil":StrutRifle();break;
            case "ak47":Ember();break;
            case "m4a1":Delta();break;
            case "aug":Ilos();break;
            case "kite":Kite();break;
            case "scout":SpanLight();break;
            case "awp":SpanHeavy();break;
            case "orion":Orion();break;
            case "cyclone":Rotor();break;
            case "aurora":Torch();break;
            case "knife":UtilityBlade();break;
            case "icebreaker":Launcher();break;
            case "salvo":Salvo();break;
            case "glock":case "usp":case "deagle":case "arc":Sidearm();break;
            case "m249":Weld();break;
            case "comet":Comet();break;
            case "moss":Moss();break;
            case "phase":Phase();break;
            default:throw new ArgumentOutOfRangeException(nameof(spec),spec.Id,null);
        }
        if(!Blade)
        {
            if(!Pistol&&!collective&&!Hip)
            {
                Strut(P(14,-1),P(12,-7.2),X,1.26,1.65,Seal,.85,0,Stock.Shoulder);
                Strut(P(12.1,-6.9),P(11.9,-7.6),X,1.42,1.72,Alloy,1,1,Stock.Shoulder);
            }
            // Hard point for the Collective forearm, independent of civilian grip geometry.
            double rad=Pistol?2.45:Heavy?4.7:3.35;
            Tube(7,12.5,rad,Black,z:-1.1,tip:.87,mount:Stock.Link);
            Tube(8.5,10,rad+.24,0xC4E4DF,z:-1.1,level:1,mount:Stock.Link);
            Tube(11,11.55,rad*.96,Lamp,z:-1.1,level:1,mount:Stock.Link);
        }
        if(FeedWidth==0)
        {
            FeedPoint=Collective?P(10,-1.47-(Pistol?2.45:Heavy?4.7:3.35)):
                Pistol?P(10.9,-7.42):P(15,-Math.Max(2.6,Radius));
            FeedRoot=FeedPoint;
            FeedWidth=Collective||Heavy?Radius*.94:Pistol?1.55:1.88;
        }
        Parts=pieces.OrderBy(p=>p.Detail).ToArray();
        double start=Parts.Where(p=>p.Stock!=(collective?Stock.Shoulder:Stock.Link)).Min(p=>Math.Min(p.A.Y,p.B.Y));
        Length=Mouth.Y-start;
        Center=start+Length*.5;
        Height=Parts.Max(p=>Math.Max(p.A.Z,p.B.Z)+p.Depth*Math.Max(1,p.Tip));
        // Keep the entire optical channel above the highest moving piece.
        // In particular a stock optic must not cover an additional focus frame.
        Sight=Math.Max(Sight,Height+.68);
        // On the ground the left flank touches the floor. Axial parts
        // (feed discs, trunnions) have their radius in the other two axes.
        foreach(var p in Parts)
        {
            if(p.Stock==Stock.Link)continue;
            var z=(p.B-p.A).Unit;
            var y=z.Cross(p.Across).Unit;var x=y.Cross(z);
            double rim=Math.Abs(x.X)*p.Width+Math.Abs(y.X)*p.Depth;
            GroundClearance=Math.Max(GroundClearance,Math.Max(rim-p.A.X,rim*p.Tip-p.B.X));
        }
        pieces.Clear();pieces.TrimExcess();
    }
    private void Dock(double end,double reach,double support,double width,double sight,double z=0)
    {
        Mouth=P(end,z);Rest=P(reach,-support);Radius=width;Sight=sight;
    }
    private static V P(double d,double z=0,double x=0)=>new(x,d,z);
    private void Strut(V a,V b,V across,double width,double depth,int color,double tip=1,int level=0,
        Stock mount=Stock.Both,Mechanism drive=Mechanism.Fixed,byte sides=4)
        =>pieces.Add(new(a,b,across,width,depth,color,tip,sides,level,drive,mount));
    private void Box(double start,double end,double z,double width,double height,int color,
        double x=0,double tip=1,int level=0,Mechanism drive=Mechanism.Fixed,Stock mount=Stock.Both)
        =>Strut(P(start,z,x),P(end,z,x),X,width,height,color,tip,level,mount,drive);
    private void Shell(double start,double end,double z,double width,double height,int color,
        double x=0,double tip=1,int level=0,Mechanism drive=Mechanism.Fixed,Stock mount=Stock.Both)
        =>Strut(P(start,z,x),P(end,z,x),X,width,height,color,tip,level,mount,drive,8);
    private void Tube(double start,double end,double radius,int color,double z=0,double x=0,
        double tip=1,int level=0,Mechanism drive=Mechanism.Fixed,Stock mount=Stock.Both)
        =>Strut(P(start,z,x),P(end,z,x),X,radius,radius,color,tip,level,mount,drive,10);
    private void Disc(double d,double z,double x,double length,double radius,int color,
        double tip=1,int level=1,Mechanism drive=Mechanism.Fixed)
        =>Strut(P(d,z,x),P(d,z,x+length),Y,radius,radius,color,tip,level,Stock.Both,drive,10);
    private void Ports(double start,double end,double z,double x,int n,double height,int tint=Black)
    {
        double step=(end-start)/n;
        for(int i=0;i<n;i++)
        {
            double at=start+i*step;
            for(int s=-1;s<=1;s+=2)
            {
                Box(at,at+.63*step,z,.1,height,tint,x*s,level:2);
                Box(at,at+.63*step,z-height*.74,.13,.075,Alloy,x*s,level:2);
            }
        }
    }
    private void Rotor()
    {
        Dock(49.35,23,5.75,5.6,10.5);
        // Large motor, open carry bridge, transverse geared feed on the left.
        Tube(6.5,15,4.35,Iron,tip:1.24);
        Tube(8,9.3,4.79,c,level:1);
        Tube(12.1,14.4,5.5,Seal,level:1);
        Tube(14.4,24,6.12,Iron);
        Tube(14.5,16.3,6.34,c);
        Tube(16.35,16.8,6.4,Plate,level:2);
        Tube(22.8,24.4,6.3,Seal);
        Shell(17.2,21.8,3.8,1.26,.66,Seal,x:-4.65,level:1);
        for(int i=0;i<4;i++)
            Box(17.66+i*.97,18.19+i*.97,4.46,.86,.08,i==3?Brass:0x9CBCCC,x:-4.65,level:2);
        Tube(24.4,25.9,6.42,c);
        Tube(25.9,26.4,6.16,Alloy,level:1);
        Disc(19,-1.05,-4,-3.3,3.8,Black,level:0);
        Disc(19,-1.05,-7.1,-1.35,3.62,c);
        Disc(19,-1.05,-8.46,-.32,2.93,Iron);
        Disc(19,-1.05,-8.8,-.25,1.34,Brass,level:2);
        for(int j=0;j<6;j++)
        {
            double a=Math.Tau*j/6;
            Disc(19+Math.Cos(a)*2.21,-1.05+Math.Sin(a)*2.21,-8.76,-.21,.38,Plate,level:2);
        }
        HipFrame();
        Tube(26.2,46,.86,Black,level:1);
        for(int j=0;j<4;j++)
        {
            double a=j*Math.PI/2+.63;
            double x=Math.Cos(a)*3.58,z=Math.Sin(a)*3.58;
            // Split the shafts at each bearing. No solid end cap can erase a
            // protruding section of the barrel when the camera crosses it.
            Tube(26.4,27,1.64,0x899FB2,z,x,level:2,drive:Mechanism.Rotor);
            Tube(29.3,36.8,1.64,0x9FB6C8,z,x,drive:Mechanism.Rotor);
            Tube(37.66,41.8,1.64,0x9FB6C8,z,x,drive:Mechanism.Rotor);
            Tube(44.91,49,1.64,0x899FB2,z,x,drive:Mechanism.Rotor);
            Tube(45,48.26,1.74,Seal,z,x,level:1,drive:Mechanism.Rotor);
            Tube(48.22,49.12,1.84,Alloy,z,x,level:1,drive:Mechanism.Rotor);
            Tube(49.12,49.35,1.2,Black,z,x,level:1,drive:Mechanism.Rotor);
        }
        Tube(27,29.3,5.49,Alloy);
        Tube(27.5,28.28,5.6,Seal,level:2);
        Tube(36.8,37.66,5.48,Seal);
        Tube(41.8,44.5,5.67,Seal);
        Tube(43.83,44.35,5.81,c,level:1);
        Tube(44.5,44.91,5.65,Plate,level:1);
        for(int j=0;j<4;j++)
        {
            double a=j*Math.PI/2+.12;
            Tube(42.08,44.33,.42,Seal,Math.Sin(a)*5.56,Math.Cos(a)*5.56,level:2,drive:Mechanism.Rotor);
        }
    }
}
