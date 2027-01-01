namespace CadDustLab;
internal static partial class WorldArt
{
    internal static Frame GripReview(TextWriter report,bool isolate=false)
    {
        var f=new Frame(new(),default,0,0);
        PortHud.Box(f.Polygons,-800,-450,1600,900,0x0C1928);
        V along=new(0,1,0),right=new(1,0,0);
        var g=Yoke.Hold(default,along,right);
        if(!isolate)
        for(int s=-1;s<=1;s+=2)
        {
            var a=Yoke.Hold(default,along,right,s);
            void Check(bool test,string text)
            {
                if(!test)throw new InvalidOperationException("Grip / "+text);
                report.WriteLine($"Hold {s} / {text}");
            }
            Check((a.ThumbAt(2)-a.Center).X*s<0,"thumb on inside of each hand");
            Check((a.ThumbAt(4)-a.Center).Z<0&&(a.ThumbAt(4)-a.Center).Y<0,"thumb opposes curl");
            for(int j=0;j<4;j++)for(int t=0;t<=18;t++)
            {
                V q=a.ThumbAt(j)+(a.ThumbAt(j+1)-a.ThumbAt(j))*(t/18d)-a.Center;
                if(q.Y*q.Y+q.Z*q.Z<5.34)throw new InvalidOperationException("thumb intersects pin");
            }
            Check((a.JointAt(0,2)-a.Center).X*s<0&&(a.JointAt(3,2)-a.Center).X*s>0,"index inboard, little finger outboard");
            Check(Math.Abs((a.Wrist-a.Center).X)<.3&&a.Wrist.Y<a.Center.Y,"wrist follows forearm");
            for(int j=0;j<4;j++)
            {
                Check(a.JointAt(j,2).Y>a.Center.Y&&a.JointAt(j,5).Y<a.Center.Y&&
                    a.JointAt(j,5).Z<a.Center.Z,"curl under pin "+j);
                double dist=double.MaxValue;
                for(int l=0;l<5;l++)
                for(int t=0;t<=18;t++)
                {
                    var q=a.JointAt(j,l)+(a.JointAt(j,l+1)-a.JointAt(j,l))*(t/18d)-a.Center;
                    dist=Math.Min(dist,Math.Sqrt(q.Y*q.Y+q.Z*q.Z));
                }
                Check(dist>1.92&&dist<2.61,"grip clearance "+j);
            }
        }
        f.Labels.Add(new(new V(-761,390,90),"ДОМИНИОН",26,0xFF9953));
        f.Labels.Add(new(new V(-517,390,90),isolate?"ПРАВАЯ КИСТЬ    /    ПОПЕРЕЧНАЯ ОСЬ ХВАТА":"CYCLONE 120    /    ПРАВАЯ КИСТЬ",26,0xDAEAEE));
        for(int j=0;j<3;j++)
        {
            V eye=isolate?(j==0?new V(-1,.11,-.26):j==1?new V(.06,.27,-1):new V(-.38,1,-.46)).Unit:
                (j==0?new V(.83,1,.48):j==1?new V(.01,.24,1):new V(-1,.58,-.16)).Unit;
            V horizontal=Z.Cross(eye).Unit,vertical=eye.Cross(horizontal);
            var mesh=new Mesh(g.Center+eye*116,-6179){Gear=true};
            if(isolate)
            {
                mesh.Round(g.At(-7.3,0,0),g.At(7.3,0,0),along,1.27,1.27,0xF9B254,1,true);
                PowerGlove(mesh,g,true);
            }
            else
            {
            var plan=WeaponMesh.Get(WeaponMesh.Resolve("cyclone"),0);
            FitWeapon(mesh,plan,default,along,right,default,2,false,powered:true);
            Ram(mesh,g.Wrist+new V(-.71,-18,1.35),g.Wrist,right,Z,0xCC532D);
            ArmMount(mesh,plan,default,along,right,true);
            }
            double off=(j-1)*522;
            PortHud.Box(f.Polygons,off-248,-306,496,654,0xBCC9CC);
            V anchor=g.Center-along*2.85+Z*(isolate?.68:-.74);
            V Project(V q)=>new V((q-anchor).Dot(horizontal),(q-anchor).Dot(vertical),0)*(isolate?29.4:j==1?27:23);
            foreach(var p in mesh.Sorted(true))
            {
                var row=Array.ConvertAll(p.Points,Project);
                row=Clip(row,q=>q.X+248);row=Clip(row,q=>248-q.X);
                row=Clip(row,q=>q.Y+306);row=Clip(row,q=>348-q.Y);
                if(row.Length>=3)f.Polygons.Add(new(Array.ConvertAll(row,q=>q+new V(off,0,0)),p.Color){Finish=p.Finish});
            }
            f.Labels.Add(new(new V(off-223,-378,90),isolate?(j==0?"БОЛЬШОЙ ПАЛЕЦ":j==1?"СНИЗУ":"СПЕРЕДИ"):j==0?"СНАРУЖИ":j==1?"СВЕРХУ":"ИЗНУТРИ",26,0xFFF9E6));
        }
        return f;
    }
}
