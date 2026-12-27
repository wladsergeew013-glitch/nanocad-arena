namespace CadDustLab;
internal static partial class WorldArt
{
    // Fragments use their age in the world. Looking away and returning cannot
    // restart a collapse. No ballistic debris creates collision or inflicts damage.
    private static IEnumerable<Patch> RuinModel(V eye,Remnant p,double age,int seed,PlumeView air,bool snow)
    {
        if(age<0)yield break;
        bool east=p.East,fine=(eye-p.Base).Length<685;
        var (w,d,h)=StructureSite.Span(p.Structure);
        var m=new Mesh(eye,-5890-p.Slot,pivot:p.Base+Z*15){VapourView=air,VapourAge=age,ColdPlasma=east};
        V x=new(1,0,0),y=new(0,1,0),site=p.Base;
        int plate=east?0x467483:0x805749,ink=0x172432,steel=0x778697;
        int accent=east?0x45DDD5:0xFF8A41;
        bool tower=p.Structure==Purchase.Tower;
        double size=Math.Clamp((w+d)/100,.64,1.56);
        if(p.Kind==3)
        {
            // Four pilot lights and a short traveling scan on power-up.
            double fade=1-EaseInOut(age/.94);
            for(int i=0;i<4;i++)
            {
                V q=site+x*((i&1)==0?w:-w)+y*(i<2?d:-d);
                V led=q+Z*((h+7)*EaseInOut(age/.75)+2);
                m.Part(led-Z*(5*fade),led+Z*3,x,1.65,1.65,accent);
                m.Haze(led,air.Right,air.Up,12*size,accent,130*fade,i*.5);
            }
            foreach(var part in m.Sorted())yield return part;
            yield break;
        }
        // A collapsed wall retains its footprint, a generator its broken coil,
        // a factory its rails, a tower its barrel. Keep cover low after settling.
        if(!tower)
        {
            m.Bevel(site+Z*.4,site+Z*4.8,x,w*.93,d*.93,0x263542,.9);
            m.Bevel(site+Z*4,site+Z*6,x,w*.84,d*.84,0x192634,.98);
        }
        double fall=1-Math.Min(1,age*age*2.7);
        double kick=age>=.61&&age<.84?Math.Sin((age-.61)*Math.PI/.23)*4:0;
        V source=site+Z*(7+(tower?(east?136:213):h*.64)*fall+kick);
        if(p.Structure is Purchase.Grid or Purchase.Lab or Purchase.Station)
        {
            double r=w*.51;
            for(int j=0;j<3;j++)
            {
                V center=source+x*((j-1)*r*.68)+y*(j*6-7)+Z*(1+4*j);
                V axis=(x*.34+y*.56+Z).Unit;
                m.Round(center,center+axis*4,x,r,r*.75,j==1?plate:steel,.93);
                m.Round(center+axis*3,center+axis*6,x,r*.68,r*.55,ink);
            }
            V mast=source+y*(d*.62)+Z*6;
            m.Bevel(mast,mast+x*(w*.88)+Z*9,y,5,4,steel);
            m.Bevel(mast,mast+x*(w*.35)+Z*4,y,6,5,accent);
        }
        else if(p.Structure is Purchase.Tower or Purchase.Flag or Purchase.Embrasure)
        {
            V center=source+y*(tower?64:8)+Z*8;
            V rail=(x*1.35+y*.46+Z*(.22+fall*.55)).Unit;
            if(tower)center+=x*79;
            m.Bevel(center-rail*14,center+rail*16,y,14,9,plate,.72);
            if(tower&&east)
                m.Bevel(center,center+rail*42,y,12,10,accent,.07);
            else
            {
                m.Round(center+rail*10,center+rail*54,Z,5.5,5.5,ink);
                m.Round(center+rail*47,center+rail*59,Z,6,6,steel,.8);
                m.Round(center+rail*59,center+rail*60,Z,3,3,ink);
            }
        }
        else
        {
            for(int j=-1;j<=1;j+=2)
            {
                V corner=source+y*(j*d*.67)-x*(w*.74);
                m.Bevel(corner,corner+x*(w*1.56)+y*(j*8)+Z*6,Z,4.2,6.8,plate);
                m.Bevel(corner+Z*4,corner+x*(w*.68)+Z*7,Z,1.7,5.1,accent);
                if(p.Structure==Purchase.Works)
                {
                    var wheel=source+x*(53*j)-y*12+Z*10;
                    m.Round(wheel,wheel+y*7,Z,18,18,ink);
                    m.Round(wheel+y*6,wheel+y*9,Z,12,12,steel);
                    m.Round(wheel+y*9,wheel+y*10,Z,5,5,ink);
                }
            }
        }
        int count=fine?18:9;
        for(int i=0;i<count;i++)
        {
            double angle=seed+i*2.39996;
            V dir=x*Math.Cos(angle)+y*Math.Sin(angle),side=Z.Cross(dir);
            double t=Math.Max(0,age-.025*(i%4)),r=(.5+.5*Math.Sin(seed+13.72*i));
            double g=430,initial=.16*h+.34*h*r;
            double v=42+95*r;
            double contact=(v+Math.Sqrt(v*v+2*g*initial))/g;
            double u=t-contact;
            double z=u<0?initial+v*t-.5*g*t*t:Math.Max(0,49*u-.5*g*u*u);
            double travel=(1-Math.Exp(-t*3))*(23+r*64)*size;
            V from=site+dir*(travel+(tower?76:7))+Z*(5+i%4+z);
            double spin=angle+Math.Min(t,contact+.18)*(4+3*r);
            V rail=(dir*Math.Cos(spin)+side*Math.Sin(spin)+Z*(u<0?.77*Math.Sin(4*spin):.14)).Unit;
            int color=i%6==0?accent:i%4==0?steel:i%3==0?ink:plate;
            m.Part(from,from+rail*((9+r*15)*size),Z,2+r*2,4.2+i%4,color,.72);
            if(fine&&i%4==0)m.Part(from+Z*2,from+Z*5+rail*22,Z,1.3,1.6,0xB1BEBA);
            if(age<.64&&z>6&&i%2==0)
                m.Haze(from,air.Right,air.Up,9+4*i%3,east?0x62FFF8:0xFF9132,163*(1-age/.64),angle);
        }
        if(age<3.6)
        {
            for(int i=0;i<(fine?12:6);i++)
            {
                double a=seed+i*2.4,t=age-.031*(i%5);
                if(t<0)continue;
                V dir=x*Math.Cos(a)+y*Math.Sin(a);
                if(t<.93)
                {
                    double rise=t/.93;
                    V dust=site+dir*((tower?76:16)+size*(24+rise*(96-4*i)))+Z*(6+rise*19);
                    m.Haze(dust,air.Right,air.Up*.6,size*(16+19*rise),snow?0xC4D3E5:0xB09B82,146*(1-rise),a);
                }
                V plume=site+dir*((tower?72:5)+i*2+t*9)+Z*((tower?(east?128:201):h*.37)+36*t);
                double smoke=1-EaseInOut((t-.42)/2.93);
                if(t<.43)m.Haze(plume,air.Right,air.Up,(31+35*t)*size,accent,217*(1-t/.43),a);
                if(i%2==0)m.Haze(plume+Z*(i*2+t*5),air.Right,air.Up,size*(17+t*15),0x384556,118*smoke,a);
            }
        }
        foreach(var part in m.Sorted(fine))yield return part;
    }
}
