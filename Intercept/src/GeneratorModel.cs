namespace CadDustLab;

// World units, shared by the hoist, the walk/shot volumes and the renderer.
internal static class GeneratorHousing
{
    internal static int Height(int level)=>108+16*(Math.Clamp(level,1,3)-1);
    internal static ShelterWall[] Pieces(V floor,int slot,int level,int side)
    {
        int h=Height(level);
        ShelterWall Wall(int x,int y,int z,int r,int d,int top,int c)=>
            new(floor+new V(x-r,y-d,z),floor+new V(x+r,y+d,top),c){Side=side,Slot=slot};
        var c=side>0?0xF07135:0x58F1DA;
        return new[]{
            Wall(0,0,18,12,12,h-17,c), // center first for target selection
            Wall(0,0,0,29,29,18,0x354A59),
            Wall(0,0,h-17,20,20,h,0x45596A),
            Wall(-18,-18,14,7,7,h-14,c),Wall(18,-18,14,7,7,h-14,c),
            Wall(-18,18,14,7,7,h-14,c),Wall(18,18,14,7,7,h-14,c)
        };
    }
}

internal static partial class WorldArt
{
    private static void GeneratorModel(Mesh m,V p,int tier,bool east,double time,bool close)
    {
        const int carbon=0x172434,gasket=0x263646,steel=0x586F7F,edge=0xA6BCCB,
            porcelain=0xE2F1EC,indigo=0x354365,orange=0xF2622B,gold=0xFFC247,
            mint=0x54FFE6,ice=0xDAFFFF;
        int h=GeneratorHousing.Height(tier);
        V x=new(1,0,0);
        V Axis(double a)=>new(Math.Cos(a),Math.Sin(a),0);
        void Disc(double z,double to,double r,int tint,double taper=1)=>
            m.Round(p+Z*z,p+Z*to,x,r,r,tint,taper,true);
        void Cylinder(V line,double z,double to,double r,int tint,double taper=1)=>
            m.Round(line+Z*z,line+Z*to,x,r,r,tint,taper,close);
        // Cast plinth, segmented outer sill, bus connectors and indicator bars.
        Disc(.15,4,32,carbon);
        Disc(4,11,32,east?indigo:gasket,.91);
        Disc(11,14,29,east?mint:orange,.94);
        Disc(14,19,28,east?porcelain:steel,.81);
        Disc(19,22,18,carbon,.93);
        Disc(22,24,16,east?0xBA91FF:mint,.92);
        for(int i=0;i<4;i++)
        {
            V n=Axis(i*Math.PI/2),r=Z.Cross(n);
            V pad=p+n*26;
            m.Bevel(pad+Z*2,pad+Z*13,r,11,5,gasket,.96);
            m.Part(pad+n*5+Z*6,pad+n*5+Z*10,r,9,.5,carbon);
            for(int j=0;j<tier;j++)
            {
                V at=pad+n*5.65+r*((j-(tier-1)*.5)*5);
                m.Part(at+Z*6.9,at+Z*9.1,r,1.8,.26,east?mint:gold);
            }
            if(!east&&close)
            {
                // A pair of armored coolant returns clipped to the footing.
                for(int s=-1;s<=1;s+=2)
                {
                    var q=p+n*31+r*(s*7);
                    var elbow=q+n*3.5+Z*12;
                    m.Round(q+n*6+Z*1.6,elbow,r,1.85,1.85,carbon);
                    m.Round(elbow,q-n*6+Z*17,r,1.85,1.85,carbon);
                    m.Round(q-n*4+Z*15.8,q-n*7+Z*17.4,r,2.4,2.4,edge);
                }
            }
        }
        if(!east)
        {
            // Fixed frame with four independent vertical discharge tubes.
            Disc(24,h-22,7,gasket);
            for(int i=0;i<4;i++)
            {
                V n=Axis(i*Math.PI/2),q=p+n*10,r=Z.Cross(n);
                Cylinder(q,24,h-22,4.2,0x22D1C9);
                Cylinder(q,22,29,5.3,carbon,.85);
                Cylinder(q,h-26,h-20,5.3,steel,1.1);
                var a=q+n*4.44+Z*29;var b=q+n*4.44+Z*(h-26);
                for(int j=0;j<4;j++)
                {
                    var t=a+(b-a)*(.25*j);var u=t+(b-a)*.25;
                    m.Quad(t-r*1.6,u-r*1.6,u+r*1.6,t+r*1.6,ice);
                }
                if(close)
                {
                    var f=q+n*4.2+Z*(30+((time*.61+i*.25)%1)*(h-59));
                    m.Quad(f-r*2,f-r*2+Z*2,f+r*2+Z*2,f+r*2,0xF3FFFF);
                }
            }
            for(int i=0;i<tier;i++)
            {
                var lift=h-24-i*8;
                Disc(lift-4,lift,17,0xA14927,.96);
                Disc(lift-3,lift-1,17.4,0xFFAE4C);
            }
            Disc(h-23,h-18,18,carbon,1.27);
            Disc(h-18,h-10,23,steel,.98);
            Disc(h-10,h-6,20,orange,.89);
            Disc(h-6,h-2,14,carbon,.88);
            Disc(h-2,h,10,mint,.7);
        }
        else
        {
            // A floating split crystal. All facets and field bands have world
            // depth, so the cage can occlude them at any angle.
            Disc(24,27,13,indigo,.72);
            Disc(27,29,9,0xFFBDFF,.8);
            Disc(h-21,h-16,9,0xC99AFF,1.45);
            Disc(h-16,h-8,15,indigo,1.23);
            Disc(h-8,h-4,17,porcelain,.72);
            Disc(h-4,h-1,11,0x3CCAC6,.61);
            Disc(h-1,h,6,ice,.85);
            var mid=p+Z*(h*.5+3+2*Math.Sin(time*2.9));
            double half=h*.5-34;
            var near=mid-Z*half;var far=mid+Z*half;
            int[] tones={0xA250ED,0x833DDB,0xFF93FF,0xD957FB,0x996BFF,0xF9BDFF};
            for(int i=0;i<6;i++)
            {
                var a=Axis(i*Math.PI/3+time*.8);
                var b=Axis((i+1)*Math.PI/3+time*.8);
                var left=mid+a*13+Z*3;var right=mid+b*13+Z*3;
                m.Quad(near+a*.25,left,right,near+b*.25,tones[i]);
                m.Quad(far+a*.25,left,right,far+b*.25,tones[(i+2)%6]);
                m.Quad(left,left-Z*1.15,right-Z*1.15,right,0xFFF0FF);
                if(close)m.Quad(far+a*.25,left,left+(right-left)*.09,far+b*.25,0xDFCDFF);
            }
            for(int k=0;k<tier+1;k++)
            {
                int count=close?22:12;
                V Coil(double t)=>mid+Axis(t*Math.PI*2+k*Math.PI*2/(tier+1)+time*1.4)*
                    (6+12*Math.Sin(t*Math.PI))+Z*((t-.5)*half*2.2);
                V a=Coil(0);
                for(int j=1;j<=count;j++)
                {
                    V b=Coil((double)j/count);
                    m.Quad(a,b,b+Z*1.6,a+Z*1.6,k%2==0?0xFFE0FF:0xB287FF);
                    a=b;
                }
            }
        }
        // Four independent arches straddle each of the open service bays.
        for(int i=0;i<4;i++)
        {
            V n=Axis((i+.5)*Math.PI/2),r=Z.Cross(n);
            V A(double rad,double z)=>p+n*rad+Z*z;
            var foot=A(28.1,.2);
            m.Bevel(foot,A(26,22),r,8.4,6.6,east?indigo:gasket,.84);
            m.Bevel(A(26,20),A(23,h-23),r,6,5,carbon,.91);
            m.Bevel(A(23,h-23),A(13,h-8),r,5.55,5,carbon,1.15);
            if(!east)
            {
                m.Bevel(A(30,8),A(28,27),r,7.3,4,orange,.89);
                m.Bevel(A(27,26),A(25,h-30),r,6,4,0xCE481D,.91);
                m.Bevel(A(25,h-32),A(23,h-18),r,6.3,5.1,orange,.96);
                m.Bevel(A(23,h-18),A(13,h-6),r,6.1,4.85,orange,1.15);
                var light=A(33.55,15);
                m.Round(light-n*2,light+n*.8,Z,3.8,3.8,gasket);
                m.Round(light+n*.8,light+n*1.35,Z,2.4,2.4,0xADFFDF);
                var a=A(31.75,28);var b=A(29.6,h-32);
                var strip=r*3.82;
                int number=close?tier+4:1;
                for(int j=0;j<number;j++)
                {
                    var q=(b-a)*(1d/number);
                    var t=a+q*j;
                    m.Quad(t-strip,t+q-strip,t+q+strip,t+strip,carbon);
                    if(!close)continue;
                    t+=n*.82;
                    m.Quad(t-strip,t-strip+q*.45,t+strip+q*.92,t+strip+q*.47,gold);
                }
                if(close)for(int j=0;j<3;j++)
                {
                    var v=A(30.4-.35*j,h-29+3*j);
                    m.Part(v-r*3.5,v+r*3.5,Z,.76,1.5,carbon);
                }
            }
            else
            {
                double d=h-90;
                m.Bevel(A(32,7),A(29,30),r,7,5.7,porcelain,.91);
                m.Bevel(A(29,31),A(27,47+d*.42),r,6.1,4,0xA7CED6,.8);
                m.Bevel(A(27,49+d*.42),A(24,h-29),r,4.8,4,porcelain,.96);
                m.Bevel(A(23.8,h-27),A(17,h-12),r,4.8,4.7,0xA7CED6,1.24);
                m.Bevel(A(16.5,h-10),A(7,h-4),r,5.9,4.6,porcelain,.72);
                m.Part(A(20.3,24),A(16.7,h-22),r,1.8,1,mint);
                var a=A(32.4,49+d*.42);var b=A(29.3,h-29);
                m.Quad(a-r*1.1,b-r*1.1,b+r*1.1,a+r*1.1,indigo);
                m.Round(a-n*2,a+n*1,Z,3,3,indigo);
                m.Round(a+n,a+n*1.4,Z,1.65,1.65,mint);
                var lamp=A(35.9,17);
                m.Round(lamp-n*4,lamp+n*1,Z,5,5,indigo);
                m.Round(lamp+n*1,lamp+n*1.6,Z,3,3,mint);
                if(close)for(int j=0;j<tier;j++)
                {
                    var v=A(31.5-j*.45,35+j*4);
                    m.Part(v-r*3.6,v+r*3.6,Z,1,1.4,indigo);
                }
            }
        }
    }
}
