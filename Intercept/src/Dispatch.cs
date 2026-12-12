namespace CadDustLab;

public readonly record struct SquadMember(int Id,V Eye,V Target,int Job,bool Alive,bool Manual,bool Hold,bool Pilot,int Template,int Rank,int Budget,string Gear);

public sealed partial class Combat
{
    private bool direct,holdRally;
    private int selection;
    private IEnumerable<Bot> Squad()=>Bots.Where(b=>!b.Enemy&&!b.Taken&&b!=seat).Take(9);
    private SquadMember[] Roster()=>!MapOpen||!direct?Array.Empty<SquadMember>():
        Squad().Select(b=>new SquadMember(b.Id,b.Eye,b.Goal,b.Role,b.Alive,b.Priority.HasValue,
           b.Priority.HasValue?b.Defend:rally!=null?holdRally:b.Role==1,b.Pilot,b.Template,b.Rank,b.Wallet,Kits[b.WeaponId].Name)).ToArray();

    private double pingUntil;
    private V pingPoint;
    private void Ping(){pingUntil=Time+7;pingPoint=cursor;Cue(Sound.Order);}
    private void DispatchKey(int key)
    {
        if(key==27){direct=false;return;}
        if(key=='C'){CloseMenu();return;}
        if(key>='0'&&key<='9')
        {
            if(key=='0')selection=0;
            else if(Squad().ElementAtOrDefault(key-'1') is {} member)selection=member.Id;
            return;
        }
        if(key=='P'){Ping();return;}
        if(key is 'V' or 'G')
        {
            var member=Squad().FirstOrDefault(b=>b.Id==selection);
            if(member==null){Show("Сначала выберите бойца","Select a unit first");return;}
            if(key=='G')Template(member);else ToggleDriver(member);
            return;
        }
        if(key!='B'&&key!='E'&&key!='X')return;
        V? goal=key=='X'?null:scene.Navigation.Nearest(cursor).Closest(cursor);
        if(goal.HasValue)
        {
            foreach(var s in sectors)if(s.Contains(cursor)){goal=s.Center;break;}
        }
        var pick=Squad().FirstOrDefault(b=>b.Id==selection);
        if(selection!=0&&pick==null){selection=0;return;}
        if(pick!=null){pick.Priority=goal;pick.Defend=key=='B';}
        else {rally=goal;holdRally=key=='B';}
        foreach(var b in Squad())
        {
            if(pick!=null&&b!=pick||pick==null&&b.Priority.HasValue)continue;
            if(b==approaching)continue;
            if(b.Pilot){DriveOrder(b,goal);continue;}
            b.Claim=-1;b.DecideAt=0;Decide(b);
        }
        if(goal.HasValue)Ping();
        Cue(Sound.Order);
        Show(key=='X'?"Приказ снят":key=='B'?"Держать позицию":"Атаковать метку",
             key=='X'?"Order cleared":key=='B'?"Hold position":"Attack marker");
    }
    private void DispatchClick()
    {
        if(CommandScreen.OnMap(pointer))
        {
            if(home.Unit!=0&&home.Driver is {} pilot&&
                (pointer-CommandScreen.VehiclePoint(home.View(Side<0,Time),sectors)).Length<=18)
            {selection=pilot.Id;return;}
            var unit=Squad().Where(b=>b.Alive).OrderBy(b=>(b.Eye-cursor).Length).FirstOrDefault();
            if(unit!=null&&(unit.Eye-cursor).Length<76)selection=unit.Id;
            else DispatchKey('E');
        }
        else if(pointer.X>=81&&pointer.X<=752&&pointer.Y<=215&&pointer.Y>=-185)
            DispatchKey('0'+(int)((215-pointer.Y)/40));
        else if(pointer.X>=81&&pointer.X<=752&&pointer.Y<=-202&&pointer.Y>=-275)
            DispatchKey(pointer.X<306?'E':pointer.X<530?'B':'X');
    }
}
