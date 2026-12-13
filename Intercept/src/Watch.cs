namespace CadDustLab;

public sealed partial class Combat
{
    // One observation position per real bay of the White Quarter mesh.
    // The pair of long walls face -Y and +Y. Never infer openings from wall colour.
    internal readonly record struct WindowSeat(int Id,V Eye,double Yaw);
    private WindowSeat Window(int id)=>SeatAt(scene.Rooms[id/4],id);
    internal static WindowSeat SeatAt(Winter.Room room,int id)
    {
        bool north=(id&2)!=0;
        return new(id,new V(room.X+((id&1)==0?124:324),north?room.Top-67:room.Y+67,64.03),north?0:Math.PI);
    }
    private WindowSeat? WindowNear(V p,int rank)
    {
        for(int i=0;i<scene.Rooms.Length;i++)
        {
            var r=scene.Rooms[i];
            if(p.X<r.X||p.X>r.Right||p.Y<r.Y||p.Y>r.Top)continue;
            // Put a second defender at the same facade, then cover the rear.
            int first=(p.X>(r.X+r.Right)/2?1:0)+(p.Y>(r.Y+r.Top)/2?2:0);
            if(rank<4)return Window(i*4+(first^rank));
            break;
        }
        return null;
    }
    private V? GuardHouse(Bot b)
    {
        if(scene.Rooms.Length==0||b.Role is not (1 or 2))return null;
        int gate=Strongholds.Gate(b.IsCt),side=b.IsCt?-1:1;
        var front=sectors[gate];
        if(b.Role==1)
        {
            // Recover our approach before taking a post. A disputed site needs bodies.
            if(front.Owner!=side||front.Contested||front.Lift*side<.99)return front.Center;
            if(BaseFor(b.IsCt).AlertUntil>Time)return Strongholds.Approach(b.IsCt);
        }
        else
        {
            // Occasionally cover an outer sector. Leave scouts available for the others.
            if(Strongholds.Open(sectors,!b.IsCt)||(Time+b.Id*7)%41>=10)return null;
            bool north=b.Eye.Y>672;
            front=sectors[north?2:1];
            if(front.Owner!=side||front.Contested||(front.Center-b.Eye).Length>605)return null;
        }
        double best=510;
        WindowSeat? choice=null;
        for(int i=0;i<scene.Rooms.Length*4;i++)
        {
            var window=Window(i);
            var d=front.Center-window.Eye;
            if(d.Length>=best||d.Y*Math.Cos(window.Yaw)<=0)continue;
            // A corner window can face the edge of the capture zone while its
            // central flag is behind the side wall.
            V edge=front.Center+new V(-Math.Sign(d.X)*118,Math.Sign(d.Y)*118,0);
            if(scene.Trace(window.Eye,front.Center)<.999&&scene.Trace(window.Eye,edge)<.999)continue;
            bool occupied=false;
            foreach(var other in Bots)
                if(other!=b&&other.IsCt==b.IsCt&&other.Alive&&other.Watch==i){occupied=true;break;}
            if(occupied)continue;
            choice=window;best=d.Length;
        }
        if(choice is not {} spot)return null;
        b.Watch=spot.Id;
        return spot.Eye;
    }
    private bool Posted(Bot b)=>b.Watch>=0&&(b.Eye-b.Goal).Length<26;
}
