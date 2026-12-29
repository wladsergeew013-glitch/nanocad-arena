namespace CadDustLab;
internal static partial class WorldArt
{
    internal static IEnumerable<Patch> Loot(DropView drop,V eye)
    {
        var gun=WeaponMesh.Get(Combat.Kits[drop.Weapon]);
        var along=new V(Math.Sin(drop.Heading),Math.Cos(drop.Heading),0);
        double span=(eye-drop.Position).Length;
        var center=drop.Position+Z*(gun.GroundClearance+.12);
        var m=new Mesh(eye,-10000-drop.Id,pivot:center);
        FitWeapon(m,gun,center-along*gun.Center,along,Z,default,span<225?2:span<440?1:0,false);
        return m.Sorted(span<245);
    }

    private static void Bastion(Mesh post,Sector s,V root,V eye,double time)
    {
        const int basecoat=0x1C2838,steel=0x52667C,trim=0x90AABC;
        int color=Banner.Owner(s.Owner);
        var x=new V(1,0,0);
        bool close=(eye-root).Length<760;
        bool machine=s.Owner<0;
        post.Round(root,root+Z*11,x,57,57,basecoat,.9);
        post.Round(root+Z*11,root+Z*15,x,50,50,color,.92);
        post.Round(root+Z*15,root+Z*55,x,44,44,steel,.74);
        post.Round(root+Z*55,root+Z*61,x,37,37,basecoat,1.14);
        post.Round(root+Z*61,root+Z*64,x,41,41,color);
        post.Round(root+Z*64,root+Z*78,x,33,33,steel,.64);
        int n=machine?3:4;
        for(int i=0;i<n;i++)
        {
            double a=(i+.5)*Math.Tau/n;
            V d=new(Math.Cos(a),Math.Sin(a),0),u=Z.Cross(d);
            var p=root+d*45;
            if(machine)
            {
                post.Part(p+d*7+Z*6,p-d*4+Z*78,u,13,10,basecoat,.48);
                post.Part(p-d*4+Z*78,p-d*12+Z*101,u,6,5,color,.05);
                if(close)post.Part(p+d*16+Z*15,p+d*2+Z*71,u,3,2,color,.4);
            }
            else
            {
                post.Part(p+d*9,p-d*8+Z*53,u,15,12,basecoat,.68);
                post.Part(p+d*9+Z*23,p+Z*51,u,13,8,trim,.85);
                if(close)
                {
                    post.Part(p+d*17+Z*17,p+d*14+Z*24,u,12,5,color);
                    post.Part(p-d*5+Z*60,p-d*7+Z*74,u,16,6,steel,.85);
                }
            }
        }
        var dir=new V(Math.Cos(time*.83+s.Id),Math.Sin(time*.83+s.Id),0);
        var normal=Z.Cross(dir);var c=root+Z*82+dir*11;
        post.Part(c-dir*23,c+dir*14,normal,17,11,basecoat,.8);
        post.Part(c-dir*19+Z*10,c+dir*6+Z*10,normal,17,5,trim,.69);
        foreach(int sign in new[]{-1,1})
        {
            var pod=c+normal*(sign*15);
            post.Round(pod,pod+dir*39,Z,6,5,steel,.7);
            post.Round(pod+dir*31,pod+dir*37,Z,6,5,color);
        }
        if(close)post.Part(c+dir*15,c+dir*17,normal,8,4,0xFCF4D6);
    }
    private static IEnumerable<Patch> Wreckage(Scene scene,BaseView b,V eye,V at,PlumeView plume,double pixels,ScrapHull? salvage=null)
    {
        if(salvage is not { } wreck)
        {
            // The inspection gallery can also supply one frozen loss.
            double trace=scene.Trace(at,at-Z*Scene.GroundProbe);
            wreck=new(0,b.East,b.LostUnit,at,at+Z*(64.03-Scene.GroundProbe*trace),b.LostCourse,b.Age,trace<1?1:0);
        }
        var paths=wreck.Paths??Fracture.Trace(scene,wreck,b.Azimuth??wreck.Course);
        var m=new Mesh(eye,salvage==null?-5375:-19700-wreck.Key);
        double t=wreck.Age;
        m.VapourView=plume;
        bool flyer=wreck.Model==3,hive=wreck is {East:true,Model:2},bastion=wreck is {East:false,Model:4};
        bool glider=wreck is {East:true,Model:1};
        bool track=wreck is {East:false,Model:2} or {East:true,Model:4};
        bool fine=pixels>78;
        int metal=wreck.East?0x4F797D:0x516886,trim=wreck.East?0x6CE1CE:0xF78040;
        const int carbon=0x152131,plate=0x314356,edge=0x8497A3;
        var front=(eye-at).Unit;
        V r=front.Cross(Z).Unit;
        if(r.Length<.1)r=new(1,0,0);
        V u=r.Cross(front);
        if(t<1.82)Eruption(m,at,eye,t,wreck.Key,wreck.Model==1?1.26:flyer?1.54:1.75,true,true);
        if(wreck.Value<=0&&t>2.3)return m.Sorted();
        if(t>=paths[0].Time&&wreck.Value>0)
        {
            V dirt=wreck.Point-Z*63.3;
            m.Haze(dirt,new(1,0,0),new(0,.71,0),78,0x151A21,149,wreck.Key);
            double f=t-paths[0].Time;
            if(f<.9&&fine)for(int j=0;j<9;j++)
            {
                double a=2.4*j+wreck.Key;
                var dir=new V(Math.Cos(a),Math.Sin(a),0);
                V p=dirt+dir*(47+Math.Sqrt(f)*93)+Z*(7+f*10);
                m.Haze(p,r,u*.61,10+24*f,scene.Arena.Snow?0xE2F3FF:0xB7A698,103*(1-f/.9),a);
            }
        }
        if(flyer&&t>paths[0].Time&&t<paths[0].Time+.86)
            Eruption(m,paths[0].Rest,eye,(t-paths[0].Time)*1.62,wreck.Key+40,1.08,true,true);
        for(int i=0;i<paths.Length;i++)
        {
            // The deck, turret/canopy and fallen wing remain visible even at
            // the opposite edge of the map. All levels share the same arcs.
            if(pixels<50&&i>=(flyer||track||pixels>=29?4:2))break;
            var path=paths[i];
            var p=path.Position(t);
            double f=Math.Min(1,t/path.Time);
            double tumble=path.Roll*f;
            double yaw=wreck.Course+path.Turn*f;
            V x=new(Math.Cos(yaw),Math.Sin(yaw),0);
            V y=Z.Cross(x);
            V z=Z*Math.Cos(tumble)+y*Math.Sin(tumble);
            y=z.Cross(x);
            int k=(i&1)==0?-1:1;
            V P(double a,double b,double h)=>p+x*a+y*b+z*h;
            void Bar(V a,V b,double width,double height,int c,double tip=1)=>m.Part(a,b,y,width,height,c,tip);
            void Wheel(V q,double size)
            {
                m.Round(q-y*5,q+y*5,z,size,size,carbon,1,fine);
                V d=y*(y.Dot(eye-q)<0?-1:1);
                m.Round(q+d*5,q+d*6,z,size*.6,size*.6,edge,.82);
                if(fine)m.Round(q+d*6,q+d*6.8,z,size*.29,size*.29,carbon);
            }
            if(pixels<50)
            {
                if(i==0)
                {
                    double l=flyer?61:bastion?24:hive?35:53;
                    Bar(P(-l,0,0),P(l,0,3),flyer?19:track?38:29,13,plate,.72);
                    Bar(P(-l*.8,-12,11),P(l*.38,-12,12),11,4,metal,.56);
                }
                else if(i==1)
                {
                    Bar(P(-23,0,0),P(19,0,4),16,10,carbon,.7);
                    if(track)Bar(P(14,0,1),P(73,0,-9),4,4,plate);
                }
                else if(flyer)m.Part(P(14,0,0),P(-26,k*45,2),x,20,5,metal,.36);
                else Bar(P(-15,0,-2),P(14,0,1),8,7,carbon);
                continue;
            }
            if(i==0)
            {
                double l=flyer?61:bastion?24:hive?35:53;
                if(hive||glider)
                {
                    m.Round(P(0,0,-10),P(0,0,8),x,l,30,carbon,.81);
                    m.Round(P(0,0,7),P(0,0,15),x,l*.82,23,metal,.66);
                }
                else
                {
                    Bar(P(-l,0,0),P(l,0,0),flyer?18:28,11,plate,.68);
                    Bar(P(-l+9,0,10),P(l*.4,0,12),20,6,carbon,.59);
                    if(track)for(int s=-1;s<=1;s+=2)
                    {
                        Bar(P(-52,s*30,-1),P(43,s*30,1),9,10,carbon,.86);
                        Bar(P(-55,s*31,9),P(37,s*31,13),11,3,metal);
                        if(fine)for(int j=-1;j<2;j++)Wheel(P(j*26,s*37,-2),9);
                    }
                }
                Bar(P(-l*.68,-18,11),P(l*.56,-18,12),3,3,trim,.29);
                if(fine)m.Round(P(-5,0,11),P(-5,0,17),x,14,14,carbon);
            }
            else if(i==1)
            {
                if(track)
                {
                    m.Round(P(0,0,-10),P(0,0,4),x,28,21,metal,.78);
                    m.Round(P(0,0,4),P(0,0,9),x,17,15,carbon,.82);
                    m.Round(P(11,0,1),P(76,0,-8),y,5,5,plate,.8);
                    m.Round(P(64,0,-6),P(74,0,-7),y,5.2,5.2,edge);
                    Bar(P(-18,-16,-4),P(15,-14,-2),2,3,trim);
                }
                else
                {
                    m.Round(P(-15,0,-4),P(12,0,6),y,17,14,metal,.68);
                    m.Round(P(10,0,5),P(16,0,7),y,10,9,carbon,.8);
                    m.Round(P(16,0,7),P(18,0,8),y,6,6,t<.67?trim:plate,.6);
                    if(!hive&&!flyer)Bar(P(5,0,4),P(45,0,-8),3,4,carbon);
                }
            }
            else if(flyer||glider)
            {
                // Outboard wings and the two lift units scatter separately.
                if(i==4)
                {
                    m.Round(P(-21,0,2),P(19,0,-2),z,12,12,carbon,.8);
                    m.Round(P(-11,0,1),P(6,0,-1),z,13,13,metal);
                }
                else
                {
                    var a=P(17,-13*k,-1);var b2=P(-22,46*k,1);
                    m.Part(a,b2,x,24,5,metal,.27);
                    m.Part(a+z*4,b2+z*1,x,8,2,trim,.24);
                    if(!wreck.East)
                    {
                        m.Round(P(0,0,-6),P(0,0,7),x,19,19,carbon,.88);
                        m.Round(P(0,0,7),P(0,0,8),x,12,12,plate);
                    }
                }
            }
            else if(hive||bastion)
            {
                m.Round(P(0,-7,0),P(0,7,0),x,10,10,carbon);
                Bar(P(-3,0,1),P(28,0,5),7,8,metal,.48);
                m.Part(P(-3,0,0),P(-21,20*k,-6),z,8,6,plate,.38);
                if(fine)m.Round(P(-4,-8,0),P(-4,8,0),x,6,6,edge);
                if(bastion&&i<4)Bar(P(11,0,7),P(38,0,8),6,4,carbon,.68);
            }
            else
            {
                Wheel(p,10);
                if(track||i==4)Bar(P(-15,4,5),P(17,4,4),6,4,metal,.64);
                if(fine)Bar(P(-7,7,7),P(16,6,6),4,2,trim,.41);
            }
            if(t<path.Time&&i>0&&fine)
                for(int j=1;j<=4;j++)
                {
                    if(t<.035*j)continue;
                    V wake=path.Position(t-.035*j);
                    m.Haze(wake,r,u,2.4+j*1.65,j==1?0xFF8124:0x363D45,143-21*j,i+t);
                }
            if(t<4.2&&(i<2||fine&&i%3==0))
            {
                double heat=Math.Min(1,(4.2-t)*.62),flicker=1+.22*Math.Sin(21*t+i*13);
                V q=p+Z*(i==0?19:10);
                if(i<2)
                {
                    m.Fire(q+Z*6,r,u*(1.71*flicker),(i==0?12:7)*heat,0xDF421D,0xFF9F2B,t*2+i,false);
                    m.Haze(q,r,u,22*heat,0xFF632B,64*heat,i);
                }
                m.Streak(q,q+Z*(21*flicker*heat)+x*(4*heat),3.7*heat,0xFFAE45);
            }
        }
        if(t<7.5)
            for(int i=0;i<(fine?10:5);i++)
            {
                double f=(t*.63+i*.207)%1;
                if(t<f/.63)continue;
                double amount=Math.Min(1,(7.5-t)*.42);
                V q=paths[0].Position(t-f/.63)+new V(f*46+9*Math.Sin(i),15*Math.Cos(i),20+f*121);
                m.Haze(q,r,u,8+27*f,i%2==0?0x253043:0x4C5560,145*amount*(1-f*f),i*.6+f);
            }
        return m.Sorted();
    }
}
