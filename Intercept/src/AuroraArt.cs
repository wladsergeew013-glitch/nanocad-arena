namespace CadDustLab;

internal static partial class WorldArt
{
    private static IEnumerable<Patch> AuroraField(AuroraJet jet,CombatSnapshot game,V eye,V right,V up,
        double focal,List<HeatSpot> spots)
    {
        const int id=-5028;
        var forward=up.Cross(right);
        double time=game.Time,phase=time*6.7+jet.Source*.61;
        var a=jet.Origin;
        double distance=(a-eye).Length;
        bool near=jet.Source==game.Viewer&&!game.ShoulderView&&!game.Dead&&!game.Hidden&&
                  game.Weapon.Id=="aurora"&&distance<22;
        bool detail=distance<780;
        if(near)
        {
            V tip=ViewModels.Muzzle(game);
            a=eye+forward*16+(right*tip.X+up*tip.Y)*(16/focal);
        }
        else if(detail)
        {
            var t=new Trail(a,jet.End(0),time,0){Source=jet.Source,Machine=jet.Ionic,Bearing=jet.Bearing};
            a=GunTip(t,game,eye,right,up,Combat.Kits["aurora"]);
        }
        var axis=jet.End(0)-a;
        double length=axis.Length;
        // Beyond the nozzle the spread is governed by the real cone, not a
        // fixed visual aperture. A blocked ray must not grow to full width.
        double slope=jet.Across.Length/Math.Max(1,jet.Axis.Length);
        double widthScale=Math.Clamp(slope*6,.3,2.25);
        var normal=axis.Cross(eye-a).Unit;
        if(normal.Length<.3)normal=right;
        var along=near?(up*.96-right*.72).Unit:axis.Unit;
        double dx=along.Dot(right),dy=along.Dot(up),mag=Math.Sqrt(dx*dx+dy*dy);
        if(mag<.02){dx=0;dy=1;}else{dx/=mag;dy/=mag;}
        int spark=jet.Ionic?0xCFFFFF:0xFFEB86;

        // A slice has one world plane and one texture origin, even when clipped.
        // Screen bounds limit fill cost when the camera intersects another jet.
        Patch? Puff(V p,double radius,double aspect,double temperature,double density,double seed,double speed,bool rises=false)
        {
            var d=p-eye;
            double z=d.Dot(forward);
            if(z<4.2||density<.015||radius<=0)return null;
            double scale=focal/z,x=d.Dot(right)*scale,y=d.Dot(up)*scale;
            double r=Math.Min(detail?155:89,radius*scale);
            if(r<.55||Math.Abs(x)>800+r||Math.Abs(y)>450+r)return null;
            spots.Add(new((float)x,(float)y,(float)r,(float)(rises?0:dx),(float)(rises?1:dy),
                (float)aspect,temperature<0?95:(float)temperature,(float)density,(float)(time*speed),(float)(seed+jet.Source*.09),jet.Ionic,temperature<0?Vapour.Smoke:Vapour.Jet));
            var h=up*(r/scale);var w=right*(r/scale);
            return new(new[]{p-h-w,p-h+w,p+h+w,p+h-w},0,FaceId:id){Opacity=0,FireLayer=spots.Count};
        }
        // Thin continuous fingers give the RGB-only CAD vector viewport a
        // silhouette without turning translucent smoke into a solid surface.
        if(length>(near?3:6))
        {
            int steps=detail?13:6;
            for(int layer=0;layer<(detail?3:2);layer++)
            {
                V last=a,prev=normal*(near?.16:.51);
                for(int i=1;i<=steps;i++)
                {
                    double u=i/(double)steps;
                    double f=u*(1-.18*layer);
                    if(near)f=35*f/(length*(1.15-f)+35*f);
                    double rise=Math.Sin(u*11-phase)*.32+Math.Sin(u*22-phase*2)*.14;
                    double w=(near?1.9*Math.Sqrt(widthScale):length*slope*.48)*Math.Sin(u*Math.PI)*(.88+.21*Math.Sin(phase*1.35-u*14));
                    var center=a+axis*f+normal*(w*rise);
                    var edge=normal*(w*(1-layer*.34)+.01);
                    yield return new(new[]{last-prev,center-edge,center+edge,last+prev},
                        layer==0?(jet.Ionic?0xEC465B:0xEF4913):layer==1?0xFFAE21:spark,FaceId:id){FireLayer=-1};
                    last=center;prev=edge;
                }
            }
        }

        // Fuel has a narrow, white-hot root, then entrains air and breaks up.
        // The small t near the muzzle compensates for first-person perspective.
        double Frac(double x)=>x-Math.Floor(x);
        if(length>1&&(!near||axis.Dot(forward)>0))
        {
            // Constant spacing in apparent radii avoids gaps along a long narrow jet.
            double growth=length*slope/6.5;
            int steps=near?14:Math.Clamp((int)Math.Ceiling(Math.Log(1+growth)/Math.Max(.01,slope)*1.12),
                detail?19:12,detail?43:23);
            for(int i=0;i<steps;i++)
            {
                double u=i/(double)(steps-1);
                double f=near?20*u/(length*(1-u)+20*u):growth>.01?(Math.Pow(1+growth,u)-1)/growth:u;
                double travel=length*f,z=near?16+travel*Math.Max(.1,axis.Unit.Dot(forward)):travel;
                double fold=Math.Sin(phase-8*u)+.38*Math.Sin(2.42*phase-18*u);
                double radius=near?z*(.039+.039*u*Math.Sqrt(widthScale)):6.5+travel*slope*(1.12+.084*fold);
                var p=a+axis*f+normal*(radius*.099*fold)+Z*(radius*.095*u);
                double spread=near?1.27:1.63;
                double alpha=(near?1.57:1.64)*(1-u*u*.84);
                if(i%3==0&&Puff(p,radius*1.47,spread,48+56*(1-u),.42*alpha,i*.095,1.43) is {} halo)yield return halo;
                if(Puff(p,radius,spread,181-u*104,alpha,i*.031,1.69) is {} root)yield return root;
            }
        }

        // Each rotating eddy follows one real clipped ray. Stagger lifetimes
        // so the appearance evolves continuously across simulation updates.
        double fan=near?UnitTime((slope-.16)/.59):0;
        int count=detail?20+(int)Math.Round(fan*10):8;
        for(int i=0;i<count;i++)
        {
            int ray=1+((i*13)%36);
            var line=jet.End(ray)-a;
            double len=line.Length;
            if(len<5||near&&line.Dot(forward)<=0)continue;
            double seed=i*.61803398875;
            double u=Frac(time*(.83+Frac(seed)*.57)+i*.3819+jet.Source*.12);
            double f=near?33*u/(len*(1-u)+33*u):u;
            double fade=Math.Sin(u*Math.PI);
            var drift=Z*(u*u*(near?6:19))+normal*(Math.Sin(phase-7*u+seed)*len*f*.028);
            double rad=(near?(16+len*f)*(.035+.042*Math.Sqrt(widthScale)):len*f*slope*.82)*(.64+.60*Frac(seed*3.13));
            // Only the fringes follow the outer spread on a near view.
            // Keep the flowing tongues connected to the bright jet.
            var p=a+line*f+drift;
            if(near&&length>1)
            {
                double inward=.34*(1-u*.38)+fan*(.39-.17*u);
                p+=(axis*(f*len/length)-line*f)*inward;
            }
            double strength=fade*(near?.93:1.26);
            if(fan>0)
            {
                rad*=1+.76*fan;
                var bridge=p+(a+axis*f-p)*.51;
                if(i%2==0&&Puff(bridge,rad,1.22,118-79*u,fan*strength*.72,seed,.92) is {} tongue)
                    yield return tongue;
            }
            if(Puff(p,rad*1.12,1.47,109-78*u,strength,seed,1.43) is {} puff)yield return puff;
            if(detail&&i%3==0&&u>.15&&u<.92)
            {
                var swirl=p+Z*(rad*.65)+normal*(rad*.37*Math.Sin(8*seed+phase+u*5));
                if(Puff(swirl,rad*.81,1.78,124-u*94,strength*.83,seed,.89,true) is {} tip)yield return tip;
            }
            if(u>.39&&i%2==0&&Puff(p+Z*(rad*.53),rad*1.29,1.05,-75,fade*.21,seed,.55,true) is {} smoke)
                yield return smoke;
            if(i%2!=0||!detail)continue;
            var q=p+normal*(rad*(i%4==0?1.24:-1.3))+Z*(rad*.38);
            double size=Math.Min(.66,(q-eye).Length*.0027)*fade;
            V d=(right*dx+up*dy+up*(u*.6))*(size*3.2);
            var lateral=(right*dy-up*dx)*(size*.59);
            yield return new(new[]{q-d,q+lateral,q+d*.43,q-lateral},spark,FaceId:id);
        }
        // Impingement: light blooms at the contact and short flames lift off the surface.
        int points=0;
        foreach(var hit in jet.Contacts)
        {
            if(points++>=4)break;
            foreach(var part in Impact(hit,points))yield return part;
        }
        if(jet.Reach[0]<65000&&points==0)
            foreach(var part in Impact(jet.End(0),0))yield return part;
        IEnumerable<Patch> Impact(V hit,int key)
        {
            var gap=eye-hit;
            if(gap.Length<8)yield break;
            var point=hit+gap.Unit*1.8;
            double r=Math.Min(1,gap.Length*.005);
            if(Puff(point,r*33,1,86,.95,key,.54) is {} flash)yield return flash;
            for(int j=0;j<(detail?7:3);j++)
            {
                double u=Frac(time*1.98+j*.38+key*.43);
                var q=point+right*(r*((j%5)-2)*5.7)+Z*((u*35-4)*r);
                if(Puff(q,r*(19-7*u),1.82,135-u*100,1.65*(1-u*u),j,.93,true) is {} flame)
                    yield return flame;
                if(j%2==1)
                {
                    var w=right*(r*.54);var d=up*(r*(2.5-u))+w*Math.Sin(phase+j);
                    yield return new(new[]{q-d,q-w,q+d*2,q+w},spark,FaceId:id);
                }
            }
        }
    }
}
