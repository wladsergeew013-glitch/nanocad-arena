namespace CadDustLab;

// Two independent cursors on the same read-only snapshot. Comparing a foreign
// weapon must never switch teams or consult the shopping / equipment paths.
internal readonly record struct ComparisonPick(bool East,int Page,int Row);

internal sealed record LoadoutComparison(InfantryPreset?[] Dominion,InfantryPreset?[] Collective,
    ComparisonPick Left,ComparisonPick Right,int Focus,double Angle,double Tilt,bool Dragging)
{
    internal bool Enlarged {get;init;}
    internal const double StartAngle=.23,StartTilt=.14;
    internal InfantryPreset?[] Pages(bool east)=>east?Collective:Dominion;
    internal ComparisonPick Pick(int pane)=>pane==0?Left:Right;
    internal InfantryPreset? Get(ComparisonPick pick)=>Pages(pick.East)[pick.Page];
    internal LoadoutComparison Select(int pane,ComparisonPick pick)=>pane==0?
        this with{Left=pick,Focus=0,Dragging=false}:this with{Right=pick,Focus=1,Dragging=false};

    private string? Model(ComparisonPick pick)=>Get(pick) is {Prism:false} set?set.Items[pick.Row].Id:null;

    // Prefer the same gun even if it is in a different slot. Otherwise show
    // the deployment weapon of the new loadout, never a placeholder gun.
    internal ComparisonPick Find(bool east,int page,ComparisonPick reference)
    {
        if(Pages(east)[page] is not {} saved)return new(east,page,0);
        string? id=Model(reference);
        int row=id==null?-1:Array.FindIndex(saved.Items,t=>t.Id==id);
        return new(east,page,row<0?saved.Start:row);
    }

    internal ComparisonPick Best(bool east,ComparisonPick reference,bool excludeSelf)
    {
        var pages=Pages(east);
        ComparisonPick? first=null;
        for(int p=0;p<pages.Length;p++)
        {
            if(pages[p]==null||excludeSelf&&reference.East==east&&reference.Page==p)continue;
            var candidate=Find(east,p,reference);
            first??=candidate;
            if(Model(candidate)==Model(reference))return candidate;
        }
        return first??new(east,0,0);
    }

    internal static LoadoutComparison Open(InfantryPreset?[] own,InfantryPreset?[] other,bool east,int page,int row)
    {
        if(own[page]==null&&own[3]!=null)page=3;
        if(own[page] is {} current&&(row is <0 or >3||current.Items[row].Id==""))row=current.Start;
        var left=new ComparisonPick(east,page,row);
        var state=new LoadoutComparison(east?other:own,east?own:other,left,default,1,StartAngle,StartTilt,false);
        var foreign=state.Best(!east,left,false);
        var local=state.Best(east,left,true);
        bool available=local.Page!=page&&state.Get(local)!=null;
        bool localMatch=state.Model(local)==state.Model(left)&&state.Model(foreign)!=state.Model(left);
        var right=available&&(state.Get(foreign)==null||localMatch)?local:foreign;
        return state with{Right=right};
    }
}

public sealed partial class Combat
{
    private LoadoutComparison? comparison;

    private void CompareOutfits()
    {
        if(infantryFolder==null||!CanRecall)return;
        bool east=Side<0;
        var own=new[]{infantryPages[FactionPage,0],infantryPages[FactionPage,1],infantryPages[FactionPage,2],IssuedPreset()};
        var other=new InfantryPreset?[3];
        for(int p=0;p<other.Length;p++)other[p]=InfantryPreset.Read(infantryFolder,!east,p);
        comparison=LoadoutComparison.Open(own,other,east,outfitPage,outfitRow);
        outfitDrag=false;OutfitNotice();Cue(Sound.Panel);
    }

    private void CompareKey(LoadoutComparison state,int key)
    {
        if(key is 'C' or '0' or 'R' or 27){comparison=null;Cue(Sound.Panel);return;}
        if(key=='J'){comparison=state with{Enlarged=!state.Enlarged,Dragging=false};return;}
        if(key=='T')
        {
            comparison=state with{Angle=LoadoutComparison.StartAngle,Tilt=LoadoutComparison.StartTilt,Dragging=false};
            return;
        }
        if(key is 37 or 39){comparison=state with{Focus=key==37?0:1,Dragging=false};return;}
        int pane=state.Focus;
        var pick=state.Pick(pane);
        if(key=='F')pick=state.Best(!pick.East,state.Pick(1-pane),false);
        else if(key is >= '1' and <= '4')
        {
            int page=key-'1';
            if(page>=state.Pages(pick.East).Length)return;
            pick=state.Find(pick.East,page,state.Pick(1-pane));
        }
        else if(key==Workbench.Drag){comparison=state with{Dragging=true};return;}
        else if(state.Get(pick) is {Prism:false} set)
        {
            if(key is 38 or 40 or KeyActions.NextWeapon or KeyActions.PreviousWeapon)
            {
                int step=key is 38 or KeyActions.PreviousWeapon?3:1;
                for(int i=1;i<=4;i++)
                {
                    int candidate=(pick.Row+i*step)%4;
                    if(set.Items[candidate].Id!=""){pick=pick with{Row=candidate};break;}
                }
            }
            else if(key>=Workbench.Option&&key<Workbench.Option+4&&set.Items[key-Workbench.Option].Id!="")
                pick=pick with{Row=key-Workbench.Option};
            else return;
        }
        else return;
        comparison=state.Select(pane,pick);
    }

    private void ComparePointer(LoadoutComparison state,GameInput input,double scale)
    {
        if(!input.Fire)
        {
            if(state.Dragging)comparison=state with{Dragging=false};
            return;
        }
        if(mouseHeld)
        {
            if(state.Dragging)comparison=state with{
                Angle=Math.IEEERemainder(state.Angle-input.Dx*scale*.009,Math.Tau),
                Tilt=Math.Clamp(state.Tilt+input.Dy*scale*.007,-1.1,1.1)};
            return;
        }
        latchFire=true;
        var (pane,key)=Workbench.CompareAt(shopPointer,state);
        if(pane<0)return;
        comparison=state with{Focus=pane};
        CompareKey(comparison,key);
    }
}
