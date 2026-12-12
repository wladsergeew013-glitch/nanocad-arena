namespace CadDustLab;
internal static partial class WorldArt
{
    // The foundation and bridge rails are part of the BSP. Only the moving
    // assembly and the cladding are decorative, outside the playable space.
    private static IEnumerable<Patch> CastingHall(V eye,V forward,double time)
    {
        V x=new(1,0,0),y=new(0,1,0);
        // Underside ribs, clearance lamps and the fascia of the accessible bridge.
        if(Math.Abs(eye.Y+392)<1350&&Math.Abs(eye.X-1536)<1790)
        {
            var m=new Mesh(eye,-5996);
            const int bar=0x273342,rim=0xE8843A;
            for(int j=0;j<6;j++)
            {
                var a=new V(1152,-184-j*88,137);
                m.Part(a,a+x*768,Z,5,5,bar);
                if(j%2==0)m.Part(a+x*81-Z*6,a+x*687-Z*6,Z,1.6,3,0xFFD98E);
            }
            var fascia=new V(1152,-143,203);
            m.Part(fascia,fascia+x*768,Z,6,3,rim);
            m.Part(fascia-Z*52,fascia+x*768-Z*52,Z,4,3,bar);
            for(int j=0;j<16;j++)
            {
                var corner=fascia+x*(14+j*48)-Z*42;
                m.Part(corner,corner+x*21+Z*31,y,2,6,j%2==0?0xFFB75D:bar);
            }
            foreach(var p in m.Sorted())yield return p;
        }
        V hearth=new(1807,-1230,205.4);
        var toward=hearth-eye;
        if(toward.Length<1470&&toward.Dot(forward)>-180)
        {
            var m=new Mesh(eye,-5991);
            const int iron=0x342937,oxide=0x992E21,copper=0xD65928,ash=0x63515B,hot=0xFF6724;
            double t=time*Math.Tau/8.4;
            double pour=(1-Math.Cos(t))*.5;
            double tilt=.12+pour*1.03;
            var up=Z*Math.Cos(tilt)-x*Math.Sin(tilt);
            var along=x*Math.Cos(tilt)+Z*Math.Sin(tilt);
            var hinge=hearth+x*40+Z*128;
            var pool=hearth-x*30;
            for(int s=-1;s<=1;s+=2)
            {
                var column=hearth+x*40+y*(s*89);
                m.Part(column,column+Z*248,x,12,12,oxide,.7);
                m.Part(column-x*12+Z*10,column-x*10+Z*222,x,2,6,copper);
                m.Part(column+Z*158,column-x*104+Z*248,y,6,9,ash);
                m.Round(hinge+y*(s*56),hinge+y*(s*103),Z,14,14,iron,1,true);
                m.Round(hinge+y*(s*103),hinge+y*(s*108),Z,10,10,copper);
                m.Round(hinge+y*(s*108),hinge+y*(s*111),Z,6,6,hot);
            }
            m.Part(hinge+Z*113-y*123,hinge+Z*125+y*123,x,25,11,iron);
            m.Round(pool,pool+Z*14,x,84,86,iron,.97,true);
            m.Round(pool+Z*14,pool+Z*22,x,82,84,copper,1,true);
            m.Round(pool+Z*22,pool+Z*23,x,76,79,hot,1,true);
            var center=pool+Z*23;
            m.Round(center,center+Z*.8,x,68,70,0xFFAB28,.9,true);
            for(int j=0;j<7;j++)
            {
                double a=j*2.39+t;
                V d=x*Math.Cos(a)+y*Math.Sin(a);
                V p=center+d*(22+14*Math.Sin(j*3.1+t))+Z*1.2;
                m.Round(p,p+Z*.5,d,21,6,0xFFE873,.84);
            }
            // Avoid capping the inside with steel. Build the top lip from
            // individual prisms, with the moving free surface just inside.
            V bottom=hinge-up*56,lip=hinge+up*41;
            m.Round(bottom,lip-up*6,y,39,39,oxide,1.56,true);
            m.Round(bottom-up*4,bottom+up*9,y,41,41,iron,1.13,true);
            m.Round(hinge-up*9,hinge+up*4,y,52,52,ash,1.09,true);
            m.Round(lip-up*9,lip-up*3,y,64,64,iron,1,true);
            m.Round(lip-up*3,lip,y,57,57,hot,1,true);
            m.Round(lip,lip+up,y,49,49,0xFFCB3B,.94,true);
            for(int j=0;j<12;j++)
            {
                V D(double k)=>along*Math.Cos(k*Math.PI/6)+y*Math.Sin(k*Math.PI/6);
                m.Part(lip+D(j)*61,lip+D(j+1)*61,up,6,5,ash);
                if(j%2==0)m.Part(bottom+D(j)*39,lip+D(j)*61,y,3,3,copper);
            }
            var spout=lip-along*68;
            m.Part(lip-along*39,spout,y,15,7,iron,.78);
            if(pour>.32)
            {
                double width=3+9*Math.Min(1,(pour-.32)*4);
                V source=spout+up*6,contact=source with{Z=center.Z+2};
                contact-=x*12;
                m.Part(lip-along*38+up*6,source,y,12,4,0xFFE044);
                for(int i=0;i<5;i++)
                {
                    V Flow(double k)=>source+(contact-source)*k-x*(16*k*(1-k))+y*Math.Sin(k*9-t*15)*1.3;
                    V a=Flow(i*.2),b=Flow(i*.2+.2);
                    m.Round(a,b,y,width,width,i%2==0?0xFF7F18:0xFF9A14,.89);
                    var rim=(eye-a).Unit*width;
                    m.Round(a+rim,b+rim,y,width*.46,width*.4,0xFFF9AC,.94);
                }
                for(int i=0;i<19;i++)
                {
                    double u=(i*.67+time*(1.15+.13*(i%4)))%1;
                    V d=x*Math.Sin(2.4*i)+y*Math.Cos(2.4*i);
                    V p=contact+d*(u*(36+i%5*5))+Z*(u*(1-u)*(94+7*i));
                    m.Part(p,p+d*2+Z*(u<.5?4:-3),y,1.1,1.1,i%3==0?0xFF7B13:0xFFF6AB,.23);
                }
            }
            foreach(var p in m.Sorted())yield return p;
        }
        // Furnace doors and refractory stripes on the A side. The wide cool
        // bays of B carry numbered rack shelves and overhead handling beams.
        bool hotSide=eye.Y<160;
        for(int i=0;i<2;i++)
        {
            if(i==0&&!hotSide||i==1&&eye.Y<988)continue;
            var m=new Mesh(eye,-5992-i);
            if(i==0)
            {
                for(int k=0;k<4;k++)
                {
                    V a=new(1365,-1322+k*54,168);
                    m.Part(a,a+Z*122,y,25,2,0x472532);
                    m.Part(a+x*2+Z*18,a+x*2+Z*97,y,20,2,0xA43122);
                    for(int j=0;j<6;j++)
                    {
                        var p=a+x*4+Z*(25+j*12);
                        m.Part(p,p+Z*6,y,17,1.4,Math.Sin(time*4+j*.8+k)>0?0xFFA133:0xFF5922);
                    }
                }
                for(int s=-1;s<=1;s+=2)
                {
                    var q=new V(1537,-1226+s*182,169);
                    m.Part(q-x*240,q+x*437,y,4,.65,0xED572C);
                    m.Part(q-x*240+Z*303,q+x*437+Z*303,y,6,8,0xB63824);
                }
            }
            else
            {
                for(int s=-1;s<=1;s+=2)
                {
                    V edge=new(s<0?1327:1691,2506,0);
                    for(int j=-2;j<=2;j++)
                    {
                        var p=edge+y*(j*71)-x*(s*3);
                        m.Part(p,p+Z*202,x,4,4,0x284161);
                    }
                    for(int j=0;j<4;j++)
                    {
                        var p=edge+Z*(18+56*j)-x*(s*5);
                        m.Part(p-y*148,p+y*148,x,6,4,0xE98E32);
                        m.Part(p-y*148+Z*4,p+y*148+Z*4,x,6,1.6,0xFECE69);
                    }
                }
                for(int j=0;j<2;j++)
                {
                    var p=new V(1312,2375+228*j,213);
                    m.Part(p,p+x*400,y,6,5,0x2F516A);
                    m.Part(p+x*64-Z*5,p+x*339-Z*5,y,6,2,0xABFAFF);
                }
            }
            foreach(var p in m.Sorted())yield return p;
        }
    }
}
