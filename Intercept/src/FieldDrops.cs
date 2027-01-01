namespace CadDustLab;
public sealed partial class Combat
{
    // Each side keeps its own paid inventory across a command handover.
    private const int ManualLimit=6, FlightLimit=4;
    private const int TubeLimit=4;
    internal const int CrateLimit=2*ManualLimit+FlightLimit+2*TubeLimit;
    private const double FallTime=1.6, CrateLifetime=60;
    private static readonly V BoxHeight=new(0,0,64);

    private string Airspace(V caller,V spot,bool launcher=false,bool east=false)
    {
        string L(string ru,string en)=>Language.Pick(ru,en);
        V floor=spot-BoxHeight;
        if(Strongholds.Reserved(spot,19))return L("Оставьте проход к ядру","Keep the core approach clear");
        if(ExtractorReserved(spot,19))return L("Площадка экстрактора","Extractor site");
        if(!scene.CanOccupy(spot)||scene.Trace(caller,floor+new V(0,0,14))<.999)
            return L("Цель за преградой","Blocked view");
        if(!scene.OpenColumn(floor+new V(0,0,10)))
            return L("Под крышей","Roof overhead");
        if(!Dead&&!Driving&&Across(lastEye,spot)<40&&Math.Abs(lastEye.Z-spot.Z)<94)
            return L("Слишком близко","Too close");
        foreach(var b in Bots)
            if(b.Alive&&Across(b.Eye,spot)<40&&Math.Abs(b.Eye.Z-spot.Z)<94)
                return L("Зона занята","Area occupied");
        for(int i=0;i<2;i++)
            foreach(var v in (i==0?home:rival).Vehicles)
                if(v.Unit>0&&Across(v.Position,spot)<Clearance(v.Unit)+24)
                    return L("Рядом техника","Vehicle nearby");
        foreach(var s in sectors)if(Across(spot,s.Center)<86)return L("Зона башни","Tower site");
        foreach(var c in grid)if(Across(spot,c.Point)<66)return L("Зона генератора","Generator site");
        if(PodNearby(spot,CapsuleHull.Box))return L("Сброс капсулы","Pod landing");
        foreach(var p in postsInPlay)if(Across(spot,p.Eye)<66)return L("Рядом станция","Station nearby");
        int count=0;
        foreach(var box in crates)
        {
            if(Across(floor,box.Ground)<58)return L("Рядом ящик","Crate nearby");
            if(box.Airlift&&box.Launcher==launcher&&(!launcher||box.East==east))count++;
        }
        return count<(launcher?TubeLimit:FlightLimit)?"":L("Уже 4 сброса","4 active drops");
    }
    private void SendTube(V spot,bool east,int source,double yaw)
    {
        crates.Add(new(spot-BoxHeight,false,1)
            {Source=source,Ready=Time+FallTime,East=east,Launcher=true,Bearing=yaw});
        JournalEvent($"#{source}   /   {CallRules.Name(1,east,Language)}   /   {spot.X:0} {spot.Y:0}");
    }
    private bool RequestTube(Bot b)
    {
        if(b.HasTube||!StaffCanOrder(BaseFor(b.IsCt),1))return false;
        foreach(var c in crates)if(c.Launcher&&c.East==b.IsCt&&c.Source==b.Id)return false;
        for(int i=0;i<8;i++)
        {
            double angle=b.Heading+Math.PI*.25*i;
            V target=b.Eye+new V(Math.Sin(angle),Math.Cos(angle),0)*61;
            if(!scene.TryWalk(target,default,out var spot,70)||(spot-b.Eye).Length>85||
                Airspace(b.Eye,spot,true,b.IsCt).Length!=0)continue;
            if(!PayCall(1,b))return false;
            SendTube(spot,b.IsCt,b.Id,angle);
            b.NextCallAt=Time+FallTime;
            return true;
        }
        return false;
    }
    // A bot can wait for its own pod only while in reach. Retreating or
    // evading takes precedence. A commander's pod is never taken by AI.
    private bool AwaitTube(Bot b)
    {
        if(b.HasTube||b.Project!=null||b.Tasks.Count>0||Scout(b))return false;
        for(int i=0;i<crates.Count;i++)
        {
            var c=crates[i];
            if(!c.Launcher||c.Source!=b.Id||c.East!=b.IsCt)continue;
            var top=c.Ground+new V(0,0,10);
            if((top-b.Eye).Length>=116||scene.Trace(b.Eye,top)<.999)continue;
            if(Time<c.Ready)return true;
            ConsumeCrate(i,b.Id);
            b.HasTube=true;b.NextCallAt=Time;
            return false;
        }
        return false;
    }
    private void SendCrate(V spot,bool health,int id)
    {
        var box=new CacheBox(spot-BoxHeight,health,4){Source=id,Ready=Time+FallTime};
        crates.Add(box);
        JournalEvent($"#{id}   /   {(health?"Аптечка":"Боезапас")}   /   {spot.X:0} {spot.Y:0}");
    }
    private void SupplyTick(double dt)
    {
        for(int i=crates.Count-1;i>=0;i--)
        {
            var c=crates[i];
            if(!c.Airlift)continue;
            double age=Time-c.Ready;
            if(age>=CrateLifetime){crates.RemoveAt(i);continue;}
            if(age+1e-8>=0&&age+1e-8<dt)WorldSound(Sound.Pallet,c.Ground+new V(0,0,15));
        }
    }
    private void ConsumeCrate(int index,int id)
    {
        var box=crates[index];
        if(box.Uses<=1)crates.RemoveAt(index);else crates[index]=box with{Uses=box.Uses-1};
        JournalEvent($"#{id}   /   {(box.Launcher?CallRules.Name(1,box.East,Language):(box.Health?"Лечение":"Пополнение"))}   /   {(box.Airlift?$"#{box.Source}":"Штаб")}   /   {box.Uses-1}");
    }

    private bool NeedsKit(Bot b,bool health)
    {
        if(health)return b.Health<=RatedHealth(b,65);
        var gear=Kits[b.WeaponId];
        return gear.Shape!="knife"&&b.ReserveAmmo<=gear.Magazine&&b.ReserveAmmo<gear.Rule.Ammo.Limit;
    }
    private void FieldSupport(Bot b)
    {
        if(!b.Alive||b.IsCt||!CanFight||MatchComplete)return;
        if(Time>=b.SupplyAfter)
        {
            for(int i=0;i<crates.Count;i++)
            {
                var c=crates[i];
                // Paid stock remains under the player's control. Reserve the last
                // charge of their own drop while they approach it on foot.
                if(c.Launcher||!c.Airlift||c.East||Time<c.Ready||b.FallingBack&&!c.Health||(c.Ground-b.Eye).Length>136||!NeedsKit(b,c.Health)||
                   c.Source==0&&c.Uses==1&&Time<c.Ready+8)continue;
                V top=c.Ground+new V(0,0,12);
                if((top-b.Eye).Length>116||scene.Trace(b.Eye,top)<.999)continue;
                if(c.Health)HealFoot(b,50,100,AidSource.Crate);
                else
                {
                    var gear=Kits[b.WeaponId];
                    b.ReserveAmmo=Math.Min(gear.Rule.Ammo.Limit,b.ReserveAmmo+gear.Magazine*2);
                }
                b.SupplyAfter=Time+6;ConsumeCrate(i,b.Id);return;
            }
        }
        if(Time<b.RequestAfter||b==seat)return;
        b.RequestAfter=Time+1.5;
        var team=BaseFor(false);
        for(int slot=3;slot<=4;slot++)
        {
            if(!StaffCanOrder(team,slot)||b.FallingBack&&slot!=3)continue;
            bool med=slot==3,needed=NeedsKit(b,med);
            if(!needed)
                foreach(var ally in Bots)
                {
                    if(!ally.Alive||ally.IsCt||!NeedsKit(ally,med)||(ally.Eye-b.Eye).Length>95||scene.Trace(b.Eye,ally.Eye)<.999)continue;
                    needed=true;break;
                }
            if(!needed&&Side>0&&!Dead&&!Driving&&(lastEye-b.Eye).Length<95&&scene.Trace(b.Eye,lastEye)>.999)
                needed=med?Health<=65:Weapon.Shape!="knife"&&Reserve<=MagazineCapacity;
            if(!needed||crates.Any(c=>c.Airlift&&!c.Launcher&&c.Health==med&&Across(c.Ground,b.Eye)<190))continue;
            for(int j=0;j<4;j++)
            {
                double a=b.Heading+j*Math.PI/2;
                if(!scene.TryWalk(b.Eye,new V(Math.Sin(a)*64,Math.Cos(a)*64,0),out var spot,74)||
                   Airspace(b.Eye,spot).Length!=0)continue;
                if(PayCall(slot,b))SendCrate(spot,med,b.Id);
                return;
            }
        }
    }
}
