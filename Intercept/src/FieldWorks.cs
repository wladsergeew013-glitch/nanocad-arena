namespace CadDustLab;

public sealed partial class Combat
{
    internal const int StationHull=260, PortHull=335, StationRate=7;
    private static readonly V SocketHeight=new(0,0,64.03);

    // Check exactly the volume that will be installed. A build must never trap
    // a casualty, a living soldier or a vehicle passing through the work site.
    private bool FreeBuildSpace(ShelterWall piece)
    {
        if(Strongholds.Reserved(piece))return false;
        foreach(var pod in pods)if(CapsuleHull.Intersects(pod.Position,piece))return false;
        foreach(var g in posts)if((g.Hull>0||g.Expire>Time)&&CapsuleHull.Intersects(g.Position,piece))return false;
        foreach(var post in postsInPlay)if(post.Fold<=0&&piece.Overlaps(post.Eye,false))return false;
        if(!Dead&&!Driving&&piece.Overlaps(lastEye,false)||
           HelpWindow(null)>0&&piece.Overlaps(CarePoint(null),false))return false;
        foreach(var b in Bots)
            if(!b.Taken&&!b.Pilot&&(b.Alive||HelpWindow(b)>0)&&piece.Overlaps(b.Eye,false))return false;
        for(int i=0;i<2;i++)
        foreach(var unit in (i==0?home:rival).Vehicles)
        {
            if(unit.Unit==0||unit.AirUntil>Time)continue;
            var p=CrewPosition(unit.Unit,unit.Position);
            if(p.Z>piece.High.Z+64||p.Z<piece.Low.Z-60)continue;
            var closest=new V(Math.Clamp(p.X,piece.Low.X,piece.High.X),Math.Clamp(p.Y,piece.Low.Y,piece.High.Y),p.Z);
            if(Across(closest,p)<Clearance(unit.Unit))return false;
        }
        return true;
    }

    private bool OpenStation(int id,int side)=>sectors[id].Owner==side&&!sectors[id].Contested&&
        HasWall(Sector.StationStart+id,side);

    // Service from the head, not inside the collision box. Test the line to
    // the near side of the emitter to avoid the station occluding itself.
    private bool InStationRange(int id,V eye)
    {
        var head=Facility(id,2)+new V(0,0,69);
        var d=eye-head;
        if(d.Length>164||Math.Abs(d.Z)>67)return false;
        return scene.Trace(head+new V(0,0,6),eye)>.999;
    }
    private int StationAt(V eye,int side)
    {
        if((shelterMask>>Sector.StationStart)==0)return -1;
        foreach(var s in sectors)
            if(OpenStation(s.Id,side)&&InStationRange(s.Id,eye))return s.Id;
        return -1;
    }

    // Top up reserve only. Do not cancel a reload or supply a second magazine
    // in the same tick through adjacent stations.
    private static int SupplyRound(int reserve,WeaponSpec gear)
    {
        int limit=gear.Rule.Ammo.Limit;
        if(gear.Shape=="knife"||reserve>=limit)return reserve;
        return Math.Min(limit,reserve+Math.Max(1,(gear.Magazine+2)/3));
    }

    private void SupportStations()
    {
        if((shelterMask>>Sector.StationStart)==0)return;
        if(!Dead&&!Driving&&StationAt(lastEye,Side)>=0)
        {
            if(Time>=damageUntil+2.16)Health=Math.Min(100,Health+StationRate);
            if(!Infiltrator&&!singleReady&&!AtGun&&Weapon.Shape!="knife")
            {
                var key=Weapon.Rule.Ammo.Id;
                if(reserves.TryGetValue(key,out int ammo))reserves[key]=SupplyRound(ammo,Weapon);
            }
        }
        foreach(var b in Bots)
        {
            if(!b.Alive||b==seat||StationAt(b.Eye,b.IsCt?-1:1)<0)continue;
            if(b.Health<100&&Time>=b.HitUntil+2.82)HealFoot(b,StationRate,100,AidSource.Station);
            if(!Scout(b))b.ReserveAmmo=SupplyRound(b.ReserveAmmo,Kits[b.WeaponId]);
        }
    }

    internal static V PortPivot(int id)=>Facility(id,1)+new V(0,0,58);
    private readonly double[] gateHold=new double[Sector.Count];
    private static ShelterWall Shutter(int id,int side)
    {
        var mid=Facility(id,1)+new V(0,105,0);
        return new(mid-new V(6,40,0),mid+new V(6,40,78),0x364B5C)
            {Slot=Sector.Count+id,Side=side,Shutter=true};
    }

    // On loss of power fail closed, but never lower a shutter onto a unit.
    private void UpdateShutter(int id,Player player)
    {
        int slot=Sector.Count+id;
        bool closed=false;
        int side=0;
        foreach(var part in scene.Shelters)
        {
            if(part.Slot!=slot)continue;
            side=part.Side;
            if(part.Shutter){closed=true;break;}
        }
        if(side==0)return;
        var door=Shutter(id,side);
        var eye=door.Low+new V(6,40,64);
        bool Near(V p)=>Math.Abs(eye.X-p.X)<120&&Math.Abs(eye.Y-p.Y)<65&&Math.Abs(eye.Z-p.Z)<63;
        bool request=Side==side&&!Dead&&!Driving&&Near(player.Eye);
        if(!request)foreach(var b in Bots)
            if(b.Alive&&(b.IsCt?-1:1)==side&&Near(b.Eye)){request=true;break;}
        if(sectors[id].Owner!=side){request=false;gateHold[id]=0;}
        if(request)gateHold[id]=Time+1.6;
        if(closed&&request)
            scene.Shelters=scene.Shelters.Where(w=>w.Slot!=slot||!w.Shutter).ToArray();
        else if(!closed&&Time>=gateHold[id]&&FreeBuildSpace(door))
            scene.Shelters=scene.Shelters.Append(door).ToArray();
    }
    private void MountGunport(int id,Bot worker)
    {
        int slot=Sector.Count+id,side=worker.IsCt?-1:1;
        var site=sectors[id];
        if(site.Owner!=side||site.Contested||!HasWall(slot,side)||(improved&(1<<slot))!=0)return;
        var pieces=new List<ShelterWall>(scene.Shelters);
        V floor=Facility(id,1);
        int color=side>0?0xF78F4B:0x5DDAC9;
        bool Block(int dx,int dy,int z,int w,int depth,int h,int tint)
        {
            var c=floor+new V(dx*side,dy,z);
            var wall=new ShelterWall(c-new V(w,depth,0),c+new V(w,depth,h),tint){Slot=slot,Side=side};
            if(!FreeBuildSpace(wall))return false;
            pieces.Add(wall);
            return true;
        }
        // Twin mantlets and a recessed, low gun. The embrasure is physically
        // open in front of the weapon, not a ray fired through solid cover.
        for(int k=-1;k<=1;k+=2)
            if(!Block(0,k*42,45,13,16,24,0x35485D)||!Block(0,k*42,69,14,16,4,color))return;
        if(!Block(-7,0,45,10,14,18,0x273B52)||!Block(-2,0,73,14,33,5,0x52667C))return;
        var door=Shutter(id,side);
        if(!Block(0,153,0,12,8,90,0x364B5C)||!Block(0,61,45,11,5,45,0x364B5C)||
            !Block(0,105,82,12,40,8,color)||!FreeBuildSpace(door))return;
        pieces.Add(door);
        var price=WorkSpecs.Price(Purchase.Embrasure,2);
        if(!Pay(BaseFor(worker.IsCt),Purchase.Embrasure,price.Cash,price.Energy,item:id,worker:worker.Id))return;
        scene.Shelters=pieces.ToArray();
        endurance[slot]+=PortHull-215;
        improved|=1<<slot;
        routedWalls=-1; // The slot already existed, but its footprint grew.
        SetSentryTip(slot,PortPivot(id)+new V(side*41,0,0));
    }
    private void GunportTick(int id,Player player)
    {
        int slot=Sector.Count+id,side=sectors[id].Owner;
        if(side==0||!HasWall(slot,side))return;
        bool east=side<0;
        V from=PortBreech(id,side),tip=default,point=default;
        double nearest=east?360:430;
        int damage=PortDamage(east);
        Bot? target=null;
        void Consider(V eye,Bot? victim)
        {
            var d=eye-from;
            if(d.Length>=nearest||d.X*side<Math.Max(15,d.Length*.48)||Math.Abs(d.Z)>d.Length*.31)return;
            var hit=FirstContact(from,eye,side,null,from,player,1,1,fromVehicle:true);
            if(hit.Kind!=MossTarget.Actor||hit.Victim!=victim)return;
            nearest=d.Length;target=victim;
            point=from+d*hit.Fraction;
            tip=from+d.Unit*Math.Min(37,d.Length*hit.Fraction*.9);
        }
        foreach(var b in Bots)
            if(b.Alive&&b.IsCt!=east&&SpotBot(b,from))Consider(b.Eye,b);
        if(Side!=side&&!Dead&&!Driving&&SpotPlayer(from))Consider(player.Eye,null);
        if(tip==default)return;
        postAction[slot]=Time+(east?.75:.5);
        SetSentryTip(slot,from+(point-from).Unit*37);
        EmplacedTrace(tip,point,east);
        if(target!=null)Damage(target,damage,false,point,item:"PORT",source:tip);
        else
        {
            HurtPlayer(damage,player,tip);
            if(Dead)Record(-1,0,east,"PORT");
        }
    }
}
