namespace CadDustLab;
public sealed partial class Combat
{
    // One commander per vehicle. The player, an explicit objective and a pending
    // exchange each outrank the faction's automatic assignment.
    private void AssignVehicle(Base b,int side,Bot pilot)
    {
        if(b.Returning||pilot.Priority!=null||Allied(b)&&rally!=null||Time<b.Consider)return;
        b.Consider=Time+.85+.08*(pilot.Id%4);
        bool east=side<0;
        var back=sectors[Strongholds.Gate(east)];
        var forward=sectors[Strongholds.Gate(!east)];
        bool open=Strongholds.Open(sectors,!east);
        bool urgent=back.Owner==-side||back.Capturing==-side;
        int goal;
        if(open)goal=4;
        else if(urgent&&!(b.Unit!=3&&forward.Contains(b.Position)&&forward.Capturing==side))goal=back.Id;
        else if(back.Contested&&Across(b.Position,back.Center)<820)goal=back.Id;
        else if(b.Unit!=3&&back.Owner==0&&Across(b.Position,back.Center)<1040&&!back.Contested)goal=back.Id;
        else
        {
            goal=forward.Id;
            // Keep a light chassis near a friendly capture on its way out.
            // Aircraft cannot claim a sector and leave it when their squad leaves.
            if(b.Unit!=2)
            {
                double best=2000;
                foreach(var post in sectors)
                {
                    if(post.Id!=1&&post.Id!=2||post.Owner==side&&!post.Contested)continue;
                    bool ally=false;
                    foreach(var unit in Bots)
                        if(unit.Alive&&unit.IsCt==east&&Across(unit.Eye,post.Center)<355){ally=true;break;}
                    if(!ally&&!Dead&&!Driving&&Allied(b))ally=Across(lastEye,post.Center)<355;
                    if(!ally)continue;
                    double near=Across(b.Position,post.Center);
                    if(near>=best||near>1550||near>Across(b.Position,forward.Center)+300)continue;
                    best=near;goal=post.Id;
                }
            }
        }
        // Avoid alternating between two neighbouring calls on every update.
        if(b.Assignment==goal)
        {
            if(AtStop(b)||Across(b.Position,b.LastPlace)>40)
            {b.LastAdvance=Time;b.LastPlace=b.Position;return;}
            if(Time-b.LastAdvance<4)return;
            // Shift the approach instead of retrying an obstructed corner forever.
            V offset=goal==4?new(0,side*90,0):new(side*74,side*55,0);
            var anchor=goal==4?Strongholds.Approach(!east):sectors[goal].Center;
            var alternate=Across(b.Destination,anchor)<30?anchor+offset:anchor;
            b.SetTrip(alternate);
            b.Assignment=goal;b.LastAdvance=Time;b.LastPlace=b.Position;
            pilot.Goal=alternate;
            return;
        }
        if(Time<b.CommitUntil&&goal!=4&&b.Assignment!=4&&!urgent&&b.Assignment>=0&&
           (sectors[b.Assignment].Owner!=side||sectors[b.Assignment].Contested))return;
        V target=goal==4?Strongholds.Approach(!east):
            sectors[goal].Center;
        b.SetTrip(target);
        b.Assignment=goal;b.CommitUntil=Time+5;b.LastAdvance=Time;b.LastPlace=b.Position;
        pilot.Goal=target;
    }
}
