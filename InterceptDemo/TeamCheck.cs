namespace CadDustLab;
public sealed partial class Combat
{
    internal void CheckSavedTeams(Player player,Action<string> save)
    {
        static void Check(bool value,string label)
        {
            if(!value)throw new InvalidOperationException("Command groups / "+label);
        }
        void Key(char k,bool shift=false,bool control=false)=>Advance(player,new GameInput(Walk:shift,Duck:control,Actions:new[]{(int)k}),.016);
        void Point(V p,bool press=false,bool right=false,bool shift=false)
        {
            var diff=p-pointer;
            Advance(player,new GameInput(Dx:diff.X,Dy:-diff.Y,Fire:press,Aim:right,Walk:shift),.016);
        }
        void Tap(V p){Point(p,true);Point(p);}
        V TaskCard(int i)=>new(-595+122*i,-270,0);
        V Flag(int i)=>CommandScreen.MapPoint(Sector.Location(i));
        V store1=new(276,-167,0),slot1=new(160,-160,0);
        SetBotCount(15,player);
        RestartRound(player,true);
        var allies=Squad().ToArray();
        var a=allies.First();var b=allies[1];var c=allies.Last();
        Check(allies.Length>=7,"roster size");
        Key('M');Key('R');Key('1');Key('2',control:true);Tap(store1);
        int pair=Bit(a)|Bit(b);
        Check(home.Groups[0]==pair&&selectedMask==pair,"store pair");
        Key('0');Tap(new(170,CommandScreen.RowTop(allies.Length)-10,0));
        Check(selectedMask==Bit(c),"last row click");
        Key('2',true,true);Check(home.Groups[1]==Bit(c),"store by shortcut");
        Key('M');Key('M');Key('M');Key('R');Key('1',true);
        Check(selectedMask==pair&&direct,"recall after closing map");
        Point(Flag(0),right:true);
        Point(Flag(1),right:true,shift:true);
        Point(Flag(2),right:true,shift:true);
        Point(Flag(3),right:true,shift:true);
        Check(a.Tasks.Count==4&&b.Tasks.Count==4,"group queue");
        a.StableSince=Time;
        var holdStart=a.StableSince;
        Point(TaskCard(3),true);Point(TaskCard(1),true);
        Check(Field.Moving==4,"card drag");save("groups");
        Point(TaskCard(1));
        foreach(var unit in new[]{a,b})Check(unit.Tasks.Select(x=>x.Flag).SequenceEqual(new[]{0,3,1,2}),"reorder");
        Check(a.StableSince==holdStart,"current task retained");
        Point(TaskCard(1),true);Point(TaskCard(0));
        Check(a.Tasks[0].Flag==3&&a.Priority==a.Tasks[0].Point&&b.Priority==b.Tasks[0].Point,"change current");
        Point(TaskCard(0),true);Point(CommandScreen.MapPoint(grid[1].Point),true);save("retarget");
        Point(CommandScreen.MapPoint(grid[1].Point));
        Check(a.Tasks[0].Node==1&&b.Tasks[0].Node==1&&a.Priority!=b.Priority,"redirect formation to node");
        Point(TaskCard(1),right:true);Check(a.Tasks.Count==3&&b.Tasks.Count==3&&a.Tasks[1].Flag==1,"remove middle");
        Point(TaskCard(0),right:true);
        Check(a.Tasks.Count==2&&a.Tasks[0].Flag==1&&b.Priority==b.Tasks[0].Point,"remove current");
        Point(TaskCard(0),true);Point(TaskCard(1),right:true);
        Check(a.Tasks[0].Flag==1&&Field.Moving==0,"abort with right button");
        // Finish a goal on one unit between the press and release of a card.
        Point(TaskCard(0),true);
        a.Eye=Sector.Location(1);sectors[1]=new(1,1,1,false);StepTasks(a);
        Point(Flag(3));
        Check(a.Tasks.Count==1&&a.Tasks[0].Flag==2&&b.Tasks.Count==2&&b.Tasks[0].Flag==1,"concurrent completion");
        Point(TaskCard(0),right:true);
        Check(a.Tasks.Count==1&&b.Tasks.Count==2,"no partial deletion");
        Key('1');Point(TaskCard(0),right:true);
        Check(a.Tasks.Count==0&&a.Priority==null&&b.Tasks.Count==2,"release single");
        Key('0');Tap(slot1);Check(selectedMask==pair,"recall by click");
        Point(slot1,right:true);Check(home.Groups[0]==0&&selectedMask==pair&&b.Tasks.Count==2,"erase membership only");
        Tap(store1);Health=0;OpenCommand();Key('R');Key('1',true);
        Check(Dead&&selectedMask==pair,"recall in deployment");
        ChangeTeam(Team.CT,player);
        Check(home.Groups.All(x=>x==0)&&selectedMask==0,"faction isolation");
        ChangeTeam(Team.T,player);
        Check(home.Groups[0]==pair,"group retained");
        RestartRound(player,true);
        Check(home.Groups.All(x=>x==0)&&dragTask==null,"match reset");
    }
}
