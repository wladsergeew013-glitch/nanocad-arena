using System.IO;
using System.Text.Json;

namespace CadDustLab;

// One local recipe per faction and chassis. Never load a hull, a crew,
// paid resources or research levels from outside the current simulation.
internal sealed record VehiclePreset(int Version,int Unit,bool East,int[] Kinds)
{
    internal static string FileName(string folder,int unit,bool east)=>
        Path.Combine(folder,(east?"collective-":"dominion-")+unit+".json");

    internal static Rig? Read(string folder,int unit,bool east)
    {
        try
        {
            var file=new FileInfo(FileName(folder,unit,east));
            if(!file.Exists||file.Length is <2 or >1024)return null;
            var data=JsonSerializer.Deserialize<VehiclePreset>(File.ReadAllText(file.FullName));
            return data?.Build(unit,east);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or System.Security.SecurityException)
        {return null;}
    }

    internal Rig? Build(int unit,bool east)
    {
        if(unit is <1 or >4||Version!=1||Unit!=unit||East!=east||Kinds==null)return null;
        var slots=Rig.Sockets(unit,east);
        if(Kinds.Length!=slots.Length)return null;
        Rig recipe=default;
        for(int i=0;i<slots.Length;i++)
        {
            int slot=slots[i],kind=Kinds[i];
            if((uint)kind>=Rig.Count(slot))return null;
            recipe=recipe.With(slot,new(kind,1));
        }
        return recipe;
    }

    internal static bool Save(string folder,int unit,bool east,Rig rig)=>
        LocalSettings.WriteJson(FileName(folder,unit,east),new VehiclePreset(1,unit,east,
            Array.ConvertAll(Rig.Sockets(unit,east),s=>rig.At(s).Kind)));
}

public sealed partial class Combat
{
    private string? garageFolder;
    private bool garageSaveFailed;
    internal void UseGaragePresets(string? folder=null)
    {
        if(!Progression||IsGuest)return;
        garageFolder=folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Intercept","Garage");
        if(RoundNumber>0)RestoreVehiclePresets();
    }

    private void RestoreVehiclePresets()
    {
        garageSaveFailed=false;
        if(garageFolder==null||!Progression||IsGuest)return;
        bool east=Side<0;
        for(int unit=1;unit<=4;unit++)
        {
            var gear=home.HQ.Equipment[unit];
            if(gear.Customized||VehiclePreset.Read(garageFolder,unit,east) is not {} saved)continue;
            gear.Spec=saved.WithTech(unit,east,home.Mask);
            gear.Configured=gear.Customized=true;
        }
    }

    private void RememberVehicle(int unit,Rig rig)
    {
        if(garageFolder!=null&&Progression&&!IsGuest)
            garageSaveFailed=!VehiclePreset.Save(garageFolder,unit,Side<0,rig);
    }
}
