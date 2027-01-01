namespace CadDustLab;

public sealed partial class Combat
{
    // A rally is a command to the current group, not a standing order for
    // every future occupant of those army slots. A revival keeps membership.
    private Formation rallyUnits;
    private V? RallyFor(Bot b)=>rally.HasValue&&!b.Enemy&&rallyUnits.Contains(b.Id)?rally:null;
    private void SetRally(V? point,bool hold,IEnumerable<Bot> group)
    {
        rally=point;holdRally=point.HasValue&&hold;rallyUnits=0;
        if(point==null)return;
        foreach(var b in group)
            if(!b.Enemy&&(b.Alive||b.Pilot)&&b.Priority==null&&b.Project?.Directed!=true&&b!=seat)
                rallyUnits|=Bit(b);
    }

    private int focusSector=-1,attackSector=-1;
    private double chooseAssaultAt;
    private Formation assaultGroup;
    private bool FocusAt(V point)
    {
        foreach(var s in sectors)
        {
            if((point-mapView.Plot(s.Center)).Length>17)continue;
            FocusSite(s.Id);
            return true;
        }
        return false;
    }

    // A locked site may still be inspected or made the priority. It must
    // never replace a valid drop, nor should an order move the spawn.
    private void FocusSite(int id)
    {
        focusSector=id;
        noticeUntil=0;
        if(!Dead||direct||!Sector.IncomePoint(id))return;
        refusedDrop=Side<0||!SafeSector(id,false)||FreeExit(sectors[id].Center)==null;
        if(!refusedDrop){deployIndex=Sector.SpawnKey(id);RevealDeployment();return;}
        deployRequested=false;
        if(Side>0)Show("Высадка здесь закрыта. Место высадки сохранено.","Site unavailable. Previous spawn kept.");
    }

    private void TogglePriority()
    {
        string L(string a,string b)=>Language.Pick(a,b);
        int target=focusSector>=0?focusSector:attackSector;
        if(target<0){Show("Сначала выберите флаг на карте","Choose a flag first");return;}
        if(sectors[target].Owner==Side&&target!=attackSector)
        {Show("Точка уже наша","You control this point");return;}
        attackSector=attackSector==target?-1:target;
        if(attackSector>=0)SetRally(null,false,Squad());
        DistributeAssault(true);
        var note=attackSector<0?L("Приоритет снят","Priority cleared"):
            L("Приоритет атаки    ","Attack priority    ")+sectors[attackSector].Name;
        Show(note,note);Cue(Sound.Order);
        JournalEvent(note);
    }
    private bool CanReinforce(Bot b)=>!b.Enemy&&b.Alive&&b!=seat&&!b.FallingBack&&b.Project==null&&b.Id!=builder&&
        b.Role!=1&&b.Priority==null&&b.Helping<0&&!EnRoute(b)&&!Posted(b);
    private bool Assaulting(Bot b)=>attackSector>=0&&assaultGroup.Contains(b.Id)&&CanReinforce(b);
    private void DistributeAssault(bool changed=false)
    {
        if(attackSector>=0&&sectors[attackSector].Owner==Side)
        {
            attackSector=-1;
            changed=true;
        }
        if(!changed&&(attackSector<0||Time<chooseAssaultAt))return;
        chooseAssaultAt=Time+2.5;
        var before=assaultGroup;
        assaultGroup=0;
        if(attackSector>=0)
        {
            // Reserve other approaches. A small assault group stays together
            // while casualties are replaced from the nearest free soldiers.
            V objective=sectors[attackSector].Center;
            int active=Squad().Count(b=>b.Alive);
            int cap=Math.Clamp((active+2)/3,1,16);
            double Distance(Bot b)=>Across(objective,b.Eye)+(b.Role==3?520:0)-
                (!changed&&before.Contains(b.Id)?490:0);
            foreach(var b in Squad().Where(CanReinforce).OrderBy(Distance).Take(cap))assaultGroup|=Bit(b);
        }
        foreach(var b in Squad())
        {
            bool was=before.Contains(b.Id),now=assaultGroup.Contains(b.Id);
            if(!CanReinforce(b)||!was&&!now||!changed&&was==now)continue;
            b.Claim=b.Watch=b.Covering=b.ApproachSite=-1;
            b.DecideAt=0;b.RepathAt=0;b.Path.Clear();b.Waypoint=0;
        }
    }

    private void EndPersonalOrder(Bot b)
    {
        if(rallyUnits.Contains(b.Id))
        {
            rallyUnits&=~Bit(b);
            if(rallyUnits==0){rally=null;holdRally=false;}
        }
        assaultGroup&=~Bit(b);
        ClearTasks(b);b.Path.Clear();b.Avoid.Clear();b.Waypoint=0;b.Goal=b.Eye;
        b.Claim=b.Covering=b.ApproachSite=-1;b.DecideAt=b.RepathAt=0;
    }
}

internal static partial class CommandScreen
{
    internal static bool PriorityButton(V p)=>p.X>=-244&&p.X<=-4&&p.Y>=-290&&p.Y<=-251;
    private static void MarkPriority(CombatSnapshot g,List<ScreenPolygon> list)
    {
        var f=g.Field;
        foreach(var s in g.Sectors)
        {
            if(s.Id!=f.Priority&&s.Id!=f.Focus)continue;
            var mark=f.View.Plot(s.Center);
            bool active=s.Id==f.Priority;
            int c=active?gold:ink;
            double offset=active?21+2*Math.Sin(g.Time*5):18;
            for(int i=0;i<4;i++)
            {
                int dx=(i&1)==0?-1:1,dy=i<2?1:-1;
                double x=mark.X+offset*dx,y=mark.Y+offset*dy;
                PortHud.Box(list,x-(dx>0?10:1),y-1,11,3,c);
                PortHud.Box(list,x-1,y-(dy>0?10:1),3,11,c);
            }
            if(active)list.Add(new(new[]{mark+new V(-7,32,0),mark+new V(7,32,0),mark+new V(0,23,0)},gold));
        }
    }
    private static void PriorityAction(CombatSnapshot g,List<ScreenPolygon> list,List<ScreenLabel> labels)
    {
        string L(string a,string b)=>g.Language.Pick(a,b);
        var f=g.Field;
        int target=f.Focus>=0?f.Focus:f.Priority;
        bool selected=target>=0&&f.Priority==target;
        bool usable=target>=0&&g.Sectors[target].Owner!=(g.Economy.Home.East?-1:1);
        string name=target<0?"":"  "+g.Sectors[target].Name;
        string action=selected?L("Снять приоритет","Clear priority"):usable?L("Приоритет атаки","Attack priority"):
            target>=0?L("Своя точка","Held"):L("Приоритет атаки","Attack priority");
        PortHud.Box(list,-244,-290,240,39,usable?PriorityButton(g.Front.Pointer)?ink:gold:raised);
        labels.Add(new(new(-228,-277,90),action+name,16,usable?bg:soft));
    }
}
