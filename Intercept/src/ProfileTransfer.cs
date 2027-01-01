namespace CadDustLab;

internal enum TransferNote { None, Saved, Imported, Stale, Invalid, LocalError, SaveError, ImportError }
internal sealed record TransferView(string[] Names,int Index,PortableProfile? Local,ProfileMerge? Preview,
    TransferNote Note,bool Confirm=false)
{
    internal string? Selected=>Index>=0&&Index<Names.Length?Names[Index]:null;
    internal ProfileDetail[] Details {get;init;}=Array.Empty<ProfileDetail>();
    internal int Page {get;init;}
    internal int Pages=>(Details.Length+7)/8;
    internal bool CanSave=>Local is {Empty:false};
    internal bool CanImport=>Preview is {HasChanges:true};
    internal int First=>Math.Clamp(Index-1,0,Math.Max(0,Names.Length-4));
}

public sealed partial record CombatSnapshot
{
    internal bool CanTransfer {get;init;}
    internal TransferView? Transfer {get;init;}
}

public sealed partial class Combat
{
    private string? transferFolder;
    private TransferView? transfer;
    private bool CanTransfer=>CareerBook!=null&&!IsGuest&&infantryFolder!=null&&garageFolder!=null&&transferFolder!=null;

    private void ReadTransfers(ProfileFiles files,string? selected=null,TransferNote note=TransferNote.None)
    {
        try
        {
            var names=files.List();
            int index=selected==null?0:Math.Max(0,Array.IndexOf(names,selected));
            var local=files.Capture();
            ProfileMerge? plan=null;
            if(names.Length>0)
            {
                try{plan=ProfileMerge.Plan(local,files.Load(names[index]));}
                catch(Exception e) when(ProfileFiles.Recoverable(e)){note=TransferNote.Invalid;}
            }
            transfer=new(names,index,local,plan,note){Details=ProfileDetail.Rows(plan,Language)};
        }
        catch(Exception e) when(ProfileFiles.Recoverable(e))
        {
            transfer=new(Array.Empty<string>(),0,null,null,TransferNote.LocalError);
        }
    }

    private void TransferKey(int key)
    {
        if(!CanTransfer){transfer=null;return;}
        var files=new ProfileFiles(infantryFolder!,garageFolder!,transferFolder!);
        if(transfer is not {} state)
        {
            if(key=='P'){ReadTransfers(files);Cue(Sound.Panel);}
            return;
        }
        if(key is '0' or 'P' or 27)
        {
            transfer=state.Confirm?state with{Confirm=false}:null;
            return;
        }
        if(key=='R'){ReadTransfers(files);return;}
        if(key is 'I' or 37 or 39)
        {
            if(state.Pages==0)return;
            int page=key=='I'?(state.Page==0?1:0):
                (state.Page+(key==37?state.Pages:1))%(state.Pages+1);
            transfer=state with{Page=page,Confirm=false};
            return;
        }
        if(key is 38 or 40 or KeyActions.NextWeapon or KeyActions.PreviousWeapon or >= '1' and <= '4')
        {
            int n=state.Names.Length;
            if(n==0)return;
            int index=key is >= '1' and <= '4'?state.First+key-'1':
                (state.Index+(key is 38 or KeyActions.PreviousWeapon?n-1:1))%n;
            if(index<n)ReadTransfers(files,state.Names[index]);
            return;
        }
        if(key=='X'&&state.CanSave&&!state.Confirm)
        {
            try
            {
                FlushInfantry();
                if(infantryDirty||!CareerBook!.Refresh()){ReadTransfers(files,state.Selected,TransferNote.SaveError);return;}
                ReadTransfers(files,files.Export(),TransferNote.Saved);
            }
            catch(Exception e) when(ProfileFiles.Recoverable(e)){ReadTransfers(files,state.Selected,TransferNote.SaveError);}
            return;
        }
        if(!state.CanImport||state.Selected is not {} filename||state.Preview is not {} plan)return;
        if(key==13){transfer=state with{Confirm=true};return;}
        if(key!='Y'||!state.Confirm)return;
        try
        {
            FlushInfantry();
            if(infantryDirty||!CareerBook!.Refresh()){ReadTransfers(files,filename,TransferNote.ImportError);return;}
            if(!files.Import(filename,plan)){ReadTransfers(files,filename,TransferNote.Stale);return;}
            // Merge only the new local slots. Do not issue items, re-equip
            // the soldier or change a vehicle currently being built.
            foreach(var entry in plan.Outfits)
                if(entry.Kit.East==(Side<0))infantryPages[FactionPage,entry.Page]??=entry.Kit;
            if(!CareerBook.Refresh()){ReadTransfers(files,filename,TransferNote.ImportError);return;}
            focusRole=CareerBook.Active==CareerRole.None?CareerRole.Assault:CareerBook.Active;
            focusAlternative=CareerBook.Alternative;
            ReadTransfers(files,filename,TransferNote.Imported);Cue(Sound.Order);
        }
        catch(Exception e) when(ProfileFiles.Recoverable(e)){ReadTransfers(files,filename,TransferNote.ImportError);}
    }
}
