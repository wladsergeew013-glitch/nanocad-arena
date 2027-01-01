namespace CadDustLab;

public sealed partial class Combat
{
    private static bool HasAirDefence(Rig gear)=>
        gear.Main.Kind==3||gear.Left.Kind==3||gear.Right.Kind==3||gear.Crown.Kind==3;

    private struct ProductionSurvey
    {
        internal int Members,Pilots,Scouts,Walkers,Tracks,Planes,TankGuns,Interceptors,AirDefence;
        internal int EnemyFoot,Armour,AirThreats;
        internal bool Defend,Fortified,PadThreat;
        internal readonly int Fleet=>Scouts+Walkers+Tracks+Planes;
        internal readonly bool NeedsGun=>Armour>TankGuns||Fortified&&TankGuns==0;
        internal readonly bool Escort=>Defend||EnemyFoot>=3;
    }

    private ProductionSurvey SurveyProduction(Base team,bool east,Base? exclude=null)
    {
        int side=east?-1:1;
        var field=new ProductionSurvey();
        var gate=sectors[Strongholds.Gate(east)];
        field.Defend=team.AlertUntil>Time||gate.Owner==-side||gate.Attacked(side);
        // Use the same allied recon zones as the tactical map. A cruiser
        // broadcasts its position to both sides, even outside those zones.
        var sight=Scouts(east).ToArray();
        bool Seen(V point)
        {
            foreach(var zone in sight)if(zone.Covers(point))return true;
            return false;
        }
        if(cruiser is {Hull:>0} ship&&ship.Side!=side&&Time<ship.Started+CruiserView.Exit-3)
            field.AirThreats++;
        foreach(var unit in BaseFor(!east).Vehicles)
        {
            if(unit.Unit==0||unit.AirUntil>Time||!Seen(unit.Position))continue;
            if(InFlight(unit))field.AirThreats++;
            else if(Titan.Is(unit.Unit)||unit.Unit is 2 or 4)field.Armour++;
            if((unit.Position-Strongholds.FlightPad(east)).Length<510)field.PadThreat=true;
        }
        foreach(var post in sectors)
            if(Seen(post.Center)&&(post.Owner==-side&&post.Hull>0||HasWall(post.Id,-side)||
                HasWall(post.Id+Sector.Count,-side)))field.Fortified=true;
        foreach(var member in Bots)
        {
            if(member.IsCt!=east)
            {
                if(member.Alive&&Seen(member.Eye)&&(!Scout(member)||Fade(member.VeilEnd-Time)<.6))field.EnemyFoot++;
                continue;
            }
            if(!member.Alive&&!member.Pilot)continue;
            field.Members++;
            if(member.Pilot||member!=seat&&member.Id!=builder&&member.Project==null&&member.Priority==null&&
                member.Helping<0&&member.Id!=rescuer&&!CrewSpecialist(member)&&!NeedsRecovery(member)&&!Posted(member))
                field.Pilots++;
        }
        if(side!=Side&&!Dead&&!Driving&&Veil<.6&&Seen(lastEye))field.EnemyFoot++;
        foreach(var unit in team.Vehicles)
        {
            if(unit.Unit==0||unit==exclude)continue;
            if(unit.Unit==1)field.Scouts++;
            else if(unit.Unit==3)field.Planes++;
            else if(unit.Unit==(east?4:2))field.Tracks++;
            else field.Walkers++;
            var gear=unit.GearSet;
            if(unit.Unit==Titan.Rampart||unit.Module==2||Rig.Bastion(unit.Unit,east)&&(gear.Left.Kind==2||gear.Right.Kind==2))
                field.TankGuns++;
            // If the operator fixes the aircraft's loadout, it can still
            // intercept with its standard gun. Do not keep ordering copies.
            bool interceptor=unit.Unit==3&&(unit.Module==3||!team.Funds.Permits(Purchase.Module));
            if(interceptor)field.Interceptors++;
            if(interceptor||HasAirDefence(gear))field.AirDefence++;
        }
        return field;
    }

    private void ConfigureProduction(Base b,bool east)
    {
        if(!b.Funds.Permits(Purchase.Module))return;
        // This is a new hull. A sibling of the same model can keep a
        // different assignment, and the player's workshop stays untouched.
        var field=SurveyProduction(b,east,b);
        bool intercept=field.AirThreats>field.Interceptors;
        bool flak=field.AirThreats>field.AirDefence;
        bool siege=field.NeedsGun;
        var rapid=new Part(1,1);
        var cannon=new Part(2,1);
        var zenith=new Part(3,1);
        var light=new Part(1,1);
        var plated=new Part(2,1);
        Rig spec;
        if(b.Unit==3)
        {
            // A dedicated interceptor retains both ground-support pods
            // after the hostile aircraft or cruiser leaves the area.
            var main=intercept?zenith:siege?cannon:field.Escort?rapid:default;
            spec=new(main,rapid,cannon,default,light);
        }
        else if(b.Unit==1)
            spec=new(siege?cannon:rapid,flak?zenith:siege?cannon:rapid,default,default,light);
        else if(Rig.Bastion(b.Unit,east))
            spec=new(default,cannon,flak?zenith:rapid,default,plated);
        else
        {
            bool dorsal=b.Unit==4;
            spec=new(siege||!field.Escort?cannon:rapid,rapid,flak&&!dorsal?zenith:cannon,
                dorsal&&flak?zenith:default,plated);
        }
        b.GearSet=spec.WithTech(b.Unit,east,b.Mask);
    }
}
