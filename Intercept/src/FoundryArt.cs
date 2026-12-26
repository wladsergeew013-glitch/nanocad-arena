namespace CadDustLab;
internal static partial class WorldArt
{
    // One cached side profile for store cards, the near model and world pickups.
    private static readonly Dictionary<string,ScreenPolygon[]> profiles=Combat.Catalog.ToDictionary(w=>w.Id,w=>
    {
        var list=new List<ScreenPolygon>();KitArt.Model(list,w,0,0,1);
        return list.ToArray();
    });

    internal static IEnumerable<Patch> Loot(DropView drop,V eye)
    {
        var a=profiles[drop.Weapon];int id=-10000-drop.Id;
        var axis=new V(Math.Sin(drop.Heading),Math.Cos(drop.Heading),0);
        var side=new V(axis.Y,-axis.X,0);
        var origin=drop.Position+Z*.85;
        double scale=Combat.Kits[drop.Weapon].Category==1?.24:.225;
        if((origin-eye).Length>360)
        {
            var low=new Mesh(eye,id);
            low.Part(origin-axis*10,origin+axis*16,side,2.4,1.3,Combat.Kits[drop.Weapon].Color,.5);
            low.Part(origin-axis*6,origin-axis*8+side*7,axis,2,1.4,0x394E60);
            foreach(var p in low.Sorted())yield return p;yield break;
        }
        foreach(var layer in a)
        {
            var poly=new V[layer.Points.Length];
            for(int i=0;i<poly.Length;i++)poly[i]=origin+axis*(layer.Points[i].X*scale)+side*(layer.Points[i].Y*scale)+Z*2.35;
            for(int j=0;j<poly.Length;j++)
            {
                V p=poly[j],q=poly[(j+1)%poly.Length];
                if((q-p).Length<5)continue;
                yield return new(new[]{p-Z*2.3,q-Z*2.3,q,p},0x243546,FaceId:id);
            }
            yield return new(poly,layer.Color,FaceId:id);
        }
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
    private static IEnumerable<Patch> Wreckage(Scene scene,BaseView b,V eye,V at,ScrapHull? salvage=null)
    {
        var m=new Mesh(eye,salvage is {} h?-19700-h.Key:-5375);
        var t=b.Age;
        double fall=salvage is {} lost?lost.Value>0?Math.Clamp((at.Z-lost.Point.Z+64.03)/345,0,.999):1:scene.Trace(at,at-Z*345);
        var floor=salvage is {} wreck?wreck.Point-Z*62.03:at-Z*(345*fall)+Z*2;
        var x=new V(Math.Cos(b.LostCourse),Math.Sin(b.LostCourse),0);
        var y=Z.Cross(x);
        bool close=(eye-at).Length<900;
        if(t<1.6)
        {
            // A ring of separate lobes replaces the single overlapping fireball.
            // Darker, taller smoke stays visible behind the short-lived hot core.
            for(int i=0;i<(close?12:7);i++)
            {
                double angle=2.4*i;
                var d=new V(Math.Cos(angle),Math.Sin(angle),0);
                double age=t-i*.019;
                if(age<0||age>1.3)continue;
                double r=(8+(i%3)*3+21*Math.Sin(Math.Sqrt(age/1.3)*Math.PI));
                var p=at+d*(Math.Sqrt(age)*(51+19*(i%3)))+Z*(age*(55+33*(i%4))-13);
                int tone=age>.56||i%4==0?i%2==0?0x343B4B:0x54586B:i%3==0?0xFF5C1F:0xFF9526;
                m.Round(p-Z*(r*.54),p+Z*(r*.32),d,r*.82,r*.87,tone,1.08);
                m.Round(p+Z*(r*.32),p+Z*r+d*4,d,r*.91,r*.95,tone,.31);
            }
            if(t<.74)
            {
                double pulse=Math.Sin(Math.PI*Math.Sqrt(t/.75));
                var center=at+Z*(7+t*52);
                var light=center+Z*(pulse*26);
                m.Round(center-Z*(28*pulse),light,x,41*pulse,42*pulse,0xFFCC32,.68);
                m.Round(light,light+Z*(33*pulse),x,29*pulse,28*pulse,0xFFFF98,.37);
                for(int i=0;i<(close?22:9);i++)
                {
                    double angle=i*2.4;
                    var d=new V(Math.Cos(angle),Math.Sin(angle),0);
                    var ray=d*(70+i*21%128)+Z*(55+i*77%200);
                    var p=at+ray*Math.Sqrt(t)-Z*(t*t*185);
                    var tail=p-ray.Unit*(8+13*(i%4));
                    m.Part(tail,p,Z.Cross(d),2.1,2.1,i%3==0?0xFFF9AB:0xFFAF42,.17);
                    m.Part(p,p+Z*3,d,1.8,2,0xFFFFEB);
                }
                if(close&&at.Z-floor.Z<88)
                {
                    var r=23+185*t;
                    for(int i=0;i<24;i++)
                    {
                        V Edge(int n)=>floor+new V(Math.Cos(n*Math.PI/12),Math.Sin(n*Math.PI/12),0)*r;
                        m.Part(Edge(i),Edge(i+1),Z,1,6*pulse,t<.41?0xFFBB55:0x81533B);
                    }
                }
            }
        }
        // A collapsed armoured shell is still recognisable once the smoke clears.
        if(t>Math.Max(.28,Math.Sqrt(fall)*.85)&&fall<1)
        {
            m.Round(floor-Z,floor+Z,x,74,54,0x1C2731);
            m.Part(floor-x*44+Z*11,floor+x*47+Z*7,y,31,9,0x273440,.71);
            m.Part(floor-x*18+Z*25,floor+x*26+Z*20,y,21,13,0x425265,.57);
            for(int k=-1;k<=1;k+=2)
            {
                if(b.LostUnit==3)
                {
                    m.Part(floor+y*(k*14)+Z*16,floor+y*(k*87)-x*34+Z*9,x,25,6,0x3D535D,.22);
                    m.Part(floor-x*30+Z*21,floor-x*57+y*(18*k)+Z*44,y,4,11,0x324351,.5);
                }
                else if(b.East&&b.LostUnit==1)
                    m.Part(floor-x*39+y*(k*36)+Z*17,floor+x*83+y*(k*38)+Z*5,y,13,13,0x344653,.2);
            }
            for(int i=-1;i<=1;i++)
            {
                var axle=floor+x*(i*23)-y*27+Z*12;
                if(b.LostUnit!=3&&!b.East&&(b.LostUnit!=1||i!=0))
                {
                    m.Round(axle,axle-y*9,x,11,11,0x17212C,.9);
                    m.Round(axle-y*9,axle-y*11,x,5,5,0x526174);
                }
                if(b.East&&b.LostUnit==2)
                    foreach(int k in new[]{-1,1})
                    {
                        var joint=floor+x*(i*32)+y*(k*45)+Z*(i==1?34:17);
                        m.Part(floor+Z*12,joint,Z,9,7,0x354A59);
                        m.Part(joint,joint+y*(k*29)-Z*(i==1?30:14)+x*12,x,8,7,0x202633,.4);
                    }
                if(t<5)
                {
                    var ember=axle+y*15+Z*14;
                    m.Part(ember,ember+x*4+Z*(15+10*Math.Sin(8*t+i*13)),x,6,6,0xFF6D24,.05);
                }
            }
        }
        for(int i=0;i<((eye-at).Length<850?14:6);i++)
        {
            var d=new V(Math.Cos(i*2.4),Math.Sin(i*2.4),0);
            var u=Z.Cross(d);
            double distance=26+(i*29%92);
            double a=Math.Min(1,t/(.74+.05*i));
            var p=at+(floor-at)*a+d*(distance*a)+Z*(a*(1-a)*(241+i*19));
            var axis=d*Math.Cos(a*9+i)+Z*Math.Sin(a*9+i);
            m.Part(p-axis*12+Z*9,p+axis*8+Z*9,u,7+i%9,4,i%3==0?0x4B5968:0x242E39,.46);
            if(i%3==0&&t<5)m.Part(p+Z*10,p+Z*(19+Math.Sin(t*14)*4),u,3,3,0xFF7033,.14);
        }
        if(t>1&&t<6)
            for(int i=0;i<5;i++)
            {
                var a=(t*.42+i*.2)%1;
                var p=floor+new V(a*51+14*Math.Sin(i),14*Math.Cos(i),26+a*120);
                m.Round(p,p+Z*22+x*7,y,12+13*a,9+12*a,i%2==0?0x373B45:0x49525E,.66);
            }
        return m.Sorted();
    }
}
