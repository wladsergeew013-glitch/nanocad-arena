namespace CadDustLab;

internal static partial class WorldArt
{
    private static Patch Flare(V center,V right,V up,double radius,int color)
    {
        var loop=new V[8];
        for(int i=0;i<loop.Length;i++)
            loop[i]=center+(right*Math.Cos(i*Math.PI/4)+up*Math.Sin(i*Math.PI/4))*radius;
        return new(loop,color,FaceId:-6122);
    }
    private static IEnumerable<Patch> OrbArt(Orb orb,V eye,V right,V up)
    {
        if((orb.Position-eye).Length<18)yield break;
        var axis=orb.Axis.Length>.01?orb.Axis.Unit:Z;
        var side=axis.Cross(Math.Abs(axis.Z)>.95?new V(0,1,0):Z).Unit;
        var spin=side*Math.Cos(17*orb.Age)+axis.Cross(side)*Math.Sin(17*orb.Age);
        if(!orb.Launched)
        {
            double range=(orb.Position-eye).Length;
            var body=new Mesh(eye,-5014,pivot:orb.Position);
            new Gear(body,orb.Position-axis*3.5,spin,axis,.42,range<145?2:range<410?1:0).Grenade(orb.Ionic);
            foreach(var part in body.Sorted(range<410))yield return part;
            yield break;
        }
        V front=orb.Position,rear=front-axis*10;
        int band=orb.Ionic?0x5DFAEC:0xFF9235,ring=orb.Ionic?0xA6ECFF:0xFFE599;
        var shell=new Mesh(eye,-5014);
        const double r=2.45;
        shell.Round(rear,front-axis*2,spin,r,r,orb.Ionic?0x356097:0x2F4252,1,true);
        shell.Round(front-axis*2,front,spin,r,r,band,.43,true);
        shell.Round(rear+axis,rear+axis*2,spin,r+.24,r+.24,band,1,true);
        shell.Round(rear-axis*.45,rear,spin,r*.74,r*.74,ring,1,true);
        foreach(var part in shell.Sorted())yield return part;
        // A small wake follows the real chord, shrinking to the cartridge.
        if((front-orb.Tail).Length>12)
        {
            var n=axis.Cross(eye-orb.Tail);
            n=n.Length>.2?n.Unit:right;
            yield return new(new[]{orb.Tail,rear-n*1.6,rear+n*1.6},band,FaceId:-5015){Opacity=133};
            yield return new(new[]{(rear+orb.Tail)*.5,rear-n*.72,rear+n*.72},ring,FaceId:-5015);
        }
        yield return Flare(rear-axis*.85,right,up,1.52,ring);
    }

    private static IEnumerable<Patch> FlightArt(MissileView flight,double time,V eye,V right,V up,bool local)
    {
        V c=flight.Center,axis=flight.Axis;
        double range=(c-eye).Length;
        if(range<18||local&&flight.Travel<16)yield break;
        bool west=flight.Side>0,rocket=flight.Rocket;
        if(flight.Cannon!=0)
        {
            V rear=c-axis*Math.Min(flight.Travel,flight.Cannon==Titan.Rampart?208:flight.Cannon==3?169:141);
            var shot=new Mesh(eye,-6123);
            int glow=west?0xFF802B:0x5DD9FF;
            var flareSize=Math.Clamp(range*.0067,3.8,10.6);
            if(flight.Cannon==Titan.Colossus)
            {
                flareSize=Math.Max(15.6,flareSize*3.1);
                V orbit=right*Math.Cos(flight.Travel*.027)+up*Math.Sin(flight.Travel*.027);
                shot.Round(c-axis*23,c,orbit,12,12,0x138AE4,1.3,true);
                shot.Round(c,c+axis*16,orbit,15.6,15.6,0x72F6FF,.38,true);
                for(int s=-1;s<=1;s+=2)
                {
                    V knot=c+orbit*(s*26)-axis*34;
                    shot.Streak(c,knot,3.54,0x99FEFF);
                    shot.Streak(knot,rear,2.37,0x1DB796);
                }
            }
            else
            {
                if(flight.Cannon==Titan.Rampart)flareSize*=1.83;
                V tail=c-axis*Math.Min(flight.Travel,flareSize*3.54);
                if((c-tail).Length>.17)shot.Round(tail,c,right,flareSize*.78,flareSize*.78,west?0xFFB338:0x5EF3CC,.62);
            }
            shot.Streak(rear,c,flareSize*.84,glow);
            shot.Streak(c+(rear-c)*.64,c,flareSize*.49,west?0xFFEF92:0xBFFFFF);
            foreach(var face in shot.Sorted())yield return face;
            yield return Flare(c,right,up,flareSize*1.52,glow);
            yield return Flare(c+(eye-c).Unit*.62,right,up,flareSize,0xFFFEEC);
            yield break;
        }
        if(flight.Grenade)
        {
            foreach(var part in OrbArt(new Orb(c,flight.Travel/1000,false)
                {Tail=c-axis*Math.Min(27,flight.Travel),Axis=axis,Launched=true,Ionic=!west},eye,right,up))yield return part;
            yield break;
        }
        int plume=rocket?west?0xFF8534:0x9E7AFF:west?0xB590FF:0x50FFE5;
        int edge=west&&rocket?0xFFE583:0xA8FFFF;
        double length=Math.Min(flight.Travel*.79,rocket?118:65);
        double radius=Math.Clamp(range*.005,2.1,8.5)*(rocket?1:1.28);
        // Perspective reveals fins from off-axis, the nozzle from behind.
        V wing=Math.Abs(axis.Z)>.97?axis.Cross(new V(0,1,0)).Unit:axis.Cross(Z).Unit;
        V span=wing.Cross(axis);
        if(rocket)
        {
            V rear=c-axis*15;
            var shell=new Mesh(eye,-6121);
            shell.Round(rear,c-axis*4,wing,2.75,2.75,west?0x3A5062:0xEEE9FF,1,true);
            shell.Round(c-axis*4,c,wing,2.88,2.88,plume,.09,true);
            shell.Round(c-axis*12,c-axis*10,wing,2.94,2.94,edge,1,true);
            for(int i=0;i<4;i++)
            {
                double theta=Math.PI*.5*i+2.6*time;
                V q=wing*Math.Cos(theta)+span*Math.Sin(theta);
                shell.Part(rear+q*2,rear+q*6.7-axis*1.9,axis,3,.43,west?0xEC782D:0x7B5ACE,.23);
            }
            foreach(var part in shell.Sorted())yield return part;
            c=rear;
        }
        var normal=axis.Cross(eye-c).Unit;
        if(normal.Length<.5)normal=right;
        double pulse=.82+.17*Math.Sin(67*time+flight.Id);
        if(length>17)
        {
            for(int i=0;i<3;i++)
            {
                V a=c-axis*(length*i/3),b=a-axis*(length*.324);
                var w=normal*radius*pulse*(1.12-.32*i);
                yield return new(new[]{a-w,b-w*.6,b+w*.6,a+w},i==0?edge:i==1?plume:rocket&&west?0xD4A06A:0x746ABB,FaceId:-6122);
            }
            if(rocket&&range>155)for(int j=0;j<4;j++)
            {
                V puff=c-axis*(length*(.41+.155*j))+span*(3*Math.Cos(time*24+j));
                yield return Flare(puff,right,up,(2.3+j)*pulse,west?0xC6C8C0:plume);
            }
        }
        double size=radius*(rocket?1.36:1.6)*pulse;
        yield return Flare(c,right,up,size*1.51,plume);
        yield return Flare(c-axis*.32,right,up,size*1.07,edge);
        yield return Flare(c-axis*.64,right,up,size*.7,0xFFFFFF);
    }
}
