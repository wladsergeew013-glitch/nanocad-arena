namespace CadDustLab;
internal static partial class WorldArt
{
    // Fit a support plane to four wheel or foot contacts. Rotate the 3D
    // primitives before lighting and projection, including the selected module.
    internal static V GroundFrame(Scene scene,BaseView b,ref V center)=>GroundFrame(scene,b.Unit,b.Course,ref center);
    internal static V GroundFrame(Scene scene,int unit,double course,ref V center)
    {
        V forward=new(Math.Cos(course),Math.Sin(course),0),side=Z.Cross(forward);
        double length=Titan.Is(unit)?Titan.Length(unit)*.78:unit==1?42:73,width=Titan.Is(unit)?Titan.Width(unit)*.78:unit==1?35:46;
        V a=forward*length,c=side*width;
        double fl=scene.RoadLevel(center+a+c),fr=scene.RoadLevel(center+a-c);
        double bl=scene.RoadLevel(center-a+c),br=scene.RoadLevel(center-a-c);
        double pitch=(fl+fr-bl-br)/(4*length),roll=(fl+bl-fr-br)/(4*width);
        V normal=(Z-forward*pitch-side*roll).Unit;
        double ground=Math.Max(scene.RoadLevel(center),(fl+fr+bl+br)*.25);
        center=center with{Z=ground-64+26*Strongholds.Scale(unit)/normal.Z};
        return normal;
    }

    internal static IEnumerable<Patch> Vehicle(V eye,bool machine,int type,V v,double course,double travel,double time,double scale=1,V up=default,double? yaw=null,double elevation=0,double flash=0,int emitterSide=1,Rig equipment=default,Pods poses=default,GeometryScratch? scratch=null,bool tagSockets=false,ArmyPaint.Rack? previewPaint=null,bool engineOn=false,PlumeView plume=default,double coarseness=0)
    {
        const int carbon=0x172333,dark=0x253448,steel=0x51677C,bone=0xC2D3D7,glass=0x18536C,
            amber=0xFF763E,lamp=0xFFF0B4,sea=0x277D85,glow=0x5DFFDA;
        var m=new Mesh(eye,machine?-5010:-5011,scale,v,scratch){VapourView=plume,Coarseness=coarseness>1.16?coarseness:0};
        m.Uniform((previewPaint??ArmyPaint.Active).For(machine));
        m.Tilt(up);
        V x=new(Math.Cos(course),Math.Sin(course),0),y=Z.Cross(x);
        if(type==3)v+=Z*(2.5*Math.Sin(time*2.7));
        V P(double a,double b,double h)=>v+x*a+y*b+Z*h;
        void Slab(double a,double b,double h,double l,double w,double thick,int color,double tip=1)=>
            m.Part(P(a,b,h),P(a,b,h+thick),x,l,w,color,tip);
        if(type==Titan.Colossus)
        {
            m.Gear=true;
            Spire(m,v,x,y,travel,scale,time);
            SpireHead(m,v,new Mount(type,machine,0,course,yaw??course,elevation),poses,flash,time);
            m.Gear=false;
            return m.Sorted();
        }
        if(type==Titan.Rampart)
        {
            m.Gear=true;
            var turret=new Mount(type,machine,0,course,yaw??course,elevation);
            RampartHull(m,v,x,y,travel,scale);
            RampartTurret(m,v,x,y,turret,poses,flash,emitterSide);
            m.Gear=false;
            return m.Sorted();
        }
        if(type==4&&!machine)
        {
            m.Gear=true;
            BastionShell(m,v,x,y,course,travel,equipment,poses,tagSockets);
            m.Gear=false;
        }
        else if(machine&&type is 1 or 4)
        {
            v+=Z*(Mount.Hover(type,machine)*Math.Sin(time*2.7));
            m.Gear=true;
            GravShell(m,v,x,y,type==4,engineOn,time);
            m.Gear=false;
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
                        m.Round(hub-y*7,hub+y*7,x,14,14,carbon,1,true);
                        V face=hub+y*(s*7);
                        m.Round(face,face+y*(s*1),x,9,9,steel,.9);
                        m.Round(face+y*s,face+y*(s*2),x,5,5,amber);
                        V d=(x*Math.Cos(travel/14)+Z*Math.Sin(travel/14))*4.5;
                        m.Part(face+y*(s*2.4)-d,face+y*(s*2.4)+d,y,.7,1.2,bone);
                        Slab(k*25,s*21,2.5,12,8,2,dark);
                    }
                }
            }
            else if(type==2)
            {
                m.Gear=true;
                CarrierShell(m,v,x,y,travel,scale);
                m.Gear=false;
            }
            else
            {
                // Kestrel. Two lift fans, swept wings, split tail.
                m.Round(P(-42,0,1),P(18,0,0),y,9,9,steel,1.8,true);
                m.Round(P(18,0,0),P(43,0,-4),y,16,14,bone,.4,true);
                m.Round(P(1,0,9),P(32,0,4),y,12,12,glass,.67,true);
                foreach(int s in new[]{-1,1})
                {
                    m.Part(P(7,s*8,3),P(-12,s*44,6),x,18,4,amber,.65);
                    m.Part(P(-29,s*4,5),P(-44,s*13,23),x,10,3,amber,.48);
                    V hub=P(-10,s*41,8);
                    m.Round(hub-Z*9,hub+Z*4,x,16,16,carbon,1.14,true);
                    m.Round(hub+Z*4,hub+Z*6,x,18,18,bone,1,true);
                    m.Round(hub+Z*6,hub+Z*6.5,x,15,15,steel,1,true);
                    for(int j=0;j<3;j++)
                    {
                        double a=time*11+j*Math.PI/3;
                        V d=x*Math.Cos(a)+y*Math.Sin(a);
                        m.Part(hub+Z*7-d*14,hub+Z*7+d*14,Z,.8,2.1,dark);
                    }
                    m.Round(hub+Z*7,hub+Z*9,x,5,5,amber);
                    m.Round(hub-Z*8,hub-Z*11,x,11,11,dark,.78);
                    m.Round(hub-Z*11,hub-Z*12,x,7,7,engineOn?lamp:carbon,.91);
                    if(engineOn)m.EnginePlume(hub-Z*12,Z*(-1)-x*.59,52+Math.Sin(time*27+s)*3,6.6,time+s*.11,false);
                }
            }
        }
        else if(type==3)
        {
            // Vault. A broad swept manta wing, a split prow and two trailing fins.
            const int obsidian=0x203147,alloy=0x527989,ceramic=0x97D6D6,cyan=0x72FFF3;
            m.Round(P(-44,0,1),P(16,0,3),y,8,7,obsidian,1.9,true);
            m.Round(P(16,0,3),P(48,0,-6),y,15,12,sea,.06,true);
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
                m.Round(P(-37,k*36,-4),P(-41,k*37,-4),y,6,6,alloy,.96);
                m.Round(P(-41,k*37,-4),P(-42,k*37,-4),y,5,5,engineOn?cyan:obsidian,.96);
                if(engineOn)m.EnginePlume(P(-42,k*37,-4),x*(-1)+y*(k*.12)-Z*.21,63+Math.Sin(time*21+k)*4,5.1,time+k*.13,true);
                for(int j=0;j<3;j++)
                {
                    var p=P(14-j*7,k*29,13);
                    m.Part(p,p-x*3+y*(k*11)+Z*4,x,1.6,1.35,obsidian);
                }
            }
            m.Part(P(24,0,-7),P(-24,0,-9),y,5,3,0x37DAC5,.47);
        }
        else
        {
            m.Gear=true;
            HiveShell(m,v,x,y,travel,scale);
            m.Gear=false;
        }
        // The same fitted rig drives the world, workshop, hangar and gallery.
        int module=equipment.Main.Kind;
        var mount=new Mount(type,machine,module,course,yaw??course,elevation);
        if(tagSockets)m.SurfaceId=0;
        if(!Rig.Bastion(type,machine))FitVisual(m,module,type,machine,v,mount,true,flash,emitterSide);
        if(equipment.Armed||equipment.Armor.Kind!=0||equipment.Main.Level>1)
            Extras(m,v,type,machine,course,mount,equipment,poses,true,tagSockets);
        return m.Sorted();
    }
}
