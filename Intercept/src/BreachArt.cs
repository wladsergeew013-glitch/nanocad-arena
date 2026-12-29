namespace CadDustLab;

internal static partial class WorldArt
{
    internal const int BreachFace=-6150;
    private const int Rebar=0x33404A,Charcoal=0x283341,IceCap=0xDBE8F0,StripePaint=0xE2A261;

    // Pre-bake both elevations of a gap once per scene. Even at close range a
    // turn only selects a set of plates. Their world coordinates never change.
    internal sealed class InfillModel
    {
        internal readonly V Floor,Across,Normal;
        internal readonly double Width,Depth,Height;
        internal readonly int Number,Id;
        internal readonly Patch[][] Faces=new Patch[6][];
        internal InfillModel(ShelterWall site,int index)
        {
            Number=index;Id=BreachFace-index;
            V span=site.High-site.Low;
            Height=span.Z;
            Floor=(site.High+site.Low-Z*Height)*.5;
            Across=span.X>span.Y?new(1,0,0):new(0,1,0);
            Normal=Z.Cross(Across);
            Width=span.Dot(Across)*.5;Depth=Math.Min(span.X,span.Y)*.5;
            for(int i=0;i<Faces.Length;i++)Faces[i]=Cladding(i<3?-1:1,i%3);
        }
        private V At(int sign,double x,double z)=>Floor+Normal*((Depth+.12)*sign)
            +Across*Math.Clamp(x,-Width,Width)+Z*Math.Clamp(z,0,Height);

        private void Stroke(List<Patch> list,int sign,double x,double z,double u,double v,double fat,int color)
        {
            // Damage centred right on a corner must not leave inverted quads.
            x=Math.Clamp(x,-Width,Width);u=Math.Clamp(u,-Width,Width);
            z=Math.Clamp(z,0,Height);v=Math.Clamp(v,0,Height);
            double length=Math.Sqrt((x-u)*(x-u)+(z-v)*(z-v));
            if(length<.35)return;
            double a=fat*(z-v)/length,b=fat*(u-x)/length;
            list.Add(new(new[]{At(sign,x+a,z+b),At(sign,u+a*.32,v+b*.32),
                At(sign,u-a*.32,v-b*.32),At(sign,x-a,z-b)},color,FaceId:Id));
        }
        private Patch[] Cladding(int sign,int detail)
        {
            var list=new List<Patch>();
            V P(double x,double z)=>At(sign,x,z);
            void Plate(double x,double z,double r,double t,int c)=>
                list.Add(new(new[]{P(x,z),P(r,z),P(r,t),P(x,t)},c,FaceId:Id));
            void Cut(double x,double z,double u,double v,double fat,int c)=>Stroke(list,sign,x,z,u,v,fat,c);
            bool close=detail==2;
            V normal=Normal*sign;
            bool light=normal.Y<0||normal.X>0;
            int ice=light?0xB7CAD9:0x829AAB;
            int concrete=Winter.Color("masonry",normal,0x697786);
            int brick=Winter.Color("brick",normal,0x865F54);
            var noise=new Random(568+Number*197);
            // Grooves between salvaged blocks, chipped edges and frozen mortar.
            if(detail>0)
            {
                double row=Height/5;
                for(int j=0;j<5;j++)
                {
                    for(double x=-Width;x<Width;)
                    {
                        double right=Math.Min(Width,x+noise.Next(29,55));
                        if(right+15>Width)right=Width;
                        double z=j*row+.7,t=z+row-1.6;
                        int color=(noise.Next(8)==0?brick:concrete)+noise.Next(-8,12)*0x010101;
                        Plate(x+.55,z,right-.55,t,color);
                        double nick=noise.NextDouble();
                        if(close)
                        {
                            Cut(x+.8,t-.4,right-1,t-.4,1.3,ice);
                            if(nick<.32)
                            {
                                Cut(x+.6,z+3,x+3+nick*36,z+6+nick*14,1.4,Charcoal);
                                Cut(x+.6,z+1,x+6,z+.2,2.1,Charcoal);
                            }
                            else if(nick<.65)
                            {
                                Cut(right-6,t,right-14,t-9*nick,4,Charcoal);
                                Cut(right-7,t-2,right-7,t-2-9*nick,1.5,Charcoal);
                            }
                            else
                            {
                                var frost=x+2+(right-x)*.12;
                                Cut(frost,t-.6,frost+10,t-.5,1.7,IceCap);
                                Cut(frost+2,t,frost+1,t-6*nick,1.4,ice);
                            }
                        }
                        x=right;
                    }
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                double x=side*Width*.77;
                Plate(x-4,0,x+5,Height,Rebar);
                if(close)
                {
                    Plate(x-3,0,x,Height,0x79625A);
                    for(int k=0;k<4;k++)Plate(x-1,12+23*k,x+2,15+23*k,Charcoal);
                }
            }

            // The ochre stripes are visible from either side and on the map.
            Plate(-40,38,40,68,Charcoal);
            Plate(-39,40,39,67,0x3A414A);
            for(int i=-2;i<=1;i++)
            {
                double x=16*i-3;
                list.Add(new(new[]{P(x,42),P(x+8,42),P(x+24,65),P(x+16,65)},StripePaint,FaceId:Id));
            }
            Cut(-40,68,40,68,2.4,IceCap);
            if(close)
            {
                for(int i=0;i<8;i++)
                {
                    double x=-36+i*9+noise.Next(4);
                    Cut(x,67,x+1,60-noise.Next(8),noise.NextDouble()*1.7+.6,ice);
                    double z=noise.Next(45,60);
                    Cut(x,z,x+noise.Next(3,10),z+1,1.1,Rebar);
                }
                for(double x=-Width+4;x<Width;x+=noise.Next(6,23))
                    Cut(x,Height,x+.6,Height-noise.Next(4,23),1+noise.NextDouble()*2.2,ice);
                Cut(-Width,Height-1,Width,Height-1,2.9,IceCap);
            }
            if(detail>0)
            {
                // A thin dark foot and ragged wind-packed snow against it.
                var l=P(-Width,.24);var r=P(Width,.24);
                list.Add(new(new[]{l,r,r+normal*12,l+normal*9},0x9EAFBF,FaceId:Id));
                double from=noise.Next(4,11);
                for(double x=-Width;x<Width;)
                {
                    double next=Math.Min(Width,x+noise.Next(14,39));
                    double to=noise.Next(1,11);
                    list.Add(new(new[]{P(x,.4)+normal*from,P(next,.4)+normal*to,
                        P(next,to),P(x,from)},ice,FaceId:Id));
                    Cut(x,from,next,to,1.1,IceCap);
                    x=next;from=to;
                }
            }
            return list.ToArray();
        }

        internal IEnumerable<Patch> Damage(BreachView state,int sign,double age,bool close)
        {
            var list=new List<Patch>();
            double loss=1-state.Hull/(double)BreachView.Strength;
            double x0=(state.Impact-Floor).Dot(Across),z0=state.Impact.Z-Floor.Z;
            for(int i=0;i<5+loss*7;i++)
            {
                double angle=Number+i*2.39,scale=(17+loss*53)*(1-i%4*.11);
                double x=x0+Math.Cos(angle)*scale,z=z0+Math.Sin(angle)*scale;
                double m=x*.55+x0*.45+4*Math.Sin(i),n=z*.55+z0*.45+5*Math.Cos(i);
                Stroke(list,sign,x0,z0,m,n,3+loss*3.4,0x202933);
                Stroke(list,sign,m,n,x,z,1.2+loss,Charcoal);
                if(close)Stroke(list,sign,m,n+1.4,x,z+1,.65,0xB4C7D8);
            }
            Stroke(list,sign,x0-6,z0+4,x0+13,z0-5,8,age<.09?0xFFCE8D:Charcoal);
            return list;
        }
    }

    private static IEnumerable<Patch> Infill(V eye,PlumeView plume,InfillModel panel,BreachView state,double time)
    {
        V floor=panel.Floor,along=panel.Across,normal=panel.Normal;
        V center=floor+Z*(panel.Height*.5);
        double width=panel.Width,depth=panel.Depth;
        double size=plume.Focal*width*2/Math.Max(1,(eye-center).Length);
        double age=Math.Max(0,time-state.Changed);
        var mesh=new Mesh(eye,panel.Id,pivot:center){VapourView=plume,VapourAge=age};
        if(state.Hull>0)
        {
            mesh.Part(floor,floor+Z*panel.Height,along,width,depth,0x2F3A48);
            foreach(var p in mesh.Sorted())yield return p;
            double towards=(eye-floor).Dot(normal);
            if(Math.Abs(towards)<=depth||size<12)yield break;
            int sign=Math.Sign(towards),detail=size>165?2:size>54?1:0;
            foreach(var p in panel.Faces[(sign<0?0:3)+detail])yield return p;
            if(state.Hull<BreachView.Strength)
                foreach(var p in panel.Damage(state,sign,age,detail==2))yield return p;
            yield break;
        }

        // Every chunk starts in the wall and receives a kick away from the hit.
        // Integrate flight and one small bounce from absolute time, so returning
        // to an old breach never replays the collapse or revives a collider.
        double side=(state.Impact-floor).Dot(normal)>0?1:-1;
        double impact=(state.Impact-floor).Dot(along);
        for(int i=0;i<27;i++)
        {
            if(age>1.3&&size<70&&i%3!=0)continue;
            int seed=(i*67+panel.Number*53)%103;
            double x=(i%7-3)*width*.267+(seed%13-6);
            double h=11+i/7*24+seed%14;
            double thickness=3+seed%6,half=5+seed%9;
            const double gravity=475;
            double speed=Math.Min(25+(seed*13)%86,Math.Sqrt(2*gravity*Math.Max(0,panel.Height-h-12)));
            double landing=Math.Sqrt(speed*speed+2*gravity*h);
            double fall=(speed+landing)/gravity,bounce=landing*.17;
            double t=Math.Min(age,fall),after=Math.Clamp(age-fall,0,2*bounce/gravity);
            double height=age<fall?h+speed*t-.5*gravity*t*t:bounce*after-.5*gravity*after*after;
            double spin=(6+seed%13)*(t+.4*after)*(i%2==0?1:-1);
            V edge=along*Math.Cos(spin)+normal*Math.Sin(spin);
            double tip=spin*.72*Math.Clamp(height*.15,0,1);
            V up=Z*Math.Cos(tip)+edge.Cross(Z)*Math.Sin(tip);
            double d=t+.34*after;
            double spread=Math.Clamp((x-impact)*.36+(seed%17-8)*3,-38,38);
            double offset=Math.Clamp(x+d*spread,-width+half,width-half);
            double outward=(i%3==0?side:-side)*(18+seed*.72)*d;
            V pos=floor+along*offset+normal*outward+Z*(height+.36);
            int paint=i%6==2?0x78524B:i%4==0?0x818B93:i%2==0?0x4B5A68:0x687988;
            if(size>110&&height<2)
            {
                V s=pos-Z*(height+.15)+new V(-1.6,1.2,0);
                V a=edge*(half*1.16),b=Z.Cross(edge)*(5+seed%6);
                mesh.Quad(s-a-b,s+a-b,s+a+b,s-a+b,0x899DB2);
            }
            mesh.Part(pos,pos+up*thickness,edge,half,4+seed%6,paint,.72);
            if(i%3==0)mesh.Part(pos+up*thickness,pos+up*(thickness+1.6),edge,half*.74,4,IceCap,.73);
            if(i==8||i==11||i==17)mesh.Part(pos+up*thickness,pos+up*(thickness+1.4),edge,half*.72,3,StripePaint);
            if(size>60&&age<1.17&&i%4==0)
            {
                double puff=age-fall*.47;
                if(puff>0&&puff<.72)
                {
                    var drift=floor+along*offset+normal*outward+Z*(12+puff*22);
                    mesh.Haze(drift,plume.Right,plume.Up,12+27*puff,0xC4D3E5,
                        Math.Sin(Math.PI*puff/.72)*98,seed);
                }
            }
        }
        if(size>74)
            for(int sign=-1;sign<=1;sign+=2)
            {
                var foot=floor+along*((width-6)*sign);
                mesh.Part(foot,foot+Z*18,along,4,depth*.7,Rebar,.8);
                mesh.Part(foot+Z*17,foot+Z*24+normal*11,along,2.4,2,0x855A49);
            }
        foreach(var p in mesh.Sorted())yield return p;
    }
}
