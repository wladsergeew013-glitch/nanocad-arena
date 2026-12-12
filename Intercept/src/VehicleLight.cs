namespace CadDustLab;
internal static partial class WorldArt
{
    // One trace finds the receiving plane. The BSP cuts the contact patch to
    // terrain and cover. It shares the hull's draw group and goes underneath it.
    private static IEnumerable<Patch> VehicleLight(Scene scene,BaseView b,V v,V eye,CombatSnapshot game)
    {
        if(b.AirTime>0||(v-eye).Length>950)yield break;
        var front=new V(Math.Cos(b.Course),Math.Sin(b.Course),0);
        var side=Z.Cross(front);
        int id=b.East?-5010:-5011;
        V a=v+Z*6;
        double t=scene.Trace(a,a-Z*350,out V n);
        if(t<1&&n.Z>.72)
        {
            V floor=a-Z*(350*t)+n*.65;
            V r=(front-n*n.Dot(front)).Unit;
            V u=n.Cross(r);
            Patch Oval(V p,double l,double w,int color)
            {
                var outline=new V[12];
                for(int j=0;j<12;j++)
                {
                    double theta=j*Math.Tau/12;
                    outline[j]=p+r*(Math.Cos(theta)*l)+u*(Math.Sin(theta)*w);
                }
                return new(outline,color,FaceId:id);
            }
            double length=b.Unit==1?53:64,width=b.Unit==1?38:b.Unit==2?47:54;
            length*=Strongholds.Scale(b.Unit);width*=Strongholds.Scale(b.Unit);
            yield return Oval(floor,length,width,0x263646);
            yield return Oval(floor+n*.12,length*.86,width*.78,0x172637);
            if(b.East&&b.Unit==1&&(eye-v).Length<550)
            {
                double pulse=Math.Sin(game.Time*5);
                foreach(int k in new[]{-1,1})
                foreach(int j in new[]{-1,1})
                {
                    var p=floor+r*(k*18)+u*(j*24)+n*.3;
                    yield return Oval(p,16+pulse,9,0x174955);
                    yield return Oval(p+n*.1,10+pulse,5,0x218687);
                }
            }
        }
        if(!game.Drive.Active||b.East!=game.Economy.Home.East||game.Drive.Speed<20)yield break;
        double speed=Math.Min(1,game.Drive.Speed/410);
        foreach(int k in new[]{-1,1})
        {
            if(b.East&&b.Unit!=2)
            {
                var p=v+(b.Unit==1?front*(-49)+side*(k*23)+Z*(1+1.9*Math.Sin(game.Time*2.7)):
                    front*(-44)+side*(k*39)-Z*5)*Strongholds.Scale(b.Unit);
                var tail=p-front*((9+Math.Sin(game.Time*22+k)*3)*speed*3.1);
                yield return new(new[]{p+side*5,tail,p-side*5},0x18BEBA,FaceId:id);
                yield return new(new[]{p+Z*3,tail,p-Z*3},0xB8FFFF,FaceId:id);
            }
            if(b.Unit==3||b.East&&b.Unit==1)continue;
            for(int i=0;i<4;i++)
            {
                double age=(game.Time*2.2+i*.25+(k+1)*.07)%1;
                V q=v-front*(33+age*speed*86)+side*(k*(21+age*15))-Z*(19-age*14);
                double l=2+7*age;
                yield return new(new[]{q+side*l,q-front*(2*l)+Z*(l*.78),q-side*l,q-Z*l},i%2==0?0xA29B87:0x7C827E,FaceId:id);
            }
        }
    }
}
