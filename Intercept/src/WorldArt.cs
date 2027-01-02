namespace CadDustLab;

internal static partial class WorldArt
{
    private static readonly V Z=new(0,0,1);
    // Closed tapered prisms with camera-facing surfaces only. The BSP still
    // splits these facets where an object crosses an occluding world plane.
    private sealed partial class Mesh
    {
        private V eye;
        private readonly int id;
        // The garage tags selectable faces as they are built. The model id
        // still governs occlusion sorting, regardless of the active socket.
        public int SurfaceId;
        private readonly GeometryScratch? scratch;
        private V[] Vertices(int n)=>scratch?.Vertices(n)??new V[n];
        // Effective world units per pixel. Zero for previews and close work.
        internal double Coarseness;
        private bool Tiny(V a,V b,double halfWidth,double halfDepth,double tip)
        {
            if(Coarseness<=0)return false;
            double extent=Coarseness*.56;
            return Math.Max(halfWidth,halfDepth)*Math.Max(1,tip)<extent&&
                   (a-b).Dot(a-b)<extent*extent*9;
        }
        internal bool Gear;
        internal ArmyPaint? Dye;
        private V halfLight;
        internal void Uniform(ArmyPaint? dye)
        {
            Dye=dye;
            if(dye!=null)halfLight=((eye-pivot).Unit+new V(-.44,-.34,.83)).Unit;
        }
        private int Coated(int raw,int plain,V normal)=>Dye?.Shade(raw,plain,normal,halfLight)??plain;
        private void Add(V[] vertices,int color)
        {
            if(grounded)SetDown(vertices);
            var surface=scratch?.Facet(vertices,color,SurfaceId)??new(vertices,color,FaceId:SurfaceId);
            if(Gear)
            {
                surface.Finish=SuitFabric.Sample(color);
                if(Dye!=null&&surface.Finish==Finish.Optic)surface.Finish=Finish.Enamel;
            }
            surfaces.Add(surface);
        }
        public void Quad(V a,V b,V c,V d,int color)
        {
            var points=Vertices(4);
            points[0]=a;points[1]=b;points[2]=c;points[3]=d;
            Add(points,color);
        }
        private readonly List<Patch> surfaces;
        private readonly double scale;
        private readonly V pivot;
        private V basisX,basisY,basisZ;
        public void Prism(V cage,V up,V look,V across,bool fine,bool hit)
        {
            // The original triangulated core is recessed inside the new service panels.
            V RotateLocal(V p)=>across*(p.X*.54)+look*(p.Y*.47)+up*(p.Z*.45);
            Span<V> points=stackalloc V[PrismMesh.Points.Length];
            for(int i=0;i<points.Length;i++)points[i]=cage+RotateLocal(PrismMesh.Points[i]);
            foreach(var face in PrismMesh.Faces)
            {
                if(face.Detail&&!fine)continue;
                V normal=(across*(face.Normal.X/.54)+look*(face.Normal.Y/.47)+up*(face.Normal.Z/.45)).Unit,a=points[face.A];
                if(normal.Dot(eye-a)<=0)continue;
                var color=face.Tint;
                if((color&0xff00)<0xf000)
                {
                    double light=Math.Clamp(.92+.26*normal.Z-.08*normal.Y-.12*normal.X,.6,1.2);
                    int C(int x)=>Math.Min(255,(int)((x&255)*light));
                    color=hit?0xFFCE94:(C(color>>16)<<16)|(C(color>>8)<<8)|C(color);
                    if(!hit&&Dye!=null)
                    {
                        int slot=(face.Tint>>16&255)>120?1:(face.Tint>>8&255)>98?0:(face.Tint&255)>89?2:3;
                        color=Dye.Shade(face.Tint,color,normal,halfLight,slot);
                    }
                }
                var triangle=Vertices(3);
                triangle[0]=a;triangle[1]=points[face.B];triangle[2]=points[face.C];
                Add(triangle,color);
            }
        }
        public void Turret(V center,Mount rig,int kind,int sample,double flash,int hand)
        {
            V Direction(V p)=>basisZ.Z==0?p:Rotate(p);
            V anchor=pivot+Direction(center+rig.Pivot-pivot)*scale;
            GalleryMesh.Model(sample).Mounted(surfaces,eye,SurfaceId,anchor,Direction(rig.Side.Cross(Z)),
                Direction(rig.Side),Direction(Z),Direction(rig.Along),Direction(rig.Up),scale*rig.Width,
                kind,rig.Span,flash,hand);
        }
        public void Tilt(V up)
        {
            if(up.Z>.99995||up.Z<=0)return;
            basisZ=up;basisX=new V(up.Z,0,-up.X).Unit;basisY=up.Cross(basisX);
        }
        private V Rotate(V p)=>basisX*p.X+basisY*p.Y+basisZ*p.Z;
        public Mesh(V eye,int id,double scale=1,V pivot=default,GeometryScratch? scratch=null)
        {
            this.eye=eye;this.id=SurfaceId=id;this.scale=scale;this.pivot=pivot;this.scratch=scratch;
            surfaces=scratch?.Model()??new(64);
        }
        private void Size(ref V a,ref V b,ref V across,ref double width,ref double depth)
        {
            if(basisZ.Z!=0)
            {
                a=pivot+Rotate(a-pivot);b=pivot+Rotate(b-pivot);across=Rotate(across);
            }
            if(scale==1)return;
            a=pivot+(a-pivot)*scale;b=pivot+(b-pivot)*scale;
            width*=scale;depth*=scale;
        }
        public IEnumerable<Patch> Sorted(bool resolveOverlap=false)
        {
            foreach(var p in surfaces){var d=p.Center-eye;p.SortKey=d.Dot(d);}
            surfaces.Sort(static (a,b)=>b.SortKey.CompareTo(a.SortKey));
            if(Coarseness<2.1&&(id is -5010 or -5011 or -5843||resolveOverlap&&(eye-pivot).Length<1000*scale))
                ResolvePlates(surfaces,eye,pivot);
            return surfaces;
        }
        // Elliptical sections for cloth and anatomy. Reject the hidden half before
        // allocating polygons. Ring size belongs to the part, not the camera.
        private static readonly (double X,double Y)[][] Rings=new[]{6,10}.Select(n=>
            Enumerable.Range(0,n).Select(i=>(Math.Cos(i*Math.Tau/n),Math.Sin(i*Math.Tau/n))).ToArray()).ToArray();

        public void Round(V a,V b,V across,double width,double depth,int color,double tip=1,bool fine=false)
        {
            if(Tiny(a,b,width,depth,tip))return;
            Size(ref a,ref b,ref across,ref width,ref depth);
            var axis=(b-a).Unit;
            if(axis.Length<.1)return;
            var y=axis.Cross(across);
            if(y.Length<.01)y=axis.Cross(Math.Abs(axis.Z)<.9?Z:new V(1,0,0));
            y=y.Unit;
            var x=y.Cross(axis).Unit;
            var ring=Rings[fine&&(Coarseness<=0||width>Coarseness*2.8)?1:0];
            Span<V> offsets=stackalloc V[10];
            for(int i=0;i<ring.Length;i++)offsets[i]=x*(ring[i].X*width)+y*(ring[i].Y*depth);
            int Lit(V normal)
            {
                double light=.86+.28*normal.Z-.14*normal.Y-.09*normal.X;
                int Shade(int v)=>Math.Clamp((int)((v&255)*light),0,255);
                return Coated(color,Shade(color>>16)<<16|Shade(color>>8)<<8|Shade(color),normal);
            }
            for(int i=0;i<ring.Length;i++)
            {
                V u=offsets[i],v=offsets[(i+1)%ring.Length];
                V normal=(v-u).Cross(b-a+u*(tip-1));
                if(normal.Dot(eye-a-u)<=0)continue;
                Quad(a+u,a+v,b+v*tip,b+u*tip,Lit(normal.Unit));
            }
            bool top=axis.Dot(eye-b)>0;
            if(!top&&axis.Dot(eye-a)>=0)return;
            var cap=Vertices(ring.Length);
            for(int i=0;i<cap.Length;i++)cap[i]=top?b+offsets[i]*tip:a+offsets[cap.Length-i-1];
            Add(cap,Lit(top?axis:axis*(-1)));
        }

        public void Part(V a,V b,V across,double width,double depth,int color,double tip=1)
        {
            if(Tiny(a,b,width,depth,tip))return;
            Size(ref a,ref b,ref across,ref width,ref depth);
            V axis=(b-a).Unit;
            V y=axis.Cross(across).Unit;
            if(y.Length<.1)y=axis.Cross(Z).Unit;
            V x=y.Cross(axis).Unit;
            void Face(V normal,V i,V j,V k,V l)
            {
                if(normal.Dot(eye-i)<=0)return;
                double light=.81+.24*normal.Z-.12*normal.Y-.075*normal.X;
                int Shade(int v)=>Math.Clamp((int)((v&255)*light),0,255);
                Quad(i,j,k,l,Coated(color,Shade(color>>16)<<16|Shade(color>>8)<<8|Shade(color),normal));
            }
            V u=x*width,v=y*depth,m=u*tip,n=v*tip;
            Face(axis,b-m-n,b+m-n,b+m+n,b-m+n);
            Face(axis*(-1),a-u-v,a-u+v,a+u+v,a+u-v);
            Face(x,a+u-v,a+u+v,b+m+n,b+m-n);
            Face(x*(-1),a-u+v,a-u-v,b-m-n,b-m+n);
            Face(y,a+u+v,a-u+v,b-m+n,b+m+n);
            Face(y*(-1),a-u-v,a+u-v,b+m-n,b-m-n);
        }
    }

    public static IEnumerable<Patch> Soldier(ActorView actor,V eye,int? outline,bool demolition=false,
        bool detail=true,GeometryScratch? scratch=null)
    {
        var mesh=new Mesh(eye,-2000-actor.Id,pivot:actor.Eye-Z*17,scratch:scratch){Coarseness=detail||demolition?0:.95};
        double h=actor.Heading;
        V f=new(Math.Sin(h),Math.Cos(h),0),r=new(f.Y,-f.X,0);
        V foot=actor.Eye-Z*64;
        double phase=actor.WalkPhase*Math.Tau;
        double stride=actor.Speed<8?0:Math.Sin(phase);
        bool machine=!demolition&&actor.IsCt;
        int shell=actor.Hit?0xFFCE94:machine?0x149D99:0xC95A3C;
        int glow=machine?0x86FFE0:0xFFAC64,cloth=machine?0x374C61:0x425976,matte=0x1D2838;
        if(demolition)
        {
            if(!actor.Hit)shell=actor.IsCt?0x316D92:0xBA5F3F;
            cloth=actor.IsCt?0x243849:0x675342;
            glow=actor.IsCt?0x8DE4F0:0xFFBA74;
        }
        double bend=actor.CareGoal!=null?Math.Min(1,actor.CareProgress*6):0;
        double bob=actor.CareGoal!=null?bend*13:actor.Working?7:Math.Abs(stride)*2;
        bool swinging=!demolition&&!machine&&actor.Suit==2&&actor.Arm is {Active:true,Left:null,Punch:>0}
            &&!actor.Throw.Active&&!actor.Working&&actor.CareGoal==null;
        var stroke=swinging?new DriveFist(actor.Arm.Punch):default;
        bob+=stroke.Drop;
        mesh.Gear=!demolition&&!machine;
        if(actor.CareGoal is {} target)AidDevice(mesh,actor,target,foot,f,r,detail);
        else if(actor.DressingPoint is {} wound)DressAlly(mesh,actor,wound,foot,f,r,detail);
        else if(actor.Engineer)EngineerKit(mesh,actor,foot,f,r,detail);
        bool specialist=!demolition&&(actor.Medic||actor.Engineer);
        if(actor.Medic&&!demolition)MedicCase(mesh,actor,foot+Z*(35-bob),f,r,detail);
        if(!demolition&&!actor.Hit)mesh.Uniform((actor.PreviewPaint??ArmyPaint.Active).For(machine));
        if(machine)return Machine(actor,eye,mesh,f,r,foot,shell,glow,stride,detail);
        // A relaxed stance, slight forward lean and separate pelvis, ribs,
        // shoulders and neck keep the outline readable when the actor turns.
        V hip=foot+Z*(34-bob)-f*1.1;
        V chest=foot+Z*(53-bob)+f*(machine?3:2);
        V neck=foot+Z*(58.5-bob)+f*(machine?4:3.3);
        V head=foot+Z*(69.5-bob)+f*(machine?5:4.7);
        if(bend>0)
        {
            hip-=f*(2*bend);chest+=f*(4*bend);neck+=f*(5*bend);
            head+=(f*8-Z*2)*bend;
        }
        V ax=r,face=f;
        if(swinging)stroke.Stance(f,r,ref hip,ref chest,ref neck,ref head,ref face,ref ax);
        if(actor.Throw.Active)
        {
            var offset=CastTurn(actor.Throw,f,r,out face,out ax);
            chest+=offset;neck+=offset;head+=offset*.83;
        }
        V up=(head-neck).Unit;
        V spine=chest-hip;
        bool heavy=!demolition&&actor.Suit==2;
        bool scout=!demolition&&actor.Suit==0;
        int paint=actor.Hit?0xFFCE94:Orange;
        if(heavy)Mantle(mesh,hip,chest,ax,face,up,paint,detail,actor.Id);
        else if(!demolition)DominionTorso(mesh,actor,hip,chest,neck,head,ax,face,up,paint,scout,detail);
        else
        {
            mesh.Round(hip-spine*.16,hip+spine*.22,ax,6.6,4.7,cloth,1.08);
            mesh.Round(hip+spine*.1,hip+spine*.21,ax,7.5,5.6,matte);
            mesh.Round(hip+spine*.2,chest,ax,7.6,5.5,shell,machine?1.49:1.26,detail);
            mesh.Round(chest,chest+(neck-chest)*.71,ax,machine?11.2:9.6,6.7,shell,.54,detail);
            mesh.Round(chest,neck+up*2,ax,4.2,3.8,matte,.82);
            // Jaw, temple and crown use different tapers. The visor wraps around
            // the eye line and leaves the lower mask and brow visible in profile.
            int mask=machine?0x152637:0x263344;
            var collar=neck;
            V brow=neck+up*7;
            mesh.Round(neck+face*.7,brow,ax,3.15,3.95,mask,1.43,detail);
            mesh.Round(brow,head,ax,4.7,5.3,mask,.72,detail);
            mesh.Round(neck+up*4.6+face*3.1,brow+face*3.2,ax,4.25,2.9,0x111E2A,1.05,detail);
            mesh.Round(neck+up*5.2+face*4.2,brow+face*4.3,ax,3.8,2.15,glow,1,detail);
            {
                int helmet=demolition?(actor.IsCt?0x40556D:0x695342):0x536879;
                mesh.Round(brow,head-up*1.6,ax,5.8,6.35,helmet,.91,detail);
                mesh.Round(head-up*1.6,head+up*.65,ax,5.28,5.78,helmet,.52,detail);
                mesh.Round(brow+face*.5,brow+face*.5+up*.76,ax,6,6.65,matte,1,detail);
            }
            {
                mesh.Round(hip+spine*.22,chest+up*2,ax,8.6,6.6,0x354459,1.35);
                mesh.Round(chest-face*9-up*15,chest-face*9+up*6,ax,8.4,4.1,0x273546,.85);
                mesh.Round(chest+face*4.5-up*8,chest+face*4.5+up,ax,8,4,shell,1.25);
                mesh.Part(chest+face*9-up*4,chest+face*9-up*2,ax,4,.65,0xFFF2C6);
                mesh.Round(collar-up*2,collar+up*3,ax,9.3,8.4,0x7991A0,.92,detail);
                mesh.Round(neck+up*2,brow+up*.9,ax,6.8,7.9,0x162336,1.04,detail);
                mesh.Round(brow+up*.9,head+up*3,ax,7.3,8.3,0xB6CDCE,.62,detail);
                mesh.Round(brow-up*4.2+face*3.2,brow+up*.7+face*3.2,ax,6.9,6.5,demolition&&actor.IsCt?0x26789D:0xF08F26,.88,detail);
                mesh.Round(brow+face*3,brow+up*2.1+face*3,ax,6,6.2,demolition&&actor.IsCt?0x66D2FF:0xFFCC52,.64,detail);
                mesh.Round(brow-up*6,brow-up*4,ax,7.7,8.3,0x172C45,1.09,detail);
                mesh.Part(chest+face*9-up*7,chest+face*10,ax,2.7,1.1,0xEFB750,.49);
                mesh.Round(brow-up*.8+face*5,brow+face*5,ax,5.5,4.25,demolition&&actor.IsCt?0xA5F0FF:0xFFDE83,.91,detail);
                for(int k=-1;k<=1;k+=2)
                {
                    V pod=chest-face*9+ax*(k*6);
                    mesh.Round(pod-up*13,pod+up*8,ax,3.55,3.75,0x71899B,.86);
                    mesh.Round(pod+up*8,pod+up*10,ax,3,3,glow);
                    if(detail)mesh.Round(brow-up*2+ax*(k*6),brow-up*2+ax*(k*7.7),face,3,3,matte);
                }
            }
            if(detail)
            {
                mesh.Round(hip-face*6+spine*.38,chest-face*6,ax,5.85,3.2,matte,.89);
                mesh.Part(hip+face*6+spine*.53,chest+face*6,ax,5.6,1.3,matte,.78);
                mesh.Part(chest+face*7.4-up*2,chest+face*7.4-up*.72,ax,3.1,.42,glow);
                mesh.Round(neck+face*4+up,neck+face*4+up*4,ax,2.6,1.8,0x35485B,.78);
                for(int s=-1;s<=1;s+=2)
                {
                    mesh.Round(neck+ax*s*4.7+up*3,brow+ax*s*4.7,ax,1.1,2.2,matte);
                    mesh.Part(hip+spine*.27+face*5.7+ax*s*3,hip+spine*.52+face*6+ax*s*3,ax,2.6,1.6,0x344454);
                }
            }
        }
        var kit=actor.Model;
        var plan=WeaponMesh.Get(kit,actor.Paint);
        double reach=plan.Pistol?16:plan.Rest.Y;
        var knife=plan.Blade?DirectGrip(actor.GunMotion,foot-Z*bob,r,f,false):default;
        bool braced=!actor.Throw.Active&&plan.Hip&&!actor.Working&&actor.CareGoal==null;
        bool powered=heavy&&kit.Category==5&&!actor.Throw.Active&&!actor.Working&&actor.CareGoal==null;
        double low=demolition||powered||plan.Pistol||plan.Blade||braced||actor.Throw.Active||actor.Working||
            actor.CareGoal!=null?0:actor.Carry;
        V barrel=powered?(f+r*.17-Z*(.051+.16*actor.Carry)).Unit:
            (f*Math.Cos(.96*low)-r*Math.Sin(.96*low)-Z*(.54*low)).Unit;
        double punch=stroke.Extend;
        if(swinging)barrel=(barrel+r*(.61*punch-.16*stroke.Coil)-Z*(.27*punch)).Unit;
        V gripAxis=barrel.Cross(Z).Unit,gripUp=gripAxis.Cross(barrel);
        WeaponMesh? pair=powered&&actor.Arm.Left is {} id&&!actor.Arm.Precision?
            WeaponMesh.Get(WeaponMesh.Resolve(id),actor.Arm.Paint):null;
        V second=default,axis=default,rail=default;
        if(pair!=null)
        {
            second=foot-r*19.42+f*(6.12-actor.Arm.Kick*.53)+Z*(28.2-bob);
            axis=(f-r*.17-Z*(.051+.16*actor.Carry+Math.Sin(actor.Arm.Load*Math.PI)*.34)).Unit;
            rail=axis.Cross(Z).Unit;
        }
        V mount=powered?foot+r*19.42+f*(6.12-actor.GunMotion.Kick*.53)+Z*(28.2-bob):
            braced?foot+Z*((plan.SideGrip?38:29)-bob)+r*(plan.SideGrip?8.7:11.2)+f*(4.4-actor.GunMotion.Kick*.53):
            foot+Z*(52-bob-4*low)+r*(2+9.9*low)+f*(11.69*low);
        if(powered&&plan.Hip)mount+=f*4.82-Z*2.33;
        if(pair is {Hip:true})second+=f*4.82-Z*2.33;
        if(swinging)mount+=r*(5*punch)-f*(punch*7.9-3*stroke.Coil);
        for(int s=-1;s<=1;s+=2)
        {
            double lift=Math.Max(0,s*Math.Cos(phase))*Math.Min(1,actor.Speed/85)*6;
            V knee=foot+r*s*4.7+Z*(18+lift)+f*(3.4+stride*7*s+1.9*s);
            V ankle=foot+r*s*5.7+Z*(4.4+lift)+f*(stride*12*s-1+3*s);
            if(!heavy&&!demolition)
            {
                knee+=r*s*1.61-f*(s*1.81);
                ankle+=r*s*3.39-f*(s*4.37);
            }
            if(actor.Throw.Active)CastStep(actor.Throw,s,f,r,actor.Speed,ref knee,ref ankle);
            if(braced)
            {
                knee+=r*s*2.9-f*(s*4.85-1.6);
                ankle+=r*s*3.1-f*s*6.23;
            }
            if(bend>0)
            {
                knee+=(s<0?f*9-Z*2:f*2-Z*12)*bend;
                ankle+=f*((s<0?11:-17)*bend);
            }
            if(swinging)
            {
                if(s<0)
                {
                    knee+=f*(9.6*stroke.Step+1.6*stroke.Coil)+Z*(stroke.Lift*.84);
                    ankle+=f*(11.91*stroke.Step)+Z*stroke.Lift;
                }
                else knee+=f*(2.76*stroke.Coil+3.82*stroke.Step);
            }
            var thigh=hip+(swinging?r:ax)*s*(heavy?6.1:3.8);
            if(heavy){knee+=r*s*(braced?3.8:5.54);ankle+=r*s*(braced?4.52:7.32);}
            else if(demolition)
            {
                mesh.Round(thigh,knee+(knee-thigh)*.08,ax,4.55,5,cloth,.75);
                mesh.Round(knee+(knee-ankle)*.08,ankle,ax,3.55,3.82,cloth,.68);
                mesh.Round(ankle,ankle+(knee-ankle)*.36,ax,3.05,3.2,matte,1.04);
                mesh.Round(ankle-f*2.7-Z,ankle+f*7-Z*1.4,ax,3.05,2.9,matte,.84);
                if(detail)mesh.Round(knee-Z*3+face*2.6,knee+Z*3+face*2.6,ax,2.6,1.8,0x39495D,1.15);
            }
            V shoulder=chest+ax*s*(heavy?13.5:scout?10:12);
            V elbow=foot+r*s*(s<0?9:13)+f*(s<0?11:4)+Z*(s<0?41:42)-Z*bob;
            V wrist=foot+f*(s<0?reach:13)+r*(s<0?-.2:3)+Z*(s<0&&!plan.Pistol?51+plan.Rest.Z-bob:48-bob);
            if(low>0)
            {
                V touch=s<0?mount+barrel*(reach+1.9)+gripUp*(plan.Rest.Z-1.42):mount+barrel*8.92-gripUp*4.22;
                wrist=touch-barrel*2.15+gripAxis*(s*1.95);
                elbow=foot+r*s*(s<0?13.6:16.5)+f*(s<0?8.21:1.04)+Z*(38.1-bob);
            }
            var lower=actor.Attachments&Mounts.Lower;
            bool gripping=s<0&&!powered&&!actor.Working&&!actor.Throw.Active&&actor.CareGoal==null&&lower!=Module.None;
            GripFrame holdFrame=default;
            if(gripping)
            {
                double u=actor.HandTransfer;
                u=u*u*(3-2*u);
                holdFrame=Foregrip(plan,mount,barrel,gripAxis,lower,actor.Launcher?u:1-u);
                wrist=holdFrame.Wrist;
                elbow-=r*2.9+Z*2.51;
            }
            if(s<0&&(plan.Pistol||plan.Blade))
            {
                wrist=plan.Blade?foot+f*(14.2-6*knife.Pass)-r*(13.9+3.1*knife.Pass)+Z*(41-bob-4*knife.Reach):foot+f*10-r*8+Z*(35-bob);
                elbow=foot-r*13+f*6+Z*(40-bob);
            }
            if(s>0&&plan.Blade)
            {
                wrist=knife.Frame.Wrist;
                elbow+=r*(2.1-5.8*knife.Reach-5.35*knife.Pass)+f*(5.72*knife.Reach+6.6*knife.Pass);
            }
            if(actor.Working)
            {
                elbow=foot+r*s*14+f*7+Z*32;
                wrist=foot+f*(s<0?21:15)+r*s*4.4+Z*29;
            }
            if(actor.CareGoal!=null)
            {
                elbow=foot+r*s*14+f*10+Z*(38-9*bend);
                wrist=DeviceAnchor(actor,foot,f)+r*(s*5.2);
            }
            var hand=braced?Brace(plan,s<0,mount,barrel,gripAxis):default;
            if(powered)
            {
                elbow=foot+r*s*18.34+f*(s<0?4.97:1.93)+Z*(38.31-bob);
                if(s>0?plan.Hip:pair is {Hip:true})elbow-=f*(s>0?3.47:6.51);
                if(s>0)wrist=Socket(plan,mount,barrel,gripAxis);
                else if(pair!=null)wrist=Socket(pair,second,axis,rail,-1);
                else
                {
                    wrist=foot-r*19.87+f*10.48+Z*(29.26-bob);
                }
            }
            else if(braced)
            {
                wrist=hand.Wrist;
                elbow=foot+r*(s<0?-13.9:17.2)+f*(s<0?8.75:-3.67)+Z*((s<0?37.46:35.65)-bob);
            }
            if(actor.Throw is {Active:true} pose)
                CastArm(mesh,pose,s,foot,f,r,bob,machine,detail,shoulder,ref elbow,ref wrist);
            if(heavy)
            {
                elbow+=r*s*(braced?1.52:2.73);
                if(swinging&&s<0)
                {
                    stroke.Arm(foot,f,r,bob,shoulder,out var joint,out var handAt);
                    elbow+= (joint-elbow)*(stroke.Load-stroke.Rest);
                    wrist+= (handAt-wrist)*(stroke.Load-stroke.Rest);
                }
                FrameLimb(mesh,shoulder,elbow,wrist,thigh,knee,ankle,r,f,up,s,paint,detail,
                    swinging?ax:r,swinging?face:f);
            }
            else if(!demolition)PatrolLimb(mesh,actor,shoulder,elbow,wrist,thigh,knee,ankle,ax,f,up,s,paint,scout,detail);
            else
            {
                V arm=elbow-shoulder;
                mesh.Round(shoulder,elbow+arm*.07,ax,3.92,4.2,shell,.7);
                mesh.Round(shoulder-arm*.23,shoulder+arm*.18,ax,2.98,3.27,shell,1.38,detail);
                mesh.Round(shoulder+arm*.18,shoulder+arm*.38,ax,4.15,4.51,shell,.88);
                mesh.Round(shoulder+arm*.39,shoulder+arm*.50,ax,3.71,3.99,outline??glow,.96);
                var pad=shoulder+ax*(s*1.6);
                mesh.Round(pad-up*4,pad+up*4,ax,7.7,9,0x2F4863,.97,detail);
                mesh.Round(pad+up*4,pad+up*9,ax,7.4,8.7,0x53749A,.51,detail);
                mesh.Round(pad-up*4,pad-up*2.1,ax,8.1,9.5,0xF6AF52,1,detail);
                mesh.Round(pad+ax*(s*7),pad+ax*(s*8.2),face,4.4,4.1,shell,.74);
                mesh.Part(chest-face*11+ax*(s*7)-up*9,chest-face*11+ax*(s*7)+up*11,face,4.8,3.8,0x334964,.91);
                mesh.Round(shoulder-arm*.42,shoulder-arm*.12,ax,4.3,5.3,0xD6DED4,1.52,detail);
                mesh.Round(shoulder-arm*.12,shoulder+arm*.46,ax,6.7,7.8,shell,.97,detail);
                mesh.Round(shoulder+arm*.46,shoulder+arm*.57,ax,6.55,7.68,matte,.91);
                mesh.Round(thigh,knee,ax,5.4,5.6,0x566C80,.9);
                mesh.Round(ankle,knee,ax,4.1,4.55,0x52667C,1.2);
                mesh.Round(knee-up*4+face*3,knee+up*4+face*3,ax,4.5,3.5,shell,.84);
                mesh.Round(ankle-f*3-Z,ankle+f*8-Z,ax,4.6,3.9,matte,.92);
                mesh.Round(elbow,wrist,ax,4.9,5.3,0x61778B,.75);
            }
            if(actor.Throw.Active)continue;
            if(powered)
            {
                if(s>0)ArmMount(mesh,plan,mount,barrel,gripAxis,detail);
                else if(pair!=null)
                {
                    ArmMount(mesh,pair,second,axis,rail,detail,-1);
                }
                else
                {
                    double turn=punch*1.52+.67*stroke.Coil+.27*stroke.Through;
                    V aim=(f+r*(.31*punch+.34*stroke.Through)).Unit,across=aim.Cross(Z).Unit;
                    Gauntlet(mesh,wrist,aim*Math.Cos(turn)+up*Math.Sin(turn),across,
                        up*Math.Cos(turn)-aim*Math.Sin(turn),paint);
                    if(swinging)LiveKnuckles(mesh,wrist,aim*Math.Cos(turn)+up*Math.Sin(turn),across,
                        up*Math.Cos(turn)-aim*Math.Sin(turn),stroke.Charge);
                }
                continue;
            }
            if(gripping){Fist(mesh,holdFrame,detail);continue;}
            if(plan.Blade&&!actor.Working&&actor.CareGoal==null)
            {
                if(s>0)Fist(mesh,knife.Frame,detail);
                else GuardHand(mesh,wrist,f,r,detail);
                continue;
            }
            if(braced)
            {
                Fist(mesh,hand,detail);
                continue;
            }
            if(low>0)
            {
                V palm=wrist+barrel*2.15-gripAxis*(s*1.95);
                mesh.Bevel(wrist-barrel,palm+barrel*2.2,gripAxis,3.05,2.91,Boot);
                for(int n=0;n<4;n++)
                {
                    var q=palm+(s<0?barrel:gripUp)*((n-1.42)*1.06);
                    var around=s<0?gripUp:barrel;
                    mesh.Round(q-gripAxis*2.9+around*1.43,q+gripAxis*2.87+around*1.6,around,1.25,1.02,Strap,.91);
                }
                continue;
            }
            mesh.Round(wrist-face,wrist+face*4.5,ax,2.8,2.6,matte,.87);
            if(detail)
            {
                mesh.Round(wrist+(elbow-wrist)*.26,wrist,ax,3.22,3.3,machine?0x398F93:0x506178,.8);
                mesh.Round(wrist+f*2,wrist+f*3+Z*4,ax,1.6,2.1,matte,.68);
            }
        }
        mesh.Gear=false;mesh.Dye=null;
        if(actor.Throw.Active)SlingDuringCast(mesh,actor,mount,chest,f,r,false,detail);
        if(actor.Working||actor.Throw.Active)return mesh.Sorted(specialist||actor.Throw.Active);
        int lod=detail?2:0;
        if(pair!=null)
        {
            var recoil=WeaponMotion.At(WeaponMesh.Resolve(actor.Arm.Left!),actor.EdgeTime,actor.Arm.Kick);
            FitWeapon(mesh,pair,second,axis,rail,recoil,lod,false,actor.Arm.Parts,powered:true);
        }
        if(plan.Blade)
        {
            FitWeapon(mesh,plan,knife.Hand-knife.Forward*14.77,knife.Forward,knife.Lateral,actor.GunMotion,lod,false);
        }
        else FitWeapon(mesh,plan,mount,barrel,gripAxis,actor.GunMotion,lod,false,actor.Attachments,actor.Launcher,powered);
        return mesh.Sorted(specialist||(eye-mount).Length<250);
    }

    private static void DrawEmplacement(Mesh stand,V origin,bool east,double heading,double scale,int beacon,bool damaged,bool close)
    {
        V x=new(1,0,0),y=new(0,1,0);
        var dir=new V(Math.Sin(heading),Math.Cos(heading),0);
        var side=Z.Cross(dir);
        var upAxis=Z*scale;
        int shell=damaged?0x453A42:0x374C61;
        stand.Round(origin,origin+upAxis*17,x,29*scale,25*scale,0x243849,.68);
        stand.Round(origin+upAxis*17,origin+upAxis*48,x,10,10,0x485667,.9);
        stand.Round(origin+upAxis*42,origin+upAxis*54,x,16,16,0x243849);
        stand.Round(origin+upAxis*43,origin+upAxis*46,x,16.5,16.5,beacon);
        if(close)
        {
            for(int j=0;j<4;j++)
            {
                var arm=(j%2==0?x:y)*(j<2?1:-1)*scale;
                var tangent=Z.Cross(arm).Unit;
                V foot=origin+arm*29;
                stand.Part(foot+upAxis*5,origin+arm*11+upAxis*29,tangent,6,4,shell,.7);
                stand.Part(foot,foot+upAxis*7,tangent,7,5,0x101E2B);
                stand.Part(foot+upAxis*5,foot+upAxis*7,tangent,7.3,5.2,beacon);
            }
            stand.Round(origin+upAxis*31,origin+upAxis*35,x,11,11,0x12202C);
            stand.Round(origin+upAxis*36,origin+upAxis*40,x,10,10,0x8597A6);
        }
        if(east)
        {
            V optic=origin+upAxis*66;
            stand.Round(optic-upAxis*15,optic+upAxis*5,side,25,22,0x15313F);
            stand.Round(optic+upAxis*5,optic+upAxis*17,side,26,22,0xA8BCC7,.58);
            stand.Round(optic+dir*16,optic+dir*24,Z,12*scale,12*scale,0x091824);
            stand.Round(optic+dir*24,optic+dir*26,Z,8*scale,8*scale,beacon);
            stand.Round(optic+dir*26,optic+dir*27,Z,3*scale,3*scale,0xECFFFF);
            if(close)for(int k=0;k<4;k++)
            {
                V vent=optic-dir*21+upAxis*(k*4-10);
                stand.Part(vent-side*11,vent+side*11,Z,1*scale,2,k==3?beacon:0x648896);
            }
            for(int j=-1;j<=1;j+=2)
            {
                V root=optic+side*j*19;
                stand.Part(root,root+upAxis*27-dir*16,side,4,8,0x446678,.36);
                stand.Part(root-dir*5,root+upAxis*24-dir*19,side,3,2,beacon);
                V wing=root-upAxis*8;
                stand.Round(wing,wing+dir*32,Z,7*scale,6,0x284959,.74);
                if(close)
                {
                    stand.Round(wing+dir*32,wing+dir*33,Z,3*scale,3,beacon);
                    stand.Round(wing+side*j*4,wing+side*j*11,dir,12,10*scale,0xD6E4EC,.6);
                    stand.Round(wing+side*j*11,wing+side*j*12,dir,5,5*scale,0x0C2030);
                    stand.Round(wing+side*j*12,wing+side*j*13,dir,2,2*scale,beacon);
                }
            }
        }
        else for(int j=-1;j<=1;j+=2)
        {
            V pad=origin+upAxis*63+side*(j*17);
            RailGun(stand,pad,dir,side,scale,beacon,close);
            V panel=origin+dir*24+side*j*20;
            stand.Part(panel+upAxis*22,panel+upAxis*79,side,17,5,shell,.84);
            stand.Part(panel+upAxis*26+dir*5,panel+upAxis*66+dir*5,side,13,2,0x758FA3,.92);
            stand.Part(panel+upAxis*67+dir*5,panel+upAxis*73+dir*5,side,14,2,beacon);
            stand.Part(panel+upAxis*33+dir*7,panel+upAxis*37+dir*7,side,11,1,0x213748);
            if(close)
            {
                V plate=panel+dir*9;
                for(int k=0;k<3;k++)
                {
                    V bars=plate+side*(k-1)*6;
                    stand.Part(bars+upAxis*41-side*2,bars+upAxis*49+side*2,side,1.8,.6,k==2?beacon:0xDAE6EB);
                    var slit=plate+upAxis*(28+3*k);
                    stand.Part(slit,slit+upAxis*1.6,side,10,.5,0x243546);
                }
                var rim=panel+side*(j*15);
                stand.Part(rim+upAxis*28,rim+upAxis*75,side,2.4,6,0x25364D,.7);
                stand.Part(rim+upAxis*32+dir*6,rim+upAxis*42+dir*6,side,1.1,1,beacon);
            }
            if(close)
            {
                V edge=panel-dir*5;
                stand.Part(edge+upAxis*28,edge+upAxis*73,side,13,2,0x192939);
                stand.Part(edge+upAxis*29-dir*2,edge+upAxis*33-dir*2,side,11,1,beacon);
                for(int k=0;k<3;k++)
                {
                    V slot=edge-dir*2+upAxis*(37+4*k);
                    stand.Part(slot,slot+upAxis*2,side,10,1,0x506579);
                }
            }
        }
    }
    public static IEnumerable<Patch> Field(Scene scene,CombatSnapshot g,V eye,V right,V up,double focal,List<HeatSpot>? flames,GeometryScratch? scratch=null)
    {
        V forward=up.Cross(right);
        var lens=new Scene.RenderCone(eye,right,up,forward,focal);
        bool Outside(V center,double radius)=>lens.Outside(center,radius)||scene.Occluded(center,radius);
        double ScaleAt(V p)=>focal/Math.Max(1,(p-eye).Dot(forward));
        var vapour=new PlumeView(right,up,focal,flames);
        foreach(var wave in g.Slams)
            if(!Outside(wave.Origin,SiegeWave.Radius))
            {
                foreach(var part in SiegeRing(scene,wave))yield return part;
                var cloud=new Mesh(eye,-5961,1,wave.Origin,scratch){VapourView=vapour,VapourAge=wave.Age};
                double t=wave.Age/SiegeWave.Duration,u=1-t;
                for(int j=0;j<20;j++)
                {
                    double a=Math.Tau*j/20;
                    V ray=new(Math.Cos(a),Math.Sin(a),0);
                    V point=wave.Origin+ray*((1-u*u)*(63+11*(j%7)))+Z*(7+t*(24+5*(j%6)));
                    if(scene.Trace(wave.Origin+Z*6,point)<.999)continue;
                    cloud.Haze(point,right,up,12+t*38,scene.Arena.Snow?0xC4D3E5:0xB09B82,164*u*(.57+j%4*.14),j*.17+t);
                    if(t<.42&&j%2==0)cloud.Haze(point+Z*6,right,up,15*(1-t),0xFF9729,176*(1-t/.42),j+t);
                }
                if(t<.19)cloud.Haze(wave.Origin+Z*13,right,up,37,0xFFF4BD,203*(1-t/.19));
                foreach(var part in cloud.Sorted())yield return part;
            }
        if(g.Landing is {} ring&&!Outside(ring.Origin,LandingWave.Radius))
            foreach(var part in LandingRing(scene,ring))yield return part;
        for(int i=0;i<g.Yards.Length;i++)
        {
            var yard=g.Yards[i];
            if(Outside(yard.Point,yard.Wrecked&&g.Time-yard.Changed<1.3?210:142))continue;
            foreach(var polygon in ScrapYard(yard,i+1,eye,g.Time,ScaleAt(yard.Point),scratch,vapour))yield return polygon;
        }
        foreach(var job in g.Projects)
        {
            if(job.Kind==Purchase.Reclaim&&(job.Slot<0||job.Slot>=Sector.Facilities)||
                job.Progress<=0&&job.East!=g.Economy.Home.East||Outside(job.Target,233))continue;
            foreach(var part in Assembly(job,g.Time,eye,ScaleAt(job.Target)))yield return part;
        }
        foreach(var jet in g.Streams)
            if(!Outside(jet.Origin+jet.Axis*.5,jet.Axis.Length*.5+jet.Across.Length+22))
                foreach(var fx in AuroraField(jet,g,eye,right,up,focal,flames!))yield return fx;
        foreach(var flight in g.Flights)
            if(!Outside(flight.Center,140))
                foreach(var fx in FlightArt(flight,g.Time,eye,right,up,flight.Source==g.Viewer))yield return fx;
        if(g.Cruiser is {} cruiser)
        {
            var pose=cruiser.Pose(g.Time);
            if(!Outside(pose.Center,292*CruiserView.Scale))
            {
                var model=new Mesh(eye,-5843,CruiserView.Scale,pose.Center,scratch)
                    {VapourView=vapour,VapourAge=g.Time,LongRange=true,ColdPlasma=cruiser.Side<0};
                DrawCruiser(model,pose,cruiser.Side<0,g.Time,cruiser.Hull<=0,g.Time-cruiser.HitAt<.11,
                    cruiser.Mark.HasValue?cruiser.Aim??cruiser.Mark:null,true,
                    g.Time-cruiser.GunAt<.081?cruiser.Barrel:0);
                foreach(var facet in model.Sorted(true))yield return facet;
            }
            if(cruiser.Mark is {} pin&&!Outside(pin,CruiserView.Blast+45))
                foreach(var facet in CruiserWarning(scene,cruiser,g.Time,eye,pin))yield return facet;
        }
        IEnumerable<Patch> Flyover(AirPass pass)
        {
            var frame=pass.Jet(g.Time);
            if(!Outside(frame.Center,270))
            {
                var plane=new Mesh(eye,-5963,pivot:frame.Center,scratch:scratch)
                    {VapourView=vapour,VapourAge=g.Time,LongRange=true,ColdPlasma=pass.Side<0};
                AttackJet(plane,pass,g.Time,frame);
                foreach(var facet in plane.Sorted(true))yield return facet;
                // White wingtip condensation follows the actual turn, even
                // during the climbing exit, instead of pointing at the floor.
                for(int s=-1;s<=1;s+=2)
                {
                    bool east=pass.Side<0;
                    V Tip(double age)=>pass.Jet(g.Time-age).Point(east?86:-61,s*(east?123:124),2);
                    var a=Tip(0);
                    var edge=right*.62;
                    for(int k=1;k<=8;k++)
                    {
                        var b=Tip(k*.072);
                        var n=(b-a).Cross(eye-b).Unit;
                        if(n.Dot(edge)<0)n=n*(-1);
                        var wing=n*(.67+.55*k);
                        yield return new Patch(new[]{a-edge,b-wing,b+wing,a+edge},0xD6EEFF,FaceId:-5964)
                            {Opacity=(byte)(116-14*k)};
                        edge=wing;a=b;
                    }
                }
            }
            for(int i=pass.Done;i<pass.Impacts.Length;i++)
            {
                double age=g.Time-pass.Released(i);
                if(age<=0||age>=AirPass.Fall)continue;
                V p=pass.Bomb(i,g.Time);
                if(Outside(p,130))continue;
                var d=(pass.Bomb(i,g.Time+.007)-pass.Bomb(i,g.Time-.007)).Unit;
                var model=new Mesh(eye,-5965,pivot:p,scratch:scratch){LongRange=true};
                Charge(model,p,d,pass.Wing,pass.Side<0);
                foreach(var facet in model.Sorted())yield return facet;
                // A short, fading wake instead of a powered missile plume.
                V tail=p-d*17;
                for(int k=0;k<4&&age>.032*(k+1);k++)
                {
                    V back=pass.Bomb(i,g.Time-.032*(k+1))-d*17;
                    var n=(back-tail).Cross(eye-tail).Unit;
                    var w=n*(1.18+k*.56);
                    yield return new Patch(new[]{tail-w,back-w,back+w,tail+w},pass.Side>0?0xFFEBCC:0x9DEFFF,FaceId:-5966)
                        {Opacity=(byte)(162-39*k)};
                    tail=back;
                }
            }
        }
        foreach(var pass in g.Incoming)
            foreach(var facet in Flyover(pass))yield return facet;
        foreach(var pass in g.Departing)
            foreach(var facet in Flyover(pass))yield return facet;
        foreach(var burst in g.Bursts)
            if(!Outside(burst.Center,Math.Max(175,burst.Radius)))
                foreach(var fx in BlastArt(burst,g.Time,eye,vapour,scene.Arena.Snow))yield return fx;
        foreach(var drop in g.MossFlights)
            if(!Outside(drop.Center,68))
                foreach(var fx in MossFlight(drop,eye,right,up,g))yield return fx;
        foreach(var mark in g.MossSplashes)
            if(!Outside(mark.Point,42))
                foreach(var fx in MossSplash(mark,eye,right,up,g.Time))yield return fx;
        foreach(var trace in g.Trails)
        {
            double u=Compat.Clamp((g.Time-trace.Time)/trace.Duration,0,1);
            if(trace.Aerial)
            {
                bool pilot=trace.Human&&g.Viewer==0&&g.Drive.Active;
                if(pilot||!Outside((trace.Start+trace.End)*.5,(trace.End-trace.Start).Length*.51+20))
                    foreach(var patch in VisibleRound(trace,trace.Start,eye,right,up,focal,u,pilot))yield return patch;
                continue;
            }
            if(trace.PortSlot>0)
            {
                bool atSight=trace.PortSlot>0&&g.Calls.Gunport is {} port&&trace.PortSlot==port.Sector+1;
                if(atSight||!Outside((trace.Start+trace.End)*.5,(trace.End-trace.Start).Length*.51+20))
                    foreach(var patch in MountedBurst(trace,eye,right,up,focal,u,atSight))yield return patch;
                continue;
            }
            if(trace.Gun!=null)
            {
                var middle=(trace.Start+trace.End)*.5;
                if(!Outside(middle,(trace.End-trace.Start).Length*.51+16))
                    foreach(var patch in GunTrail(trace,g,eye,right,up,focal,u))yield return patch;
                continue;
            }
            var line=trace.End-trace.Start;
            V a=trace.Start+line*(.84*u),b=trace.Start+line*Math.Min(1,.38+u);
            if(line.Length<.001)continue;
            var normal=line.Cross(eye-a).Unit;if(normal.Length<.5)normal=right;
            if(trace.Kind!=TrailKind.Spark)
                foreach(var fx in Emission(trace,u,normal,right,up))yield return fx;
            if(trace.Kind is TrailKind.Laser or TrailKind.Service or TrailKind.Bullet)continue;
            if(trace.Size>1)
            {
                b=trace.Start+line*Math.Min(1,u*1.16);a=b-line.Unit*Math.Min(73,line.Length*u*1.16);
                var edge=normal*trace.Size;
                yield return new(new[]{a-edge*.15,b-edge,b+edge,a+edge*.15},trace.Color,FaceId:-5013);
                yield return new(new[]{b-right*trace.Size,b+up*trace.Size,b+right*trace.Size,b-up*trace.Size},0xFFF9E0,FaceId:-5013);
                if(u>.84)
                {
                    var r=trace.Size*(1+4*(u-.84)/.16);
                    yield return new(new[]{b-right*r,b+up*r,b+right*r,b-up*r},trace.Color,FaceId:-5013);
                }
            }
            var width=normal*(trace.Size>1?trace.Size*.37:Math.Clamp((a-eye).Length*.002,.14,1.8));
            yield return new(new[]{a-width,b-width*.4,b+width*.4,a+width},trace.Size>1?0xFFFAD1:trace.Color,FaceId:-5013);
        }
        if(g.Bomb.Enabled)
        {
            foreach(var part in CastingHall(eye,forward,g.Time))yield return part;
            if(g.Bomb.State is ChargeState.Planted or ChargeState.Dropped&&g.Bomb.Marker is {} beaconSpot)
            {
                V pad=beaconSpot-Z*64;
                var beacon=new Mesh(eye,-5001);
                V axis=new(1,0,0);
                beacon.Part(pad,pad+Z*11,axis,15,12,0x243741);
                beacon.Part(pad+Z*11,pad+Z*16,axis,13,10,g.Bomb.Site>=0&&g.Time%1<.5?0xFF5938:0xFCC35D);
                foreach(var p in beacon.Sorted())yield return p;
            }
            yield break;
        }
        V x=new(1,0,0),y=new(0,1,0);
        if(g.Tools.Ground is {} kitBase)
        {
            var kit=new Mesh(eye,-5841,pivot:kitBase+Z*11,scratch:scratch);
            int glow=g.Tools.Issue.Length>0?0xFF6047:0x65FADD;
            if(g.Tools.Choice==3)new Gear(kit,kitBase,x,Z,1,1,glow).Mine(g.PlayerTeam==Team.CT,true);
            else DrawKit(kit,kitBase,g.Tools.Choice==1,4,g.PlayerTeam==Team.CT,1,glow,g.PlayerYaw);
            V along=new(Math.Sin(g.PlayerYaw),Math.Cos(g.PlayerYaw),0);
            V side=along.Cross(Z);
            for(int i=0;i<4;i++)
            {
                V dx=side*(i<2?1:-1),dy=along*(i%2==0?1:-1);
                V corner=kitBase+dx*25+dy*20+Z*2;
                kit.Part(corner,corner-dx*10,Z,1,1,glow);
                kit.Part(corner,corner-dy*10,Z,1,1,glow);
                kit.Part(corner,corner+Z*7,dx,1,1,glow);
            }
            V scan=kitBase+Z*(3+g.Time*29%20);
            kit.Part(scan-side*24,scan+side*24,along,15,.35,glow);
            foreach(var part in kit.Sorted(true))yield return part;
        }
        if(g.Projection is {} proj)
        {
            var ghost=new Mesh(eye,-5841,pivot:proj,scratch:scratch);
            var ground=proj-Z*63;
            int c=g.ClearPad?0x65FADD:0xFF6047;
            V d=new(Math.Sin(g.PlayerYaw),Math.Cos(g.PlayerYaw),0);
            for(int j=0;j<20;j++)
            {
                V Edge(double k)=>ground+(x*Math.Cos(k*Math.PI/10)+y*Math.Sin(k*Math.PI/10))*41;
                ghost.Part(Edge(j),Edge(j+.78),Z,1.3,1.5,c);
            }
            if(g.Calls.Selection==1)
                LauncherPod(ghost,ground,g.PlayerTeam==Team.CT,g.PlayerYaw,-1,c);
            else if(g.Calls.Selection>=3)
            {
                DrawKit(ghost,ground+Z*(5+Math.Sin(g.Time*4)*1.6),g.Calls.Selection==3,4,g.PlayerTeam==Team.CT,1,c);
                for(int j=-1;j<=1;j+=2)
                {
                    V rib=ground+x*(j*30);
                    ghost.Part(rib,rib+Z*42,y,.7,.7,c);
                    ghost.Part(rib+Z*42,rib-x*(j*6)+Z*42,y,.7,.7,c);
                }
            }
            else for(int j=-1;j<=1;j+=2)
            {
                V r=Z.Cross(d)*j;
                ghost.Part(ground+r*25,ground+r*8+Z*39,d,1,1.5,c);
                ghost.Part(ground+r*8+Z*39,ground+r*16+Z*64,d,1,1.5,c);
                ghost.Part(ground+r*16+Z*64-d*18,ground+r*16+Z*64+d*61,Z,2,2,c);
            }
            double scan=4+g.Time*43%(g.Calls.Selection>=3?38:60);
            if(g.Calls.Selection==1)
                LauncherPod(ghost,ground,g.PlayerTeam==Team.CT,g.PlayerYaw,-1,c);
            else if(g.Calls.Selection>=3)
                ghost.Part(ground+Z*scan-d*22,ground+Z*(scan+.65)-d*22,new V(d.Y,-d.X,0),26,.55,c);
            else ghost.Round(ground+Z*scan,ground+Z*(scan+1.6),x,20,20,c);
            foreach(var part in ghost.Sorted(g.Calls.Selection is 3 or 4))yield return part;
        }
        foreach(var p in g.Calls.Pads??Array.Empty<Emplacement>())
        {
            if(p.Driver==g.Viewer||Outside(p.Eye,194)&&Outside(p.Eye+Z*190,209))continue;
            var stand=new Mesh(eye,-5840);
            var basePos=p.Eye-Z*64;
            int accent=Banner.Color(p.East);
            double padAge=g.Time-p.Ready;
            double fold=p.Fold==0?0:Math.Clamp((g.Time-p.Fold)/1.2,0,1);
            double scale=1-fold*fold;
            if(p.Hull==0)scale=Math.Pow(scale,7);
            if(scale<.025)continue;
            var origin=basePos+Z*CargoHeight(padAge,basePos.Z,true);
            stand.LandingShadow(basePos,36*scale,origin.Z-basePos.Z);
            if(padAge<.9)
            {
                stand.VapourView=vapour;stand.VapourAge=padAge+1.6;
                LandingZone(stand,basePos,vapour,padAge,.94,scene.Arena.Snow,accent);
                if(padAge<0)for(int j=0;j<4;j++)
                {
                    var arm=(j%2==0?x:y)*(j<2?1:-1);
                    Brake(stand,origin+arm*18+Z*3,arm,vapour,origin.Z-basePos.Z,padAge,.88,p.East,j);
                }
            }
            int beacon=p.Blink>g.Time?0xFFFBDC:p.Hull<110?0xFF5F46:accent;
            if(padAge>=0)stand.Round(basePos,basePos+Z*(scale*2),x,33*scale,33*scale,beacon);
            DrawEmplacement(stand,origin,p.East,p.Heading,scale,beacon,p.Hull<110,(origin-eye).Length<480);
            foreach(var m in stand.Sorted())yield return m;
        }
        foreach(var p in g.Debris)if((p.Base-eye).Length<(p.Kind<2?900:1660)&&!Outside(p.Base,p.Kind<2?110:260))
            foreach(var part in Remains(eye,p,g.Time,vapour,scene.Arena.Snow))yield return part;
        foreach(var part in Cover(g,eye,scene,lens,focal))yield return part;
        for(int i=0;i<Math.Min(g.Breaches.Length,scene.BreachSites.Length);i++)
        {
            var site=scene.BreachSites[i];
            if(Outside((site.Low+site.High)*.5,g.Breaches[i].Hull==0?204:115))continue;
            foreach(var part in Infill(eye,vapour,scene.InfillModels[i],g.Breaches[i],g.Time))yield return part;
        }
        for(int i=0;i<g.Grid.Length;i++)
        {
            var c=g.Grid[i];
            if(c.Tier>0||Outside(c.Point,111))continue;
            bool underway=false;
            foreach(var job in g.Projects)
                if(job.Kind==Purchase.Grid&&job.Slot==i&&job.Progress>0){underway=true;break;}
            if(underway)continue;
            var floor=c.Point-Z*64;
            var pad=new Mesh(eye,-5680-i);
            pad.Round(floor+Z*.4,floor+Z*2,x,42,42,0xF5BA4A,.96);
            pad.Round(floor+Z*2,floor+Z*3,x,37,37,0x314251,.98);
            foreach(var part in pad.Sorted())yield return part;
            var p=c.Point-Z*(6+1.5*Math.Sin(g.Time*2.7));
            V At(double dx,double dy)=>p+right*dx+Z*dy;
            Patch Emblem(double r,int tone)=>new(new[]{At(0,r),At(.85*r,.5*r),At(.85*r,-.5*r),
                At(0,-r),At(-.85*r,-.5*r),At(-.85*r,.5*r)},tone,FaceId:-5680-i);
            Patch Bar(double a,double b,double w,double h)=>new(new[]{At(a,b),At(a+w,b),At(a+w,b+h),At(a,b+h)},0xFFDC76,FaceId:-5680-i);
            yield return Emblem(10,0xFBD061);
            yield return Emblem(9,0x0B1927);
            yield return Bar(-3.2,-4.7,1.35,9.4);
            yield return Bar(-2,3.35,5.3,1.35);
            yield return Bar(-2,-.68,4.2,1.36);
            yield return Bar(-2,-4.7,5.3,1.35);
        }
        foreach(var s in g.Sectors)
        {
            if(Outside(s.Center,229))continue;
            V root=s.Center-Z*64;
            int color=Banner.Owner(Math.Sign(s.Lift));
            var post=new Mesh(eye,-5100-s.Id);
            if((eye-s.Center).Length<760)
            {
                for(int i=0;i<4;i++)
                {
                    V d=(i%2==0?x:y)*(i<2?1:-1),u=Z.Cross(d);
                    V border=root+d*Sector.Radius+Z*.6;
                    foreach(int edge in new[]{-1,1})
                    {
                        V a=border+u*(edge*Sector.Radius),b=a-u*(edge*36);
                        yield return new(new[]{a,b,b-d*4,a-d*4},s.Contested?0xFFCE55:color,FaceId:-5150-s.Id);
                    }
                }
            }
            post.Round(root,root+Z*8,x,23,23,0x26374A,.78);
            post.Round(root+Z*8,root+Z*11,x,18,18,color);
            post.Part(root,root+Z*145,x,1.8,1.8,0xDCE6ED);
            if(s.Hull>0)
            {
                Bastion(post,s,root,eye,g.Time);
            }
            foreach(var p in post.Sorted())yield return p;
            V Flag(double u)=>root+y*(u*49)+x*(Math.Sin(g.Time*4-u*6)*u*7)+Z*(71+71*Math.Abs(s.Lift)-3*u);
            for(int i=0;i<5;i++)
            {
                var a=Flag(i*.2);var b=Flag((i+1)*.2);
                yield return new(new[]{a,b,b-Z*26,a-Z*26},i==1?0xF5F4DD:color,FaceId:-5110-s.Id);
            }
        }
        foreach(var w in g.Arrivals)
        {
            if(w.Local||(eye-w.Eye).Length>950)continue;
            var warp=new Mesh(eye,-5120);
            double u=(g.Time-w.Start)/.84;
            for(int i=0;i<10;i++)
            {
                double a=Math.Tau*i/10+u*1.6;
                V d=new(Math.Cos(a),Math.Sin(a),0),side=Z.Cross(d);
                var pos=w.Eye-Z*63+d*(22-9*u)+Z*(u*74);
                warp.Part(pos-side*4,pos+side*4,Z,1,1,w.East?0x67FFDB:0x8ED6FF);
                if(u<.7)warp.Part(pos,pos+Z*(47*(.7-u)),side,.68,.68,0xC0F8FF,.2);
            }
            foreach(var p in warp.Sorted())yield return p;
        }
        foreach(var box in g.Front.Crates??Array.Empty<CacheBox>())
        {
            V a=box.Ground;
            double age=box.Airlift?g.Time-box.Ready:10;
            V pos=a+Z*CargoHeight(age,a.Z);
            if(Outside(pos,box.Launcher?90:46)&&(age>1||Outside(a,68)))continue;
            double pixels=ScaleAt(pos);
            int detail=pixels>4?2:pixels>1.15?1:0;
            var crate=new Mesh(eye,-5121,pivot:pos+Z*11,scratch:scratch){VapourView=vapour,VapourAge=age+1.6};
            int c=box.Launcher?0x7CE3FF:box.Health?0xFF695E:0xFFD055;
            if(box.Airlift)CargoRig(crate,a,pos,age,vapour,scene.Arena.Snow,c);
            if(box.Launcher)LauncherPod(crate,pos,box.East,box.Bearing,age);
            else DrawKit(crate,pos,box.Health,box.Uses,box.East,detail,bearing:box.Bearing);
            foreach(var p in crate.Sorted(!box.Launcher&&detail>0))yield return p;
        }
        if(g.Support.Factory is {} plant)
        {
            V origin=plant-Z*64;
            var hub=new Mesh(eye,-5020);
            // The respawn chamber is an open gantry with a light curtain and a ramp.
            V throat=origin-Z*.5;
            hub.Part(throat,origin+Z*7,x,28,34,0x243546,.94);
            hub.Part(origin-x*51+Z,origin-x*25+Z*5,y,20,2,0x566C82);
            hub.Part(origin+x*23+Z*6,origin+x*23+Z*71,x,5,27,0x112A3A);
            for(int i=0;i<5;i++)
            {
                V row=origin+x*17+Z*(14+i*11);
                hub.Part(row-y*19,row+y*19,Z,2,1.3,0x266577);
            }
            double scan=10+53*(.5+.5*Math.Sin(g.Time*3.4));
            foreach(int k in new[]{-1,1})
            {
                V post=origin+y*(k*27);
                hub.Part(post+Z*6,post+Z*69,y,7,23,0x395064,.84);
                hub.Part(post-x*21+Z*10,post-x*17+Z*63,y,4.2,2.4,0x172C39);
                hub.Part(post-x*24+Z*14,post-x*20+Z*61,y,1.52,1.5,0x62F1D2);
                for(int j=0;j<3;j++)
                {
                    var vent=post+y*(k*6.8)+Z*(19+j*13);
                    hub.Part(vent-x*8,vent+x*13,Z,2.6,1.5,0x1B3446);
                }
                hub.Part(post-x*25+Z*6,post-x*47+Z*2,y,3,1.5,0x65EED8);
            }
            hub.Part(origin+Z*66,origin+Z*80,x,27,33,0x547180,.84);
            hub.Part(origin-x*25-y*15+Z*72,origin-x*25+y*15+Z*72,Z,2,1.4,0x83FFE2);
            V cursor=origin-x*12+Z*scan;
            hub.Part(cursor-y*21,cursor+y*21,Z,1.15,2.6,0x93FFDA);
            for(int i=-2;i<=2;i++)
            {
                var p=origin-x*13+y*(i*7);
                hub.Part(p+Z*8,p+Z*scan,x,.42,.42,0x46BAC2);
            }
            foreach(var p in hub.Sorted())yield return p;
        }
        foreach(var post in g.Posts)
        {
            V a=post.Position-Z*64;
            if(Outside(a+Z*64,162))continue;
            var shell=new Mesh(eye,-5280,pivot:a+Z*63){VapourView=vapour,VapourAge=g.Time-post.Landed+3};
            bool broken=post.Hull<=0&&post.Guarded;
            LandingShell(shell,a,broken?g.Time-post.Expire+6:g.Time-post.Landed,0,post.Hull>0,broken,
                post.Heading,g.Time-post.Fired,vapour,scene.Arena.Snow,(post.Exit-post.Position).Unit,post.Elevation,ScaleAt(post.Position));
            foreach(var p in shell.Sorted(true))yield return p;
        }
        foreach(var pod in g.Pods)
        {
            var drop=pod.Position;
            var ship=new Mesh(eye,-5021,pivot:drop+Z*pod.Height(g.Time)){VapourView=vapour,VapourAge=g.Time-pod.Arrival+3};
            V ground=CapsuleHull.Ground(drop);
            V body=ground+Z*pod.Height(g.Time);
            if(Outside(body+Z*62,146)&&Outside(ground,150))continue;
            double eta=pod.Arrival-g.Time;
            int hot=eta<1.08?0xFF512C:0xFFC354;
            for(int i=0;i<8;i++)
            {
                V a=ground+CapsuleHull.Corner(i)+Z*1.6,b=ground+CapsuleHull.Corner(i+1)+Z*1.6;
                ship.Part(a,b,Z,1.1,1.65,hot);
                if(i%2==1||eta>1.5)continue;
                V ledge=(a+b)*.5;
                V inner=ledge+((ground-ledge) with{Z=0}).Unit*(13+Math.Sin(eta*13)*4);
                ship.Part(ledge+(a-b)*.19,inner,Z,1,1.9,0xFFE9AC);
                ship.Part(ledge+(b-a)*.19,inner,Z,1,1.9,0xFFE9AC);
            }
            if(pod.Id==0&&g.Front.Flight.HasValue)
            {
                foreach(var p in ship.Sorted(true))yield return p;
                continue;
            }
            LandingShell(ship,ground,g.Time-pod.Arrival,pod.Height(g.Time),pod.Guarded,false,0,20,vapour,scene.Arena.Snow,scale:ScaleAt(body+Z*62));
            foreach(var p in ship.Sorted(true))yield return p;
        }
        foreach(var b in new[]{g.Economy.Home,g.Economy.Rival})
        {
            if(b.Research==0)continue;
            if(!Outside(Combat.Depot(b.East),110))foreach(var part in DepotArt(eye,b.East))yield return part;
            int c=Banner.Color(b.East);
            V spawn=Strongholds.Position(b.East),plinth=Strongholds.Core(b.East)+Z*72;
            if(!Outside(spawn,210))
            {
                var hq=new Mesh(eye,b.East?-5252:-5251);
                var deck=spawn+Z*72;
                hq.Part(deck,deck+Z*44,x,60,58,0x202F42,.9);
                hq.Part(deck+Z*44,deck+Z*51,x,55,54,c);
                hq.Part(deck+Z*51,deck+Z*65,x,62,60,b.East?0x43959C:0x7187A0,.85);
                for(int s=-1;s<=1;s+=2)
                {
                    var leg=deck+y*(s*49);
                    hq.Part(leg-Z*38,leg+Z*66,x,54,10,b.East?0x1B616B:0x506075,.83);
                    for(int k=-2;k<=2;k++)
                    {
                        var light=leg+y*(s*10)+x*(k*18)+Z*21;
                        hq.Part(light,light+Z*13,x,6,2,k==0?c:0xA6D0D9);
                    }
                }
                var aerial=deck+Z*61+x*(b.East?29:-29);
                hq.Part(aerial,aerial+Z*86,x,4,4,0x506581,.52);
                hq.Part(aerial+Z*78,aerial+Z*85,x,4,4,c);
                hq.Part(aerial+Z*48,aerial+Z*51,x,31,5,0xC1E0E2);
                for(int j=0;j<b.Generator;j++)
                {
                    var cell=deck+x*(j*13-33)+Z*65;
                    hq.Part(cell,cell+Z*8,x,4,20,0xFFDD78);
                }
                foreach(var part in hq.Sorted())yield return part;
            }
            if(!Outside(plinth,275))
            {
            var m=new Mesh(eye,b.East?-5004:-5003);
            if(b.Integrity<=0)
            {
                for(int i=0;i<9;i++)
                {
                    var p=plinth+x*(i%3-1)*32+y*(i/3-1)*32;
                    m.Round(p,p+Z*(30+Math.Sin(g.Time*11+i)*25),x,14,14,i%2==0?0xFF643B:0xFFBC4F,.12);
                }
            }
            else if(b.East)
            {
                m.Round(plinth,plinth+Z*12,x,61,61,0x234556,.8,true);
                m.Round(plinth+Z*12,plinth+Z*16,x,48,48,c);
                var core=plinth+Z*(64+4*Math.Sin(g.Time*2)*(1-b.CoreCharge));
                double charge=b.CoreCharge;
                int energy=charge>.8?0xF5FFFF:charge>.52?0xA9FFFF:charge>.25?0x5BF9FF:c;
                if(charge>0)
                {
                    for(int j=0;j<6;j++)
                    {
                        double a=g.Time*4+j*Math.PI/3;
                        V spoke=new(Math.Cos(a),Math.Sin(a),0);
                        var bead=core+spoke*(68-charge*37)+Z*(Math.Sin(a*3)*18);
                        m.Round(bead,bead+Z*(3+charge*14),spoke,2+charge*2,3,energy,.2);
                    }
                }
                V rot=new(Math.Cos(g.Time),Math.Sin(g.Time),0);
                m.Round(core-Z*43,core-Z*4,rot,6,6,charge>.05?energy:0x33A995,5,true);
                m.Round(core-Z*4,core+Z*4,rot,30,30,0xACFFF8);
                m.Round(core+Z*4,core+Z*43,rot,30,30,energy,.15,true);
                for(int i=0;i<4;i++)
                {
                    V d=((i%2==0?x+y:x-y)*(i<2?1:-1)).Unit,u=Z.Cross(d);
                    V tip=plinth+d*53+Z*75;
                    m.Part(plinth+d*37,tip,u,16,12,0x3E596C,.82);
                    m.Part(tip,tip+Z*7,u,13,10,c);
                    m.Part(tip+Z*7,tip+Z*41-d*24,u,14,11,0x356779,.47);
                }
            }
            else
            {
                m.Part(plinth,plinth+Z*63,x,58,56,0x293F58,.88);
                for(int endCap=-1;endCap<=1;endCap+=2)
                for(int k=-1;k<=1;k+=2)
                {
                    var leg=plinth+x*(endCap*51)+y*(k*47);
                    m.Part(leg-Z*38,leg+Z*72-x*(endCap*8),x,16,15,0x345577,.76);
                    m.Part(leg+Z*47-x*(endCap*6),leg+Z*55-x*(endCap*6),x,15,14,0xF9B051,.93);
                    m.Part(leg+Z*55-x*(endCap*6),leg+Z*82-x*(endCap*9),x,14,13,0xC0D2DF,.75);
                    for(int j=0;j<3;j++)
                    {
                        var slash=leg+x*(endCap*14)+Z*(10+j*10);
                        m.Part(slash-y*9,slash+y*9+Z*6,x,2,2,0xFF8250);
                    }
                }
                m.Round(plinth+Z*100,plinth+Z*117,x,44,40,0x244565,.64);
                m.Round(plinth+Z*112,plinth+Z*117,x,36,32,0xFABB58,.91);
                m.Part(plinth+Z*63,plinth+Z*68,x,54,55,c);
                m.Part(plinth+Z*68,plinth+Z*91,x,48,49,0x172D42,1.15);
                for(int k=-1;k<=1;k+=2)
                {
                    for(int i=-2;i<=2;i++)
                    {
                        V p=plinth+x*(52*k)+y*(i*19)+Z*74;
                        m.Part(p,p+Z*10,x,2,8,0xABDAE2);
                    }
                    var side=plinth+y*(k*54);
                    m.Part(side,side+Z*62,x,19,10,0xB55D42,.8);
                }
                m.Part(plinth+Z*91,plinth+Z*102,x,61,60,0x8699AB,.84);
                m.Part(plinth+Z*102-x*36,plinth+Z*154-x*36,x,2,2,0x425062);
                m.Part(plinth+Z*153-x*36,plinth+Z*160-x*36,x,3,3,0xFF7D46);
            }
            if(b.Tower>0&&!b.East)
            {
                var head=Strongholds.Defense(b.East);
                var d=new V(Math.Sin(b.Turn),Math.Cos(b.Turn),0);
                m.Round(head-Z*30,head+Z*8,x,22,22,0x435A6B,.7);
                m.Round(head,head+d*44,Z,7,7,c);
            }
            foreach(var p in m.Sorted())yield return p;
            }
            for(int k=0;k<2;k++)
            {
                int slot=Combat.CampusSlot(b.East,k==0);
                var at=Combat.CampusPad(slot);
                if(Outside(at,204))continue;
                bool active=b.Campus.Construction==(k==0?Purchase.Lab:Purchase.Works);
                if(active||(k==0?b.Campus.Lab:b.Campus.Works)==0)
                    foreach(var piece in SitePad(b,slot,eye,g.Time))yield return piece;
            }
            var bay=Strongholds.Bay(b.East)-Z*64;
            // The starter scout is parked in the open. The dispatch gate belongs
            // to the engineer-built factory and disappears when it is destroyed.
            if(b.Campus.Works>0&&!Outside(bay+Z*82,210))
            {
                var hangar=new Mesh(eye,-5210-(b.East?1:0));
                var f=b.East?x*(-1):x;
                if(!b.East)
                {
                    hangar.Part(bay+Z*135+f*62,bay+Z*169+f*62,x,14,142,0x324C70,.9);
                    hangar.Part(bay+Z*134+f*76,bay+Z*142+f*76,x,2,139,0xF6AF52);
                    if(ScaleAt(bay)>.34)for(int i=-2;i<=2;i++)
                    {
                        var hatch=bay+f*76+Z*149+y*(i*43);
                        hangar.Part(hatch-y*15,hatch+y*15,x,2.8,4,0xA8E8FF);
                    }
                }
                hangar.Part(bay+Z*139+f*48,bay+Z*147+f*48,x,6,141,c);
                foreach(int k in new[]{-1,1})
                {
                    var p=bay+y*(135*k);
                    hangar.Part(p+f*47,p+f*47+Z*142,x,9,10,0x213243);
                    hangar.Part(p+f*57+Z*9,p+f*57+Z*134,x,1.8,3,c);
                    if(ScaleAt(bay)>.34)for(int i=0;i<4;i++)
                    {
                        var led=p+f*(93+i*18)-y*(k*23)+Z*.8;
                        hangar.Part(led,led+Z*.6,x,6,3,c);
                    }
                }
                foreach(var part in hangar.Sorted())yield return part;
            }
        }
        foreach(var wreck in g.Wrecks)
        {
            // The old fixed switch from the launch point to the ground
            // missed a falling aircraft halfway down from the flight ceiling.
            if(wreck.Value<=0&&wreck.Age>2.3)continue;
            var paths=wreck.Paths;
            if(paths==null&&wreck.Age<3.5)paths=Fracture.Trace(scene,wreck,wreck.Course);
            var actual=paths==null?wreck.Point:paths[0].Position(wreck.Age);
            if(Outside(actual,wreck.Age<3.5?472:216)&&
               (wreck.Age>=1.82||Outside(wreck.Origin,275)))continue;
            var model=default(BaseView) with{East=wreck.East,LostCourse=wreck.Course,LostUnit=wreck.Model,Age=wreck.Age};
            foreach(var part in Wreckage(scene,model,eye,wreck.Origin,vapour,124*ScaleAt(actual),wreck with{Paths=paths}))yield return part;
        }
        for(int index=-2;index<g.OtherVehicles.Length;index++)
        {
            var b=index==-2?g.Economy.Home:index==-1?g.Economy.Rival:g.OtherVehicles[index];
            if(b.Wreck is {} debris&&!Outside(debris,220))
                foreach(var part in Wreckage(scene,b,eye,debris,vapour,124*ScaleAt(debris)))yield return part;
            if(b.Unit==0)continue;
            var v=b.Position+Z*Strongholds.HullOffset(b.Unit);
            double radius=Titan.Is(b.Unit)?b.Unit==Titan.Colossus?477:256:195;
            if(b.AirTime==0&&Outside(v,radius)&&b.Seeker==null)continue;
            if(b.AirTime>0)
            {
                v+=Z*(205*b.AirTime/3);
                var cradle=new Mesh(eye,-5220);
                for(int i=0;i<4;i++)
                {
                    var d=(i%2==0?x:y)*(i<2?1:-1);
                    var p=v+d*(55*Strongholds.Scale(b.Unit));
                    cradle.Part(p-Z*26,p+Z*24,Z.Cross(d),9,7,0xEB774A);
                    cradle.Exhaust(p-Z*26,d*.18-Z,Math.Min(26,3+b.AirTime*63),4.8,g.Time+i*.12,true);
                }
                foreach(var p in cradle.Sorted())yield return p;
            }
            if(b.Seeker is {} orbPos)
            {
                var bolt=new Mesh(eye,-5378);
                V axis=b.SeekerAxis;
                V rim=axis.Cross(Math.Abs(axis.Z)>.91?x:Z).Unit;
                bolt.Round(orbPos-axis*12,orbPos+axis*6,rim,5,5,0xA4C1D4,.76);
                bolt.Round(orbPos+axis*6,orbPos+axis*13,rim,5,5,0xC4FFF4,.19);
                bolt.Exhaust(orbPos-axis*12,axis*(-1),29+3*Math.Sin(g.Time*40),3.7,g.Time,true);
                foreach(var part in bolt.Sorted())yield return part;
            }
            if(index==-2&&g.Drive.Active&&g.Drive.Cockpit)continue;
            if(g.Watch.Playing&&g.Watch.Vehicle>0&&b.East==g.Economy.Rival.East&&b.VehicleId==g.Watch.Vehicle)continue;
            foreach(var p in VehicleLight(scene,b,v,eye,g))yield return p;
            int maximum=Combat.HullCapacity(b.Unit);
            if(b.Hull<maximum&&(v-eye).Length<1350)
            {
                var harm=new Mesh(eye,-5376){VapourView=vapour,VapourAge=g.Time};
                V front=new(Math.Cos(b.Course),Math.Sin(b.Course),0),side=Z.Cross(front);
                for(int j=0;j<4*(maximum-b.Hull)/maximum+1;j++)
                {
                    var q=v+front*(j*9-18)+side*((j%2*2-1)*15)+Z*(b.Unit is 2 or 4?19:13);
                    harm.Part(q-front*4,q+front*6+side*2,side,3,2,0x222836,.56);
                    harm.Part(q+Z*2,q+Z*2+front*4,side,1,.8,b.Scar==0?0xFFAF4F:b.Scar,.42);
                }
                if(b.Hull*3<=maximum)
                {
                    var fire=v-front*12+Z*15;
                    for(int j=0;j<6;j++)
                    {
                        double u=(g.Time*(j%2==0?1.8:1.13)+j*.371)%1;
                        V q=fire+side*((j%3-1)*6)+Z*(u*46)-front*(u*u*14);
                        if(j%2==0)harm.Haze(q+Z*14,right,up,11+u*10,0x3A3941,165*(1-u),.48*j);
                        else harm.Fire(q-Z*(u*11),right,up*1.52,12-u*5,0xFF642E,u<.43?0xFFF9BD:u<.68?0xFFCF43:0xFF9423,j*.88,false);
                    }
                }
                foreach(var part in harm.Sorted())yield return part;
            }
            if(!Outside(v,Math.Max(217,radius)))
            {
                V roadNormal=b.Unit==3?b.Air.Up(b.Course):default;
                if(b.Unit!=3&&!b.Gliding&&b.AirTime<=0&&!scene.Arena.Demolition)
                    roadNormal=GroundFrame(scene,b,ref v);
                if(b.Unit!=3&&b.AirTime<=0&&(v-eye).Length<(Titan.Is(b.Unit)?1220:955))
                {
                    var shade=new Mesh(eye,-5219,1,v,scratch);
                    shade.LandingShadow(v with{Z=scene.RoadLevel(v)-64},Titan.Is(b.Unit)?117:b.Unit==1?47:Rig.Bastion(b.Unit,b.East)?46:64,0);
                    foreach(var part in shade.Sorted())yield return part;
                }
                // Keep the installed hardpoints, moving joints and faction armour
                // for every visible chassis, including the far side of the harbour.
                var model=Vehicle(eye,b.East,b.Unit,v,b.Course,b.Travel,g.Time,Strongholds.Scale(b.Unit),
                    roadNormal,b.Azimuth,b.Elevation,Math.Max(b.BarrelPulse,b.Flash),b.Hand,b.Fitted,b.Pods,scratch,
                    engineOn:b.Gliding||b.Unit==3&&b.AirTime<=0&&b.Position.Z>76,plume:new(right,up,focal,flames),
                    coarseness:1/(ScaleAt(v)*Strongholds.Scale(b.Unit)));
                foreach(var p in model)yield return p;
            }
        }
        // A grenade's detonation is already in Bursts; never put the old
        // flat HUD ring on top of the volumetric flash.
        foreach(var c in g.Thrown)
        {
            var delta=c.Point-eye;
            if(delta.Length<16||delta.Dot(forward)<-12)continue;
            double spin=c.Age*11;
            V lift=c.Direction.Length<.1?Z:new V(Math.Sin(spin),0,Math.Cos(spin));
            var round=new Mesh(eye,-5144,pivot:c.Point,scratch:scratch);
            new Gear(round,c.Point,new(0,-1,0),lift,.46,delta.Length<150?2:delta.Length<440?1:0)
                .Grenade(!g.Bomb.Enabled&&c.Side<0,c.Kind,1,true);
            foreach(var part in round.Sorted(true))yield return part;
        }
        foreach(var c in g.Mines)
        {
            var delta=c.Point-eye;
            if(delta.Dot(forward)<-15||delta.Length>1600)continue;
            var mine=new Mesh(eye,-5145,pivot:c.Point,scratch:scratch);
            new Gear(mine,c.Point,new V(0,1,0).Cross(c.Normal).Unit,c.Normal,1,delta.Length<180?2:delta.Length<520?1:0)
                .Mine(c.Side<0,c.Active);
            foreach(var part in mine.Sorted(true))yield return part;
        }
        if(g.Pulse is {Burst:false} orb)
            foreach(var part in OrbArt(orb,eye,right,up))yield return part;
    }
}
