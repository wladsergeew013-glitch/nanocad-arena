namespace CadDustLab;
internal static partial class WorldArt
{
    // Fit a support plane to four wheel or foot contacts. Rotate the 3D
    // primitives before lighting and projection, including the selected module.
    internal static V GroundFrame(Scene scene,BaseView b,ref V center)=>GroundFrame(scene,b.Unit,b.Course,ref center);
    internal static V GroundFrame(Scene scene,int unit,double course,ref V center)
    {
        V forward=new(Math.Cos(course),Math.Sin(course),0),side=Z.Cross(forward);
        double length=unit==1?42:73,width=unit==1?35:46;
        V a=forward*length,c=side*width;
        double fl=scene.RoadLevel(center+a+c),fr=scene.RoadLevel(center+a-c);
        double bl=scene.RoadLevel(center-a+c),br=scene.RoadLevel(center-a-c);
        double pitch=(fl+fr-bl-br)/(4*length),roll=(fl+bl-fr-br)/(4*width);
        V normal=(Z-forward*pitch-side*roll).Unit;
        double ground=Math.Max(scene.RoadLevel(center),(fl+fr+bl+br)*.25);
        center=center with{Z=ground-64+26*Strongholds.Scale(unit)/normal.Z};
        return normal;
    }

    internal static IEnumerable<Patch> Vehicle(V eye,bool machine,int type,V v,double course,double travel,double time,int module=0,double scale=1,V up=default,double? yaw=null,double elevation=0,double flash=0,int emitterSide=1,Rig equipment=default,Pods poses=default)
    {
        const int carbon=0x172333,dark=0x253448,steel=0x51677C,bone=0xC2D3D7,glass=0x18536C,
            amber=0xFF763E,lamp=0xFFF0B4,sea=0x277D85,glow=0x5DFFDA;
        var m=new Mesh(eye,machine?-5010:-5011,scale,v);
        m.Tilt(up);
        V x=new(Math.Cos(course),Math.Sin(course),0),y=Z.Cross(x);
        bool near=(eye-v).Length<640;
        if(type==3)v+=Z*(2.5*Math.Sin(time*2.7));
        V P(double a,double b,double h)=>v+x*a+y*b+Z*h;
        void Hull(double a,double b,double width,double depth,int color,double tip=1)=>
            m.Round(P(0,0,a),P(0,0,b),x,width,depth,color,tip,near);
        void Slab(double a,double b,double h,double l,double w,double thick,int color,double tip=1)=>
            m.Part(P(a,b,h),P(a,b,h+thick),x,l,w,color,tip);
        if(type==4&&!machine)
        {
            // Bastion. Centred cockpit, short load-bearing legs and offset forearms.
            const int plate=0x456789,edge=0xF5AF51;
            double swing=Math.Sin(travel/15);
            for(int s=-1;s<=1;s+=2)
            {
                double lift=Math.Max(0,s*Math.Cos(travel/15))*5;
                V hip=P(-4,s*11,0),joint=P(6+s*4*swing,s*14,-10+lift),ankle=P(s*8*swing,s*15,-22+lift);
                m.Round(hip,joint,y,7.7,7.4,steel,.8);
                m.Round(joint-y*8,joint+y*8,x,6.6,6.6,carbon,1,near);
                m.Part(ankle,joint,y,8.5,8,plate,.91);
                m.Part(joint+x*8-Z*2,joint+x*10+Z*5,y,6,3,bone,.7);
                m.Part(ankle-Z*(4+lift*.35),ankle+Z*3+x*2,y,9.5,12,carbon,.79);
                m.Part(ankle+x*10-Z*2,ankle+x*11+Z*2,y,8,2,edge,.85);
                var elbow=P(-2,s*25,12);
                m.Round(P(-4,s*18,23),elbow,y,7,6,carbon,.8);
                Slab(0,s*24,20,13,9,13,plate,.74);
                Slab(0,s*24,20,14,9.5,3,amber,.94);
                Slab(1,s*24,31,9,7,3,bone,.66);
                m.Round(elbow-y*8,elbow+y*8,x,7,7,steel);
                var hand=elbow+x*(s==1?21+4*swing:18)-Z*4;
                m.Round(elbow,hand,y,8,8,plate,.89,near);
                m.Round(hand-x*3,hand+x,y,8,8,edge);
                if(s==1)
                {
                    m.Round(hand+x,hand+x*7,y,7,7,carbon,1.1);
                    for(int i=-1;i<=1;i++)m.Part(hand+x*4+Z*(i*5),hand+x*12+Z*(i*4),y,6,2.7,bone,.75);
                }
                else m.Round(hand,hand+x*15,y,4.4,4.4,carbon,.88);
                Slab(-14,s*11,17,5,5,20,steel,.82);
                Slab(-14,s*11,35,4,4,2,edge);
            }
            Hull(-3,6,15,14,carbon);
            Hull(6,24,16,15,plate,1.29);
            Hull(24,33,20,19,steel,.52);
            m.Round(P(5,0,20),P(16,0,21),y,11,11,carbon,.93,near);
            m.Round(P(16,0,21),P(21,0,21),y,8.4,7.6,edge,.54,near);
            Slab(17,0,22,4,6,2,lamp);
            Slab(15,0,5,4,10,7,amber,.83);
        }
        else if(type==4)
        {
            // Monolith. Divided tracked pods and a faceted luminous mantle.
            for(int s=-1;s<=1;s+=2)
            {
                m.Round(P(0,24*s,-14)-y*9,P(0,24*s,-14)+y*9,x,51,13,carbon,1,near);
                for(int i=-2;i<=2;i++)
                {
                    var q=P(17*i,25*s,-11);
                    m.Part(q,q+x*5+Z*14,x,8,10,sea,.86);
                    m.Part(q+Z*4+y*10*s,q+x*3+Z*7+y*10*s,x,7,1,glow,.87);
                }
                m.Part(P(-35,20*s,6),P(34,20*s,6),y,10,6,steel,.58);
                m.Round(P(4,s*10,20),P(58,s*10,17),y,5,5,dark,.72);
                m.Round(P(46,s*10,18),P(49,s*10,18),y,4.8,4.8,glow);
            }
            Hull(-16,4,47,24,dark,.94);Hull(4,8,43,23,glow,.87);
            Hull(8,19,34,25,sea,.85);Hull(19,31,30,22,steel,.39);
            m.Round(P(15,0,14),P(31,0,14),y,10,8,carbon,.66);
            m.Round(P(31,0,14),P(33,0,14),y,5,3,glow);
        }
        else if(!machine)
        {
            if(type==1)
            {
                // Outrider. Exposed roll cage, open wheel arches and a low sloping nose.
                Slab(0,0,-13,36,17,9,carbon,.9);
                Slab(0,0,-5,39,19,10,amber,.89);
                m.Part(P(8,0,6),P(39,0,1),y,17,5,steel,.8);
                Slab(-4,0,4,19,15,16,glass,.67);
                Slab(-6,0,20,14,12,3,bone);
                Slab(-28,0,6,6,16,7,dark,.78);
                Slab(37,0,-7,4,20,4,carbon);
                foreach(int s in new[]{-1,1})
                {
                    m.Part(P(17,s*15,4),P(7,s*11,21),y,1.6,1.6,carbon);
                    m.Part(P(-21,s*14,5),P(-18,s*11,21),y,1.8,1.8,carbon);
                    m.Part(P(-20,s*16,6),P(17,s*16,6),y,1.6,2.2,bone);
                    Slab(35,s*10,1,4,5,3,lamp);
                    foreach(int k in new[]{-1,1})
                    {
                        V hub=P(k*25,s*21,-12);
                        m.Round(hub-y*7,hub+y*7,x,14,14,carbon,1,near);
                        V face=hub+y*(s*7);
                        m.Round(face,face+y*(s*1),x,9,9,steel,.9);
                        m.Round(face+y*s,face+y*(s*2),x,5,5,amber);
                        if(near)
                        {
                            V d=(x*Math.Cos(travel/14)+Z*Math.Sin(travel/14))*4.5;
                            m.Part(face+y*(s*2.4)-d,face+y*(s*2.4)+d,y,.7,1.2,bone);
                            Slab(k*25,s*21,2.5,12,8,2,dark);
                        }
                    }
                }
            }
            else if(type==2)
            {
                // Rhino. Broad segmented skirts and an offset, stepped turret.
                foreach(int s in new[]{-1,1})
                {
                    m.Round(P(0,s*21,-14)-y*9,P(0,s*21,-14)+y*9,x,51,13,carbon,1,near);
                    for(int i=-2;i<=2;i++)
                    {
                        if(near)
                        {
                            m.Round(P(i*17,s*29,-15),P(i*17,s*31,-15),x,8,8,steel);
                            m.Round(P(i*17,s*31,-15),P(i*17,s*32,-15),x,3,3,carbon);
                        }
                        Slab(i*17,s*24,-9,7.7,8,11,i==1?amber:steel,.86);
                    }
                }
                Slab(0,0,-7,46,26,14,dark,.81);
                Slab(0,0,7,36,22,4,bone,.86);
                Slab(30,0,8,6,18,3,amber);
            }
            else
            {
                // Kestrel. Two lift fans, swept wings, split tail.
                m.Round(P(-42,0,1),P(18,0,0),y,9,9,steel,1.8,near);
                m.Round(P(18,0,0),P(43,0,-4),y,16,14,bone,.4,near);
                m.Round(P(1,0,9),P(32,0,4),y,12,12,glass,.67,near);
                foreach(int s in new[]{-1,1})
                {
                    m.Part(P(7,s*8,3),P(-12,s*44,6),x,18,4,amber,.65);
                    m.Part(P(-29,s*4,5),P(-44,s*13,23),x,10,3,amber,.48);
                    V hub=P(-10,s*41,8);
                    m.Round(hub-Z*9,hub+Z*4,x,16,16,carbon,1.14,near);
                    m.Round(hub+Z*4,hub+Z*6,x,18,18,bone,1,near);
                    m.Round(hub+Z*6,hub+Z*6.5,x,15,15,steel,1,near);
                    for(int j=0;near&&j<3;j++)
                    {
                        double a=time*11+j*Math.PI/3;
                        V d=x*Math.Cos(a)+y*Math.Sin(a);
                        m.Part(hub+Z*7-d*14,hub+Z*7+d*14,Z,.8,2.1,dark);
                    }
                    m.Round(hub+Z*7,hub+Z*9,x,5,5,amber);
                    m.Round(hub-Z*8,hub-Z*16,x,9,9,lamp,.34);
                }
            }
        }
        else if(type==3)
        {
            // Vault. A broad swept manta wing, a split prow and two trailing fins.
            const int obsidian=0x203147,alloy=0x527989,ceramic=0x97D6D6,cyan=0x72FFF3;
            m.Round(P(-44,0,1),P(16,0,3),y,8,7,obsidian,1.9,near);
            m.Round(P(16,0,3),P(48,0,-6),y,15,12,sea,.06,near);
            m.Round(P(-21,0,10),P(12,0,14),y,8,5,alloy,1.1);
            m.Round(P(12,0,14),P(32,0,2),y,8,5,cyan,.12);
            foreach(int k in new[]{-1,1})
            {
                V root=P(11,10*k,4),joint=P(0,39*k,11),wing=P(-36,80*k,0);
                m.Part(root,joint,x,28,8,sea,.74);
                m.Part(joint,wing,x,21,6,obsidian,.08);
                m.Part(root+Z*6,joint+Z*5,x,23,3,alloy,.8);
                m.Part(joint+Z*5,wing+Z*2,x,18,3,ceramic,.06);
                m.Part(root+x*27,joint+x*20,x,3,5,obsidian,.76);
                m.Part(joint+x*20,wing,x,3,4,cyan,.26);
                m.Part(P(20,k*12,6),P(54,k*6,-9),y,5,7,obsidian,.13);
                m.Part(P(28,k*16,6),P(49,k*8,-6),y,2,2,glow,.48);
                m.Part(P(-13,19*k,6),P(-51,33*k,29),y,6,8,sea,.14);
                m.Part(P(-24,23*k,18),P(-51,33*k,30),y,2,2,glow,.26);
                m.Round(P(-5,k*27,1),P(-37,k*36,-4),y,8,8,carbon,.74);
                m.Round(P(-37,k*36,-4),P(-46,k*39,-5),y,6,6,cyan,.22);
                if(near)for(int j=0;j<3;j++)
                {
                    var p=P(14-j*7,k*29,13);
                    m.Part(p,p-x*3+y*(k*11)+Z*4,x,1.6,1.35,obsidian);
                }
            }
            m.Part(P(24,0,-7),P(-24,0,-9),y,5,3,0x37DAC5,.47);
        }
        else if(type==1)
        {
            // Glint. A floating shield hull with two outriggers and a suspended drive.
            const int jade=0x197984,light=0x49BDB6,pearl=0xC5E5D9;
            v+=Z*(1.9*Math.Sin(time*2.7));
            m.Round(P(-44,0,0),P(-9,0,0),y,13,6,carbon,2.1,near);
            m.Round(P(-9,0,0),P(24,0,-1),y,27,13,jade,.38,near);
            m.Round(P(-27,0,6),P(-6,0,10),y,15,7,light,1.08,near);
            m.Round(P(-6,0,10),P(19,0,3),y,16,8,carbon,.34,near);
            m.Round(P(-3,0,10),P(13,0,8),y,10,7,0x337F98,.33,near);
            m.Part(P(20,0,0),P(24,0,0),y,7,2,glow,.61);
            m.Round(P(-10,0,-10),P(-10,0,-15),x,20,17,carbon,.8);
            m.Round(P(-10,0,-15),P(-10,0,-17),x,15,13,glow,.85);
            foreach(int k in new[]{-1,1})
            {
                V stern=P(-46,k*24,3),root=P(-12,k*25,1),elbow=P(23,k*23,2),nose=P(62,k*12,-4);
                m.Round(stern,root,y,6,4,0x246072,2.3,near);
                m.Round(root,elbow,y,14,9,jade,.83,near);
                m.Round(elbow,nose,y,11.8,7.6,light,.12,near);
                m.Part(root+Z*8,elbow+Z*7,y,9,2,light,.84);
                m.Part(elbow+Z*7,nose+Z,y,7,2,pearl,.08);
                m.Part(P(0,37*k,1),P(26,34*k,1),Z,2,1.3,glow,.8);
                m.Part(P(26,34*k,1),nose,Z,1.8,1.2,glow,.08);
                m.Part(P(-12,k*20,9),P(-45,k*28,20),y,7,4,pearl,.11);
                m.Part(P(-20,k*25,10),P(-43,k*32,16),y,3,2,jade,.08);
                m.Round(P(-39,k*23,1),P(-48,k*23,1),y,7,5,carbon,.86);
                m.Round(P(-48,k*23,1),P(-50,k*23,1),y,5,3,glow,.92);
                foreach(int j in new[]{-1,1})
                {
                    var n=P(18*j,k*25,-6);
                    m.Round(n,n-Z*5,x,12,8,dark,.8);
                    m.Round(n-Z*5,n-Z*(7+.6*Math.Sin(time*5+j)),x,9,5,glow,.66);
                }
                if(near)for(int j=0;j<4;j++)m.Part(P(-6+j*6,k*22,10),P(-3+j*6,k*31,9),x,1.4,.65,carbon);
            }
            m.Round(P(-11,0,13),P(-11,0,23),x,17,14,0x314D5E,.65);
            m.Part(P(-9,0,20),P(13,0,16),y,10,4,light,.64);
        }
        else
        {
            Hull(-13,6,32,28,dark,1.12);
            m.Round(P(-21,0,8),P(16,0,9),y,22,19,steel,1.12,near);
            m.Round(P(16,0,9),P(29,0,6),y,24,21,sea,.55,near);
            Slab(27,0,4,3,11,10,carbon,.8);
            Slab(30,0,7,1.2,7,3,glow);
            for(int sign=-1;sign<=1;sign+=2)
            {
                m.Part(P(-16,20*sign,8),P(-10,26*sign,28),x,10,7,steel,.77);
                m.Round(P(-18,26*sign,28),P(10,26*sign,28),y,7,7,dark,1,near);
                m.Round(P(10,26*sign,28),P(14,26*sign,28),y,6.1,6.1,glow,.58);
            }
            Hull(6,10,36,31,glow,.93);
            Hull(10,21,34,29,sea,.37);
            m.Round(P(15,0,2),P(26,0,2),y,12,10,carbon,.73);
            m.Round(P(26,0,2),P(27,0,2),y,7,6,glow);
            {
                // Hive. Six articulated legs with alternating support tripods.
                for(int i=0;i<6;i++)
                {
                    double a=(i+.5)*Math.Tau/6;
                    V d=x*Math.Cos(a)+y*Math.Sin(a),u=Z.Cross(d);
                    double turn=travel/12+i*Math.PI;
                    V knee=v+d*44+Z*12+x*(4*Math.Sin(turn));
                    V toe=v+d*57-Z*(26-7*Math.Max(0,Math.Cos(turn)))+x*(9*Math.Sin(turn));
                    m.Round(v+d*18-Z*3,knee,u,8,8,steel,.74);
                    m.Round(knee-u*7,knee+u*7,d,8,8,carbon);
                    m.Round(knee,toe,u,7,7,sea,.32);
                    m.Round(knee+u*7,knee+u*9,d,5,5,glow,.83);
                    m.Part(knee+d*3,knee+(toe-knee)*.66+d*3,u,7,6,steel,.51);
                    m.Round(knee,knee+(toe-knee)*.16,u,7.6,7.6,glow,.93);
                    m.Part(toe,toe+Z*6,d,5,4,dark,.75);
                }
                Hull(21,27,13,12,bone,.7);
            }
        }
        var mount=new Mount(type,machine,module,course,yaw??course,elevation);
        FitVisual(m,module,type,machine,v,mount,near,flash,emitterSide);
        if(equipment.Armed||equipment.Armor.Kind!=0||equipment.Main.Level>1)
            Extras(m,v,type,machine,course,mount,equipment,poses,near);
        return m.Sorted();
    }
}
