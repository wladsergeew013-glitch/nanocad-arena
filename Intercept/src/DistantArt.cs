namespace CadDustLab;

internal static partial class WorldArt
{
    // At small screen sizes keep the silhouette, gait, weapon, faction and
    // impact flash. The scope restores the same model seen at close range.
    internal static IEnumerable<Patch> DistantSoldier(ActorView actor,V eye,double pixels,GeometryScratch scratch)
    {
        bool machine=actor.IsCt,small=pixels<17,near=pixels>42;
        var foot=actor.Eye-Z*64;
        var m=new Mesh(eye,-2000-actor.Id,pivot:foot+Z*37,scratch:scratch);
        var f=new V(Math.Sin(actor.Heading),Math.Cos(actor.Heading),0);
        var r=new V(f.Y,-f.X,0);
        double stride=actor.Speed<8?0:Math.Sin(actor.WalkPhase*Math.Tau);
        double bend=actor.Working?7:Math.Abs(stride)*2;
        bool heavy=actor.Suit==2,prism=machine&&actor.Suit==3;
        bool edges=machine&&(prism||actor.Kit=="knife")&&!actor.Working;
        double broad=heavy?1.2:actor.Suit==0?.93:1;
        V hip=foot+Z*(33-bend),chest=foot+Z*(54-bend)+f*2,neck=chest+Z*4+f;
        int plate=actor.Hit?0xFFCC78:prism?0x30435F:machine?0x1B9A97:0xBE5933;
        int cloth=machine?0x304354:0x43556B;
        int visor=machine?0x88FFE4:0xFFBB55;
        const int carbon=0x1B2A38;
        m.Part(hip-Z*4,chest+Z*2,r,8*broad,6.6,cloth,1.42);
        m.Part(hip+Z*8,chest+Z*2,r,10*broad,7.8,plate,1.16);
        if(prism)
        {
            // The low faceted head and paired powered blades stay distinct
            // from the rifle chassis even before the scope resolves its mesh.
            m.Part(chest-Z*5,chest+Z*8+f*3,r,13.8,10,plate,.66);
            m.Part(chest+Z*1+f*10,chest+Z*5+f*11,r,8.5,2,visor,.58);
            m.Part(chest+Z*3-f*6,chest+Z*14-f*4,r,4.2,4,cloth,.52);
            if(near)for(int s=-1;s<=1;s+=2)
            {
                V ridge=chest+r*(s*10.4);
                m.Part(ridge-Z*5+f*6,ridge+Z*9-f*3,r,3,4,carbon,.65);
                m.Part(ridge-Z*3+f*9,ridge+Z*3+f*8,r,1.4,1.8,visor);
            }
        }
        else if(near)
        {
            m.Round(neck-Z*2,neck+Z*8+f*2,r,7.2,7,machine?0x274159:0xADC3CD,.97);
            m.Round(neck+Z*8+f*2,neck+Z*12+f*2,r,7,7,machine?0x525D73:0xCCD4D8,.55);
            m.Part(chest+Z*2+f*7,chest-Z*4+f*7,r,9,3,cloth,.8);
            m.Part(hip+Z*3-f*9,chest-f*10,r,7,4,actor.Engineer?0xE2A74D:carbon);
            if(machine)m.Part(hip-f*5+Z*8,chest+Z*5-f*6,r,6,6,0x446174,1.3);
        }
        else m.Part(neck-Z*2,neck+Z*11+f*2,r,7.2,7,machine?0x274159:0xAEC3C7,.97);
        if(!small)
        {
            if(!prism)m.Part(neck+Z*6+f*7,neck+Z*2+f*7,r,6,2,visor);
            if(!near)m.Part(hip+Z*2-f*7,chest-f*8,r,7,4,actor.Engineer?0xE2A74D:carbon);
            m.Part(hip-Z*5,hip+Z*4,r,9,7,carbon,1.1);
        }
        for(int i=-1;i<=1;i+=2)
        {
            V ankle=foot+r*(i*(machine?10:6))+f*(i*stride*13)+Z*(1+Math.Max(0,-i*stride)*4);
            var thigh=hip+r*(i*5.4);
            if(small)m.Part(ankle,thigh,r,3.8,4.6,cloth,1.26);
            else
            {
                V knee=(ankle+thigh)*.5+f*(2+3*Math.Abs(stride));
                m.Part(ankle+f*2,knee,r,4.1,5,carbon,.9);
                m.Part(knee,thigh,r,4.3,5,cloth,1.25);
                m.Part(ankle,ankle+Z*5,r,4,6,carbon);
            }
            V shoulder=chest+r*(i*12*broad);
            V wrist=edges?chest+f*(16-i*stride*6)+r*(i*15)-Z*(8+i*stride*3):
                chest+f*(i>0?9:19)+r*5-Z*(actor.Working?18:5);
            if(heavy&&!small)
            {
                m.Part(shoulder-Z*7+r*(i*2),shoulder+Z*6,r,7.7,8.1,plate,.83);
                m.Part(ankle+Z*8+f*3,thigh-Z*9+f*4,r,4,3.8,plate,1.4);
                if(near)m.Part(shoulder+Z*5,shoulder+Z*7,r,6.7,6.9,machine?0xBBD8E0:0x9FB1C2,.84);
            }
            if(edges)
            {
                if(near)
                {
                    m.Round(wrist-f*4,wrist+f*4,r,5,5,plate,.88);
                    m.Part(wrist+f*3,wrist+f*6,r,4.6,4.6,carbon,.74);
                }
                V tip=wrist+f*23+r*(i*5)-Z*10;
                m.Part(wrist,tip,r,3.2,4,visor,.12);
                if(!small)m.Part(wrist+Z*2,tip+Z*.8,r,3,2.4,plate,.24);
            }
            if(small)m.Part(shoulder,wrist,r,4.3,4,plate,.66);
            else
            {
                var elbow=shoulder+f*4-Z*12;
                if(near)
                {
                    m.Round(elbow,shoulder+Z*3,r,3.8,4,cloth,1.3);
                    m.Round(shoulder-Z*5,shoulder+Z*5,r,6.6*broad,7,plate,.83);
                    m.Part(shoulder+f*6,shoulder+f*6+Z*2,r,4,1,machine?visor:0xF5C45A);
                    m.Part(elbow+f*3,elbow+f*4-Z*3,r,3.6,2.6,carbon);
                }
                else m.Part(shoulder+Z*2,elbow,r,4.9,5,plate,.76);
                m.Part(elbow,wrist,r,3.5,4,cloth,.86);
            }
        }
        if(actor.Medic||actor.Engineer)
        {
            int role=actor.Hit?0xFFCE94:actor.Medic?Porcelain:SignalYellow;
            m.Part(chest-f*13-Z*16,chest-f*12+Z*4,r,10,5,role,.89);
            m.Part(neck+Z*9,neck+Z*13,r,8.2,8.5,role,.71);
            for(int s=-1;s<=1;s+=2)
            {
                V pad=chest+r*(s*14);
                m.Part(pad-Z*5,pad+Z*6,r,7.6,9,role,.91);
                if(near&&actor.Medic)CrossBadge(m,pad+f*9.15,r,3.82,0x088861);
                if(near&&actor.Engineer)m.Part(pad-r*2+f*9-Z*4,pad+r*2+f*9+Z*4,r,1.52,.68,carbon);
            }
            if(near&&actor.Medic)CrossBadge(m,chest-f*18.4-Z*6,r,6,0x088861);
        }
        if(!actor.Working&&!edges)
        {
            var grip=chest+r*5-Z*3;
            var longGun=actor.Kit is "salvo" or "icebreaker";
            var end=grip+f*(actor.Kit=="knife"?22:longGun?46:37);
            if(near)
            {
                m.Part(grip-f*9,grip+f*2,r,3.6,4,cloth);
                m.Part(grip+f*9,grip+f*8-Z*8,r,2.5,3.2,carbon);
                m.Part(grip+f*2+Z*4,grip+f*10+Z*4,r,2,2,carbon);
            }
            m.Part(grip,grip+f*21,r,longGun?5:3.4,longGun?6:4,carbon);
            m.Part(grip+f*20,end,r,longGun?4:1.75,longGun?4:1.75,carbon);
        }
        return m.Sorted();
    }

    private static IEnumerable<Patch> DistantVehicle(BaseView b,V eye,V center,V normal,double time)
    {
        bool east=b.East;
        var m=new Mesh(eye,east?-5010:-5011,Strongholds.Scale(b.Unit),center);
        m.Tilt(normal);
        var f=new V(Math.Cos(b.Course),Math.Sin(b.Course),0);var r=Z.Cross(f);
        int armor=east?0x306C78:0x63778A;
        int band=east?0x46E4CA:0xF07832;
        int light=east?0xADFFEF:0xFFF0CA;
        const int dark=0x172637;
        if(b.Unit==3||east&&b.Unit==1)center+=Z*((b.Unit==3?2.5:1.9)*Math.Sin(time*2.7));
        V P(double x,double y=0,double h=0)=>center+f*x+r*y+Z*h;
        if(b.Unit==3)
        {
            m.Part(P(-43),P(16,0,2),r,8,7,armor,1.8);
            m.Part(P(16,0,2),P(46,0,-6),r,15,12,east?armor:0xBBD5DD,.22);
            m.Part(P(-3,0,9),P(29,0,6),r,10,10,dark,.72);
            for(int i=-1;i<=1;i+=2)
            {
                m.Part(P(6,i*8,3),P(-9,i*41,8),f,20,5,east?armor:band,.8);
                m.Part(P(-24,i*7,4),P(-45,i*(east?33:15),23),f,9,4,band,.42);
                if(east)
                {
                    m.Part(P(-6,i*39,8),P(-35,i*80,0),f,23,6,armor,.14);
                    m.Part(P(15,i*38,8),P(-35,i*80,0),f,4,4,band,.45);
                    m.Part(P(23,i*13,1),P(54,i*6,-9),r,6,7,dark,.12);
                    m.Part(P(-18,i*34,-4),P(-44,i*38,-5),r,6,6,band,.66);
                }
                else
                {
                    m.Round(P(-10,i*41,-2),P(-10,i*41,13),f,17,17,dark);
                    m.Round(P(-10,i*41,13),P(-10,i*41,16),f,17,17,0xC2D3D7);
                    m.Round(P(-10,i*41,16),P(-10,i*41,18),f,12,12,armor);
                }
            }
        }
        else if(b.Unit==4&&!east)
        {
            m.Part(P(0,0,-4),P(0,0,28),f,16,15,armor,1.35);
            m.Part(P(13,0,16),P(22,0,22),r,12,9,band,.73);
            for(int i=-1;i<=1;i+=2)
            {
                m.Part(P(0,10*i,-26),P(0,10*i),r,8,10,dark);
                m.Part(P(-2,24*i,12),P(0,23*i,29),f,14,9,armor);
                m.Part(P(0,22*i,9),P(27,22*i,9),r,7,8,band,.85);
            }
            return m.Sorted();
        }
        else
        {
            bool lightHull=b.Unit==1;
            double width=lightHull?18:23,span=lightHull?35:44;
            m.Part(P(-span,0,-6),P(span,0,-6),r,width,13,armor,.9);
            m.Part(P(-span*.7,0,6),P(span*.5,0,5),r,width*.87,8,dark,.84);
            for(int i=-1;i<=1;i+=2)
            {
                double offset=(width+4)*i;
                if(lightHull&&east)
                {
                    m.Part(P(-29,offset,-6),P(33,offset,-4),r,7,9,armor,.61);
                    m.Part(P(-27,offset,2),P(31,offset,3),r,5,2.1,band,.74);
                }
                else if(lightHull)
                {
                    for(int j=-1;j<=1;j+=2)
                        m.Round(P(22*j,offset-i*6,-13),P(22*j,offset+i*5,-13),Z,12,12,dark);
                }
                else
                {
                    m.Part(P(-span,offset,-14),P(span,offset,-14),r,7,12,dark);
                    m.Part(P(-span+4,offset,0),P(span-3,offset,0),r,8,5,armor);
                }
                m.Part(P(-24,offset,5),P(-9,offset,5),r,6,3,band);
                m.Part(P(span-5,width*i*.69,-7),P(span+1,width*i*.69,-7),r,4,2,light);
            }
        }
        var rig=new Mount(b.Unit,east,b.Module,b.Course,b.Azimuth??b.Course,b.Elevation);
        var pivot=center+rig.Pivot;var tip=center+rig.Tip(b.Module,b.Hand);
        m.Part(pivot-Z*5,pivot+Z*6,f,13,10,armor,.84);
        m.Part(pivot,tip,rig.Side,b.Unit==1?2.7:4,3.5,b.Flash>0?light:dark,.83);
        return m.Sorted();
    }
}
