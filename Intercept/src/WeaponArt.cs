namespace CadDustLab;

internal static partial class WorldArt
{
    // Painted edges are actual faces. Both the CAD vector host and the desktop
    // renderer use these rings, with the same winding and eye-space rejection.
    private sealed partial class Mesh
    {
        public void Bevel(V a,V b,V across,double width,double depth,int color,double tip=1)
        {
            Size(ref a,ref b,ref across,ref width,ref depth);
            V ax=(b-a).Unit,h=ax.Cross(across).Unit,w=h.Cross(ax);
            double t=Math.Min(width,depth)*.36;
            Span<V> ring=stackalloc V[8]{
                w*(-width+t)-h*depth,w*(width-t)-h*depth,w*width-h*(depth-t),w*width+h*(depth-t),
                w*(width-t)+h*depth,w*(-width+t)+h*depth,w*(-width)+h*(depth-t),w*(-width)-h*(depth-t)};
            int Shade(V n)
            {
                double lit=.84+.26*n.Z-.11*n.Y-.12*n.X;
                int C(int v)=>Math.Clamp((int)((v&255)*lit),0,255);
                return Coated(color,C(color>>16)<<16|C(color>>8)<<8|C(color),n);
            }
            for(int i=0;i<8;i++)
            {
                V q=ring[i],r=ring[(i+1)%8];
                V normal=(r-q).Cross(b-a+q*(tip-1));
                if(normal.Dot(eye-a-q)>0)Quad(a+q,a+r,b+r*tip,b+q*tip,Shade(normal.Unit));
            }
            bool front=ax.Dot(eye-b)>0;
            if(!front&&ax.Dot(eye-a)>=0)return;
            var cap=Vertices(8);
            for(int i=0;i<8;i++)cap[i]=front?b+ring[i]*tip:a+ring[7-i];
            Add(cap,Shade(front?ax:ax*(-1)));
        }
    }

    // The top edge of the front blade, the ears of the rear notch and
    // the ADS eye share the same plane. Recoil moves the complete assembly.
    private static void OpenSight(Mesh m,WeaponMesh plan,V origin,V along,V right,
        V up,WeaponMotion motion)
    {
        const int carbon=0x101822,edge=0x33465A,metal=0x5E7285;
        int inlay=plan.Collective?0x9FEFE1:0xFFE4A2;
        double rear=plan.Pistol?12.4:14.1;
        double front=plan.FrontPost;
        if(front<=rear+2)front=plan.Collective?19.37:Math.Min(33,plan.Mouth.Y-4.1);
        // Keep the apparent tip small and the gap visible on short receivers.
        double half=Math.Clamp((front-1)*.0085,.164,.34);
        V At(double d)=>origin+along*d+up*plan.Sight;
        V a=At(rear),b=At(front);
        if(plan.Pistol&&!plan.Collective)
        {
            V slide=along*motion.Apply(default,Mechanism.Slide).Y;
            a+=slide;b+=slide;
        }
        m.Bevel(b-up*(plan.Pistol?2.36:plan.Sight-.54),b-up*.81,right,.55,.72,edge,.73);
        m.Part(b-up*1.14,b,right,half,.41,carbon);
        V stripe=b-along*.415;
        m.Part(stripe-up*.71,stripe-up*.15,right,half*.48,.018,inlay);
        m.Bevel(a-up*(plan.Pistol?2.09:plan.Sight*.68),a-up*.76,right,1.53,.81,edge,.89);
        m.Part(a-up*1.02,a-up*.71,right,1.37,.78,carbon);
        for(int s=-1;s<=1;s+=2)
        {
            V ear=a+right*(s*.775);
            m.Bevel(ear-up*.89,ear,right,.48,.72,carbon);
            V notch=ear-along*.735;
            m.Part(notch-up*.32,notch-up*.23,right,.258,.025,inlay);
            m.Part(notch-up*.87,notch-up*.74,right,.31,.024,metal);
        }
    }

    private static void FitWeapon(Mesh mesh,WeaponMesh plan,V origin,V along,V right,
        WeaponMotion motion,int lod,bool arm,Module attachments=Module.None,bool launcher=false,bool powered=false)
    {
        attachments=plan.ValidSights(attachments);
        V up=right.Cross(along);
        V Axis(V v)=>right*v.X+along*v.Y+up*v.Z;
        V At(V v)=>origin+Axis(v);
        foreach(ref readonly var p in plan.Parts.AsSpan())
        {
            if(p.Detail>lod)break;
            if(p.Stock==(arm?Stock.Shoulder:Stock.Link)||powered&&p.Stock==Stock.Shoulder)continue;
            if(p.Stock==Stock.Magazine&&(attachments&Module.Drum)!=0)continue;
            var a=At(motion.Apply(p.A,p.Motion));var b=At(motion.Apply(p.B,p.Motion));
            var x=Axis(p.Across);
            if(p.Corners==10)mesh.Round(a,b,x,p.Width,p.Depth,p.Color,p.Tip,lod==2&&p.Width>.95);
            else if(p.Corners==8&&lod>0)mesh.Bevel(a,b,x,p.Width,p.Depth,p.Color,p.Tip);
            else mesh.Part(a,b,x,p.Width,p.Depth,p.Color,p.Tip);
        }
        if(plan.Blade)return;
        Hardware(mesh,plan,origin,along,right,attachments);
        if(lod>0&&plan.OpenSights&&(attachments&Mounts.Optics)==0)
            OpenSight(mesh,plan,origin,along,right,up,motion);
        if((attachments&Module.Focus)!=0)
        {
            // The lens axis is shared with the ADS camera. The open centre
            // remains transparent in the CAD renderer as well as on desktop.
            V window=origin+along*(plan.Pistol?15.6:18)+up*plan.LensLine;
            int enamel=plan.Collective?0x50F4EC:0xFF8A41;
            V low=window-up*2.15;
            // A clamped bridge replaces a factory tube. Tall receivers need
            // a riser down to the actual rail, including on short carbines.
            mesh.Bevel(low-along*2.26-up*.64,low+along*4.08-up*.64,right,1.74,.34,WeaponMesh.Iron);
            for(int i=0;i<2;i++)
            {
                V lug=low+along*(i==0?-1.28:3.18);
                mesh.Part(lug-up*.53,lug-up*2.44,right,1.39,.83,WeaponMesh.Seal);
            }
            mesh.Bevel(low-along*1.65,low+along*2.54,right,2.77,.57,WeaponMesh.Seal);
            mesh.Part(low-along*1.76,low-along*1.65,right,1.58,.22,WeaponMesh.Iron);
            for(int s=-1;s<=1;s+=2)
            {
                V column=window+right*(2.33*s);
                V toe=column-up*1.92;
                mesh.Part(toe,column+up*1.44,right,.36,.91,WeaponMesh.Iron);
                V crown=window+right*(1.46*s)+up*2.14;
                mesh.Part(column+up*1.25,crown,along,.91,.36,WeaponMesh.Iron);
                if(lod==0)continue;
                V rail=column+right*(.28*s);
                mesh.Part(rail-up*1.61,rail+up*.84,right,.16,1.02,WeaponMesh.Alloy);
                mesh.Part(column-along*.93-up*1.44,column-along*.93+up*1.22,right,.27,.11,WeaponMesh.Seal);
                mesh.Part(crown-along*.96,column+up*1.22-along*.96,along,.08,.23,WeaponMesh.Seal);
                mesh.Part(rail-along*1.04-up*.74,rail-along*1.04-up*.26,right,.11,.08,enamel);
                mesh.Part(low+right*2*s-along*1.86,low+right*2*s-along*1.62,right,.13,.18,WeaponMesh.Alloy);
            }
            mesh.Part(window+up*2.14-right*1.61,window+up*2.14+right*1.61,along,.91,.36,WeaponMesh.Iron);
            if(lod>0)
            {
                mesh.Part(window+up*2.14-right*1.54-along*.96,window+up*2.14+right*1.54-along*.96,along,.08,.23,WeaponMesh.Seal);
                mesh.Part(low-along*1.83-right*.47,low-along*1.83+right*.47,along,.08,.11,enamel);
                mesh.Round(low+right*2.55,low+right*3.23,up,.72,.72,WeaponMesh.Iron);
                mesh.Round(low+right*3.22,low+right*3.31,up,.43,.43,WeaponMesh.Alloy);
            }
        }
        if((attachments&Module.Arc)!=0)
        {
            V m=At(plan.LauncherRoot);
            mesh.Bevel(m+up*1.55-along*1.13,m+up*1.55+along*6,right,1.22,.81,WeaponMesh.Iron);
            mesh.Round(m-along*.35,m+along*8.46,right,1.65,1.65,WeaponMesh.Seal);
            mesh.Round(m+along*8.35,m+along*8.61,right,1.49,1.49,WeaponMesh.Alloy);
            mesh.Round(m+along*8.61,m+along*8.65,right,1.18,1.18,0x0C1726);
            mesh.Round(m+along*7.1,m+along*8,right,1.77,1.77,WeaponMesh.Alloy);
            if(lod>0)
            {
                for(int j=0;j<3;j++)
                    mesh.Round(m+along*(.6+j*1.5),m+along*(1.32+j*1.5),right,1.76,1.76,
                        WeaponMesh.Iron);
                mesh.Round(m-along*.41,m-along*.35,right,1.06,1.06,WeaponMesh.Iron);
                int accent=plan.Collective?0x50F4EC:0xFF8A41;
                for(int side=-1;side<=1;side+=2)
                {
                    var outwards=right*side;
                    var strip=m+outwards*1.66+up*.16;
                    if(plan.Collective)
                    {
                        mesh.Bevel(strip+along*.34,strip+along*6.24,up,.94,.46,WeaponMesh.Plate,.78);
                        mesh.Bevel(strip+along*.82+outwards*.44,strip+along*5.97+outwards*.44,up,.54,.2,WeaponMesh.Seal);
                        for(int j=0;j<4;j++)
                        {
                            V glow=strip+along*(1.12+j*1.24)+outwards*.66;
                            mesh.Part(glow,glow+along*.76,up,.29,.08,launcher?WeaponMesh.Lamp:accent);
                        }
                    }
                    else
                    {
                        mesh.Bevel(strip+along*4.77,strip+along*6.72,up,.83,.33,WeaponMesh.Seal);
                        mesh.Part(strip+along*5.2+outwards*.35,strip+along*6.47+outwards*.35,up,.24,.09,launcher?WeaponMesh.Lamp:accent);
                    }
                }
                mesh.Round(m+along*6.76,m+along*7.03,right,1.83,1.83,accent);
            }
        }
    }

    internal static IEnumerable<Patch> DisplayWeapon(WeaponSpec kit,V eye,double t,bool collective=false,int paint=0,Module attachments=Module.None)
    {
        var plan=WeaponMesh.Get(kit,paint,collective);
        var mesh=new Mesh(eye,-2100);
        if(collective&&plan.Blade)
        {
            // Stagger the pair on the rack. Even seen broadside the two
            // emitters and the separate cutting edges remain visible.
            for(int s=-1;s<=1;s+=2)
            {
                var f=new V(.08*s,1,-.58).Unit;
                var r=new V(f.Y,-f.X,0).Unit;
                Shard(mesh,s,new(s*7.9,-23+s*1.6,-4.7+s*7.4),f,r,true,t,0);
            }
            return mesh.Sorted(true);
        }
        FitWeapon(mesh,plan,new(0,-plan.Center,plan.Pistol?1.92:1),new(0,1,0),new(1,0,0),WeaponMotion.At(kit,t,0),2,collective,attachments);
        return mesh.Sorted(true);
    }

    internal static ScreenPolygon[] FirstPerson(WeaponSpec kit,int paint,bool machine,bool ads,
        Module attachments,bool launcher,WeaponMotion motion,out V tip,int lift=0,int gripStep=0,bool powered=false,ArmyPaint? scheme=null)
    {
        var plan=WeaponMesh.Get(kit,paint,machine);
        attachments=plan.ValidSights(attachments);
        // Magnified optics have a separate sight picture. Only a reflex
        // housing stays in view when aiming through a removable sight.
        if(ads&&Optics.FullScreen(kit,attachments)){tip=default;return Array.Empty<ScreenPolygon>();}
        bool shortArm=kit.Category==3;
        if(plan.Blade&&!plan.Collective)return KnifeView(plan,motion,out tip);
        bool drum=plan.Hip&&(!plan.SideGrip||powered);
        bool rocket=kit.Shape=="rocket";
        V eye=rocket?new(-17.4,-3,11.8):plan.Blade?new(-13.68,-2,6.27):drum?new(-16.6,-4.88,27.56):plan.SideGrip?new(-9.85,-6.8,17.42):plan.Pistol?new(-10.52,-.65,6.72):plan.Heavy?new(-15,-4,14.4):
            shortArm?new(-11,-1,8.35):new(-12.2,-1,9.3);
        double focal=rocket?470:plan.Blade?514:drum?548:plan.SideGrip?565:plan.Pistol?490:plan.Heavy?545:585;
        if(powered&&!ads)eye=drum?new(-16.42,-11.08,24.26):new(-17.6,-11.2,17.22);
        if(!ads&&gripStep>0)
        {
            // The operator brings the forward sleeve into view. Keep the
            // muzzle in the same weapon space through the whole transition.
            double blend=gripStep/16d;
            eye+=new V(-1.6,-2.16,-4.43)*blend;focal-=blend*38;
        }
        double rise=lift/18d;
        if(rocket&&lift>0)
        {
            // Align the eye to the eyepiece first, then approach the glass.
            var glass=machine?new V(0,14.4,0):new V(-5.25,13.83,5.5);
            double align=1-Math.Pow(1-rise,3);
            eye=new(eye.X+(glass.X-eye.X)*align,eye.Y+(glass.Y-eye.Y)*rise*rise,eye.Z+(glass.Z-eye.Z)*align);
            focal+=rise*124;
        }
        else if(ads)
        {
            eye=new(0,1,(attachments&Module.Focus)!=0?plan.LensLine:plan.Sight);
            focal=675;
        }
        V project(V p)=>new((p.X-eye.X)*focal/(p.Y-eye.Y)-(ads?0:drum?81:rocket?44*(1-rise):0),
            (p.Z-eye.Z)*focal/(p.Y-eye.Y)+(ads?0:drum?106:plan.SideGrip?32:-16*(1-rise)),0);
        var center=new V(0,plan.Center,0);
        var mesh=new Mesh(eye,-6105,pivot:center);
        V forward=new(0,1,0),right=new(1,0,0);
        FitWeapon(mesh,plan,default,forward,right,motion,2,machine,attachments,launcher,powered);
        mesh.Uniform(scheme);
        if(!ads&&powered)
        {
            V anchor=Socket(plan,default,forward,right);
            Ram(mesh,anchor+(drum?new V(5,-16,-1):new V(6,-15,-11)),anchor,right,Z,0xCC532D);
            ArmMount(mesh,plan,default,forward,right,true);
        }
        else if(!ads)GunHands(mesh,plan,machine,motion,gripStep/16d,attachments);
        tip=project(launcher?plan.LauncherRoot+forward*8.64:plan.Mouth+forward*Mounts.Extension(attachments));
        var output=new List<ScreenPolygon>(240);
        foreach(var face in mesh.Sorted(true))
        {
            var poly=face.Points;
            if(poly.Any(p=>p.Y<eye.Y+1.8))poly=Clip(poly,p=>p.Y-eye.Y-1.8);
            if(poly.Length<3)continue;
            var vertices=Array.ConvertAll(poly,project);
            // Keep an off-canvas margin during bake for the animated sway and kick.
            if(vertices.All(p=>p.Y< -550)||vertices.All(p=>p.X>1010)||vertices.All(p=>p.X< -1010))continue;
            output.Add(new(vertices,face.Color){Opacity=face.Opacity});
        }
        return output.ToArray();
    }
    private static void GunHands(Mesh m,WeaponMesh gun,bool machine,WeaponMotion motion,double transfer,Module parts)
    {
        V forward=new(0,1,0),across=new(1,0,0);
        const int recess=0x172637,glove=0x2F516F,cap=0x4C799F,light=0x92B6D2;
        if(gun.Hip){Carry(m,gun);return;}
        if(gun.Blade)
        {
            m.Bevel(new(3,5,-4.5),new(0,14,0),across,4.1,4,0x203D55,.77);
            m.Round(new(0,11,0),new(0,17.4,0),across,3.54,3.54,0x214C57,.86,true);
            m.Round(new(0,16.3,0),new(0,17.1,0),across,3.22,3.22,0x6EFAEF,1,true);
            m.Round(new(0,17.42,0),new(0,18.3,0),across,3.08,3.08,0xBBD8DC,.73,true);
            return;
        }
        if(machine)
        {
            double w=gun.Pistol?2.45:gun.Heavy?4.7:3.35;
            V clamp=new(-w*.86,13,-1.7);
            V elbow=new(w*1.8,4,-9.6);
            m.Bevel(elbow,clamp,across,w,w*.93,0x20344E,.77);
            m.Bevel(elbow+(clamp-elbow)*.35,clamp,across,w*.98,w*.88,0x247C82,.8);
            m.Bevel(elbow+(clamp-elbow)*.84,clamp,across,w*.89,w*.84,0xBAD7DC,.9);
            V bearing=new(-gun.Radius*.86,gun.Pistol?15.3:17.2,-1);
            m.Bevel(clamp-Z*1.1,bearing,across,w*.55,w*.73,0x29435A);
            m.Round(bearing,bearing-across*(w*.95),forward,w*.75,w*.75,0xB9D2D1,.85,true);
            bearing-=across*(w*.95);
            m.Round(bearing,bearing-across*.48,forward,w*.57,w*.57,recess,.85,true);
            m.Round(bearing-across*.48,bearing-across*.56,forward,w*.36,w*.36,0x75FFEE,.95,true);
            m.Round(bearing-across*.56,bearing-across*.59,forward,w*.21,w*.21,0x28738C,.9,true);
            return;
        }
        V grip=new(.2,13,-4.25);
        var wrist=new V(2.45,10,-6.27);
        m.Round(new(8.7,4.6,-12),wrist,across,4.4,4.35,glove,.83,true);
        m.Round(wrist+new V(1,-.95,-.8),wrist,across,3.98,3.68,cap,.88,true);
        m.Round(wrist,grip,across,3.39,3.3,recess,.76,true);
        m.Round(grip-across*.32,grip+across*2+Z*2,forward,2.1,2.6,glove,.86,true);
        for(int i=0;i<3;i++)
        {
            V edge=grip+forward*(1.65-i*.24)+Z*(.42-i*1.07);
            m.Round(edge+across*1.33,edge-across*1.44,Z,.54,.56,glove,1,true);
            m.Round(edge-across*1.42,edge-across*1.62-forward*1.48,Z,.55,.57,cap,.85,true);
        }
        V thumb=grip+new V(-1.48,-1.75,1.72);
        m.Round(wrist-across*1.64+Z,thumb,Z,1.22,1.31,glove,.68,true);
        m.Round(thumb-forward*.35,thumb+forward*1.54+Z*.24,across,.8,.82,cap,.77,true);
        if(gun.Pistol||gun.Blade)return;
        if((parts&Mounts.Lower)!=0)
        {
            var hold=Foregrip(gun,default,forward,across,parts&Mounts.Lower,transfer);
            V start=hold.Wrist+new V(-9.9,-12.1,-7.4);
            V arm=hold.Wrist-start;
            void Sleeve(double a,double b,double r,int c)=>m.Round(start+arm*a,start+arm*b,across,r,r*.93,c,.96,true);
            Sleeve(0,.63,4.32,0x243E58);Sleeve(.62,.71,4.15,cap);
            Sleeve(.71,.74,3.98,light);Sleeve(.74,.82,3.93,recess);
            Sleeve(.82,.88,3.89,0xDC7835);Sleeve(.88,1.05,3.74,glove);
            Fist(m,hold,true);
            return;
        }
        V edgeL=gun.Rest;
        V l=edgeL+new V(-gun.Radius*.85,-1.24,-3.44);
        V bend=l+new V(-8.1,-13.1,-6.7);
        V Band(double t)=>bend+(l-bend)*t;
        void Cuff(double a,double b,double r,int c)=>m.Round(Band(a),Band(b),across,r,r*.995,c,.945,true);
        Cuff(.02,.58,4.6,0x224265);
        Cuff(.57,.71,4.4,cap);Cuff(.71,.74,4.21,light);
        Cuff(.74,.82,4.06,recess);Cuff(.82,.88,3.98,0xDC7835);
        Cuff(.88,.9,3.89,0xFFDE91);Cuff(.9,1,3.75,glove);
        V palm=edgeL+new V(-.73,.63,-.83);
        m.Round(l-(l-bend)*.08,palm,across,3.02,2.9,glove,.91,true);
        m.Round(palm,palm+across*(gun.Radius+.65),Z,1.42,2.46,recess,.8,true);
        V root=l+new V(-.5,1.05,1.86);
        V knuckle=edgeL+new V(-gun.Radius-.2,.52,.62);
        m.Round(l,root,forward,2.43,2.12,glove,.76,true);
        m.Round(root-Z*.31,knuckle,forward,1.79,1.51,0x315778,.67,true);
        m.Round(knuckle-Z*.32,knuckle+forward*1.74+Z*.61,across,1.07,1.1,cap,.69,true);
    }
}
