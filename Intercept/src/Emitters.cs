namespace CadDustLab;
internal sealed partial class WeaponMesh
{
    // Split ceramic shrouds, dark gimbals and floating flux guides. No human
    // shoulder stock, ejection port, handguard or detachable ammunition box.
    private void Emitters()
    {
        switch(gun.Id)
        {
            case "glock": // Flux: short, forked tip and one lens.
                Socket(24.6,2.38,4.78);
                Shard(16.1,24.6,2.23,1.28,1.13,1.12);
                Nucleus(15.7,2.34,1.39);
                break;
            case "usp": // Veil: recessed pole beneath a continuous hood.
                Socket(29.8,2.11,4.66);
                Strut(P(13.9,1.47),P(29.8,1.65),X,2.18,.97,c,.39,sides:8);
                Tube(20,27.5,1.27,Seal);
                Tube(26.56,27.81,1.38,signal,level:1);
                Strut(P(14,-1.85),P(24.9,-1.49),X,1.67,.76,trim,.36);
                Circuit(14,24,1.33,1.81,3);
                break;
            case "deagle":
                Socket(29,2.85,5.67);
                Collar(18.47,3.8,2.7);Collar(23.05,3.36,2);
                BladePair(23.64,29,2.53,1.66,1.31,1.12);
                Nucleus(15,2.66,1.65);
                break;
            case "arc":
                Socket(27.5,2.39,4.94);
                for(int s=-1;s<=1;s+=2)
                {
                    Strut(P(17.2,.1,s*1.6),P(22,.6,3.35*s),X,1.22,1.74,c,.76,sides:8);
                    Strut(P(22,.6,3.35*s),P(27.5,.1,1.82*s),X,.85,1.48,trim,.24,drive:Mechanism.Cell,sides:8);
                    Tube(18.3,25.9,.45,signal,1.52,1.64*s,drive:Mechanism.Cell);
                }
                Tube(20.3,22.7,1.36,signal);
                break;
            case "m3": // Iris: circular bank of independent lenses.
                Socket(37.8,3.74,7.15);
                Tube(17.2,28.2,3.31,Alloy,tip:1.28);
                Collar(18,4.38,1.72);Collar(24.4,5.06,2.39);
                Tube(28,34.4,4.6,trim,tip:1.3);
                Tube(34.15,35.6,6.11,Black);
                Petals(6,29.3,37.8,4.38,.98);
                Tube(35.58,37.78,1.62,signal);
                break;
            case "xm1014": // Fan: flat, broad comb.
                Socket(35.65,3.3,6.35);
                Shell(18,26.24,0,4.2,2.52,c,tip:1.31);
                Shell(24.5,26.8,0,5.6,3.51,trim);
                for(int j=0;j<6;j++)
                {
                    double x=(j-2.5)*1.71;
                    double d=35.65-Math.Abs(j-2.5)*1.4;
                    Tube(26.7,d,.73,j%2==0?Plate:Iron,.41,x);
                    Tube(d,d+.84,.81,signal,.41,x,drive:Mechanism.Jet,level:1);
                }
                Strut(P(21,2.98),P(33,2),X,2.26,.77,Seal,.56,sides:8);
                break;
            case "mp5":
                Socket(32,2.73,5.12);
                Shard(16.9,32,2.48,1.72,1.41,1.38);
                BladePair(18.2,27,2.29,.89,1.06,1.06);
                Circuit(13,20,.61,2.63,3);
                break;
            case "ump45":
                Socket(34.2,3.06,5.7);
                Tube(18,30,2.19,Alloy);
                Collar(20.4,3.87,2.12);Collar(25.5,3.42,2.29);
                Tube(29.6,34.2,2.04,c,tip:.61);
                Tube(32.45,33.15,1.88,signal,level:1);
                Nucleus(16.21,2.78,1.98);
                break;
            case "tmp":
                Socket(30.34,2.34,4.7);
                Strut(P(13.43,1.36),P(28.1,1.5),X,2.48,1.47,c,.34,sides:8);
                Strut(P(15.55,-1.87),P(23.3,-2.16),X,2.16,1.39,Alloy,.41,sides:8);
                Tube(23.93,29.55,.89,Seal);
                Tube(29.55,30.34,.94,signal);
                Circuit(13.5,20,1.21,2.46,2);
                break;
            case "vesper":
                Socket(33.8,2.99,5.45);
                Petals(3,19.2,33.8,1.99,.86);
                Collar(22.65,3.75,1.42);Collar(28.65,3.38,1.19);
                ArcSpine(13.45,24.5,2.4,4.43);
                break;
            case "galil":
                Socket(39.35,3.13,5.62);
                Shard(16.7,39.35,2.6,1.63,1.46,1.83);
                ArcSpine(13,28,2.44,4);
                Nucleus(15.35,2.97,1.89);
                break;
            case "ak47":
                Socket(41.8,3.48,6.3);
                BladePair(17.6,41.8,2.7,1.45,2.59,1.17);
                Collar(23,4.17,1.94);Collar(30,3.65,1.19);
                Nucleus(15.36,3.1,2.2);
                break;
            case "m4a1":
                Socket(39.66,2.96,5.36);
                Tube(18,34.3,1.98,trim,tip:.64);
                Shard(23.7,39.66,1.88,1.11,1.07,1.42);
                Collar(20.3,3.35,2.1);
                for(int j=0;j<3;j++)Collar(26.6+3.46*j,3.37-.26*j,.65);
                break;
            case "aug":
                Socket(37.82,3.12,6.77);
                Shard(19.2,37.82,2.67,1.03,1.48,1.89);
                ArcSpine(13.1,26,2.47,4.1);
                Lens(17.2,28,4.33,1.8);
                Nucleus(14.95,2.92,1.86);
                break;
            case "scout":
                Socket(49.2,2.46,7.8);
                Tube(18.8,44.1,1.44,Alloy,tip:.58);
                Shard(26,49.2,1.56,1.03,.82,1.05);
                Lens(15,26.4,4.13,1.76);
                Collar(24.71,2.76,1.94);
                break;
            case "awp":
                Socket(52.62,3.71,8.52);
                BladePair(19,52.62,2.43,1.32,2.16,1.16);
                for(int i=0;i<4;i++)Collar(23.8+i*6.8,4.09-i*.47,1.28);
                Lens(13.64,27.19,5.12,2.46);
                Nucleus(16.33,3.52,2.28);
                break;
            case "kite":
                Socket(39,3.15,5.46);
                Petals(3,18.3,39,2.51,.91);
                Collar(32.7,3.98,1.4);
                BladePair(16,26.7,2.56,3.05,2.38,1.2);
                break;
            case "orion":
                Socket(50,3.3,8.5);
                Shard(19.27,50,2.68,1.14,1.34,1.99);
                Collar(26.6,4.24,2.2);Collar(38,3.1,1.29);
                Lens(13.5,22,5.55,2.33);
                Lens(23.33,26.21,5.52,1.8);
                break;
            case "m249":
                Socket(42.85,4.14,7.86);
                Nucleus(15.1,3.98,2.96);
                Shard(19.2,42.85,3.76,1.67,1.69,2.57);
                BladePair(17.42,32.4,3.6,2.07,3.75,1.42);
                for(int i=0;i<5;i++)Tube(20.3+i*2.7,21.28+i*2.7,2.21,signal,level:1);
                break;
            case "cyclone": // Corona, the fire-support analogue of the Cyclone.
                Socket(46.43,4.43,8.48);
                Nucleus(16.08,4.24,2.96);
                Petals(5,19.5,35.6,4.65,1.16);
                Collar(22.7,5.48,2.46);
                Tube(29.36,41.51,1.25,signal,tip:.29);
                for(int j=0;j<5;j++)
                {
                    double a=Math.Tau*j/5-.93;
                    V line=new(Math.Cos(a),0,Math.Sin(a));
                    Strut(P(30)+line*4.74,P(39)+line*6.86,line,1.29,1.58,c,.71,drive:Mechanism.Cell,sides:8);
                    Strut(P(39)+line*6.86,P(46.43)+line*3.48,line,.98,1.2,trim,.18,drive:Mechanism.Cell,sides:8);
                    Strut(P(31)+line*3.42,P(42)+line*3.76,line,.37,.43,signal,.57,1,drive:Mechanism.Cell);
                }
                break;
            case "comet":
                Socket(38.56,4.87,8.27);
                Tube(17.81,30,3.82,trim,tip:1.3);
                Collar(19.7,5.6,1.98);Collar(25.43,5.9,1.75);
                Tube(30,33.6,5.05,signal,tip:.47,drive:Mechanism.Jet);
                for(int i=0;i<4;i++)
                {
                    V d=i%2==0?X:Z;d*=i<2?1:-1;
                    Strut(P(23)+d*4.11,P(38.56)+d*5.96,d,1.96,2.76,c,.49,drive:Mechanism.Cell,sides:8);
                }
                break;
            case "aurora":
                Socket(38.6,3.76,6.83);
                Shard(15.6,35.77,3.33,2.75,1.88,2.16);
                Tube(26.77,34.3,1.8,Iron,tip:1.93);
                Tube(34.3,38.6,3.5,trim,tip:1.32);
                Tube(37.46,38.14,4.61,signal,level:1);
                Nucleus(16.22,3.56,2.32);
                break;
            case "moss":
                Socket(36.5,3.51,6.74);
                for(int i=-1;i<=1;i+=2)
                {
                    Tube(15,26.8,1.97,signal,z:-1.6,x:i*3.11,tip:.8);
                    Tube(13.13,16.42,2.16,c,z:-1.6,x:i*3.11);
                    Tube(24.03,26.66,1.96,Seal,z:-1.6,x:i*3.11,tip:.94);
                }
                BladePair(17,34.23,2.33,1.58,2.39,1.46);
                Tube(29.12,35.51,1.54,Alloy,tip:.75);
                Tube(35.5,36.5,1.32,signal,tip:1.27);
                break;
            case "phase":
                Socket(45.44,3.83,6.45);
                Shard(17.29,45.44,3.64,1.73,1.56,1.62);
                BladePair(22.35,37.83,2.86,1.48,2.43,1.04);
                Nucleus(16.85,3.58,2.3);
                break;
            case "knife":
                Dock(34,16,2.23,2.56,4.7);
                Tube(9,17.4,2.86,Seal,tip:.78);
                Collar(14,3.1,1.38);
                // The two live edges are posed by WorldArt.Shard.
                break;
            case "salvo":
                Socket(44.6,4.58,7.2);
                // Open triangular rails focus three visible cells.
                for(int i=0;i<3;i++)
                {
                    double a=i*Math.PI*2/3;
                    V normal=X*Math.Sin(a)+Z*Math.Cos(a);
                    V tangent=X*Math.Cos(a)-Z*Math.Sin(a);
                    var root=P(19.68)+normal*3.47;
                    var peak=P(30.87)+normal*6.83;
                    var end=P(44.6)+normal*3.48;
                    Strut(root,peak,tangent,2.75,1.14,c,.84,sides:8);
                    Strut(peak,end,tangent,2.34,1.06,c,.24,sides:8);
                    Strut(peak-normal*1.18,end-normal*.51,tangent,1.75,.39,signal,.15,1);
                    Strut(root-normal*.72,peak-normal*1.19,tangent,1.8,.47,signal,.91,1);
                    Strut(P(22.5)+normal*1.6,P(36.8)+normal*1.42,tangent,1.1,1.18,signal,.16,drive:Mechanism.Cell,sides:8);
                }
                Collar(25.32,5.66,1.05);
                Nucleus(34.15,2.38,1.73);
                break;
            case "icebreaker":
                Socket(47.6,4.33,8);
                Petals(3,18.3,47.6,4.18,1.62);
                Collar(23.18,5.68,1.75);Collar(33.32,5.43,1.75);
                Nucleus(15.33,4.29,3.19);
                Tube(29.5,44.82,2.48,signal,tip:.2);
                break;
            default:throw new InvalidOperationException(gun.Id);
        }
    }

    private void Socket(double end,double w,double sight)
    {
        Dock(end,20,w,w,sight);
        Tube(10.73,17.49,w,Seal,tip:1.07);
        Tube(12.15,12.95,w*1.1,trim,level:1);
        Tube(17.36,18.79,w*1.09,signal);
        Tube(18.76,20.47,w*1.12,Iron,tip:.77);
        Tube(20.4,20.4+(end-20.4)*.68,w*.28,signal,tip:.54,level:1);
        Strut(P(11.45,w*.72),P(17.07,w*.93),X,w*.84,w*.43,c,.75,sides:8);
        Strut(P(11.6,w*1.18),P(16.85,w*1.25),X,w*.31,w*.043,trim,.55,1);
        for(int i=0;i<3;i++)
        {
            double at=12.34+i*1.16;
            Box(at,at+.55,w*(1.25+.018*i),w*.14,.06,signal,level:2);
        }
    }
    private void Circuit(double a,double b,double z,double x,int count)
    {
        for(int i=0;i<count;i++)
        {
            double at=a+(b-a)*i/count;
            Box(at,at+(b-a)*.49/count,z,.13,.42,signal,-x,level:2);
        }
    }
    private void Shard(double a,double b,double width,double tipWidth,double thick,double tall)
    {
        for(int s=-1;s<=1;s+=2)
        {
            Strut(P(a,0,s*width),P(b,0,s*tipWidth),X,thick,tall,c,.42,drive:Mechanism.Cell,sides:8);
            Strut(P(a+.18,tall*.93,s*width),P(b-.21,tall*.39,s*tipWidth),X,thick*.48,.18,trim,.41,1,drive:Mechanism.Cell);
            Strut(P(a,tall*.46,s*width),P(b-.37,tall*.18,s*tipWidth),X,thick*1.052,.23,signal,.42,1,drive:Mechanism.Cell);
        }
    }
    private void BladePair(double a,double b,double height,double tipHeight,double breadth,double depth)
    {
        for(int s=-1;s<=1;s+=2)
        {
            Strut(P(a,height*s),P(b,tipHeight*s),X,breadth,depth,s==1?c:trim,.35,sides:8);
            Strut(P(a,(height+depth*.92)*s),P(b-.39,(tipHeight+depth*.35)*s),X,breadth*.43,.21,Iron,.46,1);
            Strut(P(a,(height+depth*1.12)*s),P(b-1,(tipHeight+depth*.41)*s),X,breadth*.19,.12,signal,.35,1);
        }
        Tube(a,b-2,.66,signal,tip:.5,level:1,drive:Mechanism.Jet);
    }
    private void Nucleus(double d,double outside,double radius)
    {
        for(int s=-1;s<=1;s+=2)
        {
            double side=(outside-.51)*s;
            Disc(d,0,side,s*1.41,radius*1.27,c,.83,0);
            Disc(d,0,side+s*1.42,s*.38,radius*.98,Seal);
            Disc(d,0,side+s*1.86,s*.37,radius*.72,signal);
            Disc(d,0,side+s*2.24,s*.12,radius*.28,Frost,level:2);
        }
    }
    private void Collar(double start,double r,double length)
    {
        Tube(start,start+length*.58,r,trim,tip:.97);
        Tube(start+length*.58,start+length,r*.97,c,tip:.94);
        Tube(start-.42,start,r*.91,signal,level:1);
    }
    private void Petals(int count,double a,double b,double offset,double radius)
    {
        for(int i=0;i<count;i++)
        {
            double angle=Math.Tau*i/count;
            V d=new(Math.Cos(angle),0,Math.Sin(angle));
            var delta=d*offset;
            Strut(P(a)+delta,P(b-2)+delta,d,radius,radius*1.26,c,.79,sides:8);
            Strut(P(b-2)+delta,P(b-.7)+delta,d,radius*.8,radius,Seal,.85,sides:8);
            Strut(P(b-.7)+delta,P(b)+delta,d,radius*.59,radius*.78,signal,.9,drive:Mechanism.Jet,sides:8);
        }
    }
    private void ArcSpine(double start,double end,double from,double to)
    {
        Strut(P(start,from),P(start+3,to),X,1.35,.76,Iron);
        Shell(start+3,end,to,1.47,.74,c,tip:.36);
        Box(start+3,end-.8,to+.53,.43,.22,signal,tip:.36,level:1);
    }
    private void Lens(double start,double end,double h,double r)
    {
        var mount=IntegralScope?Stock.FactorySight:Stock.Both;
        Strut(P(start+1,h*.36),P(start+2,h),X,r*.66,1,Iron,mount:mount);
        Tube(start,end,r,c,z:h,tip:.84,mount:mount);
        Tube(start-1,start,r*.91,Seal,z:h,mount:mount);
        Tube(start-1.11,start-.98,r*.71,signal,z:h,level:1,mount:mount);
        Tube(start-1.19,start-1.12,r*.32,Frost,z:h,level:2,mount:mount);
        Tube(end,end+.47,r*.76,signal,z:h,level:1,mount:mount);
    }
}
