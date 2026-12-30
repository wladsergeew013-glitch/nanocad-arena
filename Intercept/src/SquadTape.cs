namespace CadDustLab;

public sealed partial class Combat
{
    private sealed record DragTask(Formation Mask,int From,int[] Sequence);
    private DragTask? dragTask;
    private int nextBatch;

    private void UseGroup(int slot,bool save,bool erase=false)
    {
        DropTarget();dragOrigin=null;
        dragTask=null;
        int n=slot+1;
        if(erase)
        {
            home.Groups[slot]=0;
            Show($"Группа {n} очищена",$"Group {n} cleared");
            return;
        }
        Formation live=0;
        foreach(var b in Squad())live|=Bit(b);
        Formation mask=(save?selectedMask:home.Groups[slot])&live;
        if(mask==0)
        {
            Show(save?"Сначала выделите бойцов":"В группе нет доступных бойцов",
                save?"Select units first":"No available units in this group");
            return;
        }
        if(save)home.Groups[slot]=mask;
        SelectGroup(mask);
        Cue(Sound.Order);
        if(save)Show($"Группа {n} сохранена",$"Group {n} saved");
        else Show($"Выбрана группа {n}",$"Group {n} selected");
    }

    private bool EditButtons(GameInput input)
    {
        if(dragTask is {} held)
        {
            if(input.Aim){dragTask=null;return true;}
            if(input.Fire)return true;
            dragTask=null;
            int to=CommandScreen.TaskAt(pointer);
            bool redirect=CommandScreen.OnMap(pointer);
            if(redirect||to>=0&&to!=held.From)EditQueue(held,to,redirect);
            return true;
        }
        if(dragOrigin!=null||!(input.Aim||input.Fire&&!mouseHeld))return false;
        int slot=CommandScreen.GroupAt(pointer);
        if(slot>=0)
        {
            UseGroup(slot,home.Groups[slot]==0||modifyGroup||CommandScreen.StoreAt(pointer,slot),input.Aim);
            return true;
        }
        int from=CommandScreen.TaskAt(pointer);
        if(from<0)return false;
        var lead=Squad().FirstOrDefault(Picked);
        if(lead==null||from>=lead.Tasks.Count)return true;
        DropTarget();
        var drag=new DragTask(selectedMask,from,lead.Tasks.Select(s=>s.Batch).ToArray());
        if(input.Aim)EditQueue(drag,-1,false);
        else dragTask=drag;
        return true;
    }

    private void EditQueue(DragTask change,int to,bool redirect)
    {
        // Orders may complete while dragging. Never edit whatever just moved
        // under the cursor or apply a partial reorder to a mixed selection.
        var members=Squad().Where(Picked).ToArray();
        Formation mask=0;
        foreach(var b in members)mask|=Bit(b);
        if(mask==0||mask!=change.Mask||members.Any(b=>!b.Tasks.Select(t=>t.Batch).SequenceEqual(change.Sequence)))
        {
            Show("Очереди различаются или изменились. Выберите одного бойца",
                "Queues differ or changed. Select a single unit");
            return;
        }
        int from=change.From;
        bool remove=!redirect&&to<0;
        if(!redirect&&to>=change.Sequence.Length)return;
        int id=++nextBatch;
        for(int i=0;i<members.Length;i++)
        {
            var b=members[i];
            var prior=b.Tasks[from];
            if(redirect)b.Tasks[from]=Destination(cursor,prior.Hold,i,members.Length,b.Pilot) with{Batch=id};
            else
            {
                b.Tasks.RemoveAt(from);
                if(!remove)b.Tasks.Insert(to,prior);
            }
            // Editing a later card must not restart a hold or disturb a current pilot.
            if(from==0||!remove&&to==0)BeginTask(b);
        }
        string action=remove?"Снята задача":redirect?"Новая цель":"Перенос";
        string destination=remove||redirect?"":" → "+(to+1);
        JournalEvent($"Очередь   /   {action} {from+1}{destination}   /   "+string.Join(" ",members.Select(b=>"#"+b.Id)));
        Show($"{action} {from+1}{destination}",(remove?"Removed task ":redirect?"New target for task ":"Moved task ")+(from+1)+destination);
        Cue(Sound.Order);
    }
}

internal static partial class CommandScreen
{
    internal static int RowTop(int index)=>214-index*34;
    internal static int RowAt(V p)
    {
        if(p.X<82||p.X>749)return -1;
        int index=(int)Math.Floor((RowTop(0)-p.Y)/34);
        return index>=0&&index<=9&&p.Y>=RowTop(index)-30?index:-1;
    }
    internal static int TaskAt(V p)
    {
        if(p.Y< -290||p.Y> -253||p.X< -630)return -1;
        int i=(int)((p.X+630)/122);
        return i<5&&p.X+630-122*i<=114?i:-1;
    }
    internal static int GroupAt(V p)
    {
        if(p.Y< -195||p.Y> -144||p.X<82)return -1;
        int i=(int)((p.X-82)/224);
        return i<3&&p.X-82-i*224<=217?i:-1;
    }
    internal static bool StoreAt(V p,int index)=>p.X-82-index*224>=171;
}
