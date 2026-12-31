namespace CadDustLab;

public sealed partial class Combat
{
    // One world query for travelling drops and the visible edge of a stream.
    // Fraction=1 is clear. Vehicles are interpolated only for swept queries.
    private readonly record struct SolidContact(double Fraction,MossTarget Kind,int Id,Base? Vehicle)
    {
        public V Normal {get;init;}=default;
    }
    private SolidContact FirstSolid(V a,V b,int side,double u=1,double v=1,Base? ignore=null)
    {
        double first=scene.Trace(a,b,out var normal,out int id);
        var kind=id>=0?MossTarget.Breach:MossTarget.Surface;
        if(id>=BreachView.Limit)
        {
            id-=BreachView.Limit;
            kind=side!=0&&yards[id].Owner==side?MossTarget.Ally:MossTarget.Extractor;
        }
        Base? vehicle=null;
        bool east=side>0;
        bool Select(double f,MossTarget what,int index=-1,bool tie=false)
        {
            if(f>=1||f<0||f>first||(!tie&&f==first))return false;
            first=f;kind=what;id=index;vehicle=null;normal=default;return true;
        }
        if(!Demolition)
        {
            foreach(var wall in scene.Shelters)
            {
                int slot=wall.Slot;
                if(endurance[slot]<=0)continue;
                double f;
                V n;
                if(Sector.IsCampus(slot))
                {
                    var hq=BaseFor(wall.Side<0).HQ;
                    f=CampusContact(wall,a,b,LabSlot(slot)?hq.Lab:hq.Works,out n);
                }
                else
                {
                    if(first>=1)continue;
                    f=wall.Fraction(a,b,out n);
                }
                if(Select(f,wall.Side==side?MossTarget.Ally:MossTarget.Facility,slot,true))normal=n;
            }
            Select(Strongholds.Intersect(a,b,east),Strongholds.Open(sectors,east)?MossTarget.Base:MossTarget.Shield,east?1:0,true);
            foreach(var s in sectors)
            {
                if(s.Hull<=0||s.Owner==side)continue;
                var tower=new ShelterWall(s.Center-new V(54,54,64),s.Center+new V(54,54,60),0);
                if(Select(tower.Fraction(a,b,out var strike),MossTarget.Flag,s.Id))normal=strike;
            }
            for(int sideIndex=0;sideIndex<2;sideIndex++)
            {
                var fleet=BaseFor(sideIndex==0?east:!east).Vehicles;
                for(int i=0;i<fleet.Count;i++)
                {
                    var unit=fleet[i];
                    if(unit==ignore||unit.Unit==0||unit.AirUntil>Time)continue;
                    V c=UnitCenter(unit),move=u==1?default:c-mossCenters.GetValueOrDefault(unit,c);
                    if(move.Length>110)move=default;
                    if(Select(VehicleHit(a+move*(1-u),b+move*(1-v),unit,out var n),sideIndex==0?MossTarget.Hull:MossTarget.Surface,unit.VehicleId))
                    {vehicle=unit;normal=n;}
                }
            }
            if(cruiser is {Hull:>0} cShip&&Math.Max(a.Z,b.Z)>=CruiserView.Altitude-180*CruiserView.Scale)
            {
                double dt=Time-previousFrame;
                Select(cShip.Intersect(a,b,Time-dt*(1-u),Time-dt*(1-v)),
                    cShip.Side==side?MossTarget.Ally:MossTarget.Cruiser,cShip.Id);
            }
            if(east&&factory is {} spot&&Select(AssemblyHull(spot).Fraction(a,b,out var front),MossTarget.Factory,0))normal=front;
            if(!east)for(int j=0;j<posts.Count;j++)
                if(posts[j].Hull>0)Select(CapsuleHull.Hit(a,b,posts[j].Position),MossTarget.Post,j);
            for(int j=0;j<postsInPlay.Count;j++)
            {
                var station=postsInPlay[j];
                if(station.East!=east||!station.Active(Time))continue;
                Select(station.Intersect(a,b),MossTarget.Station,j);
            }
        }
        return new(first,kind,id,vehicle){Normal=normal};
    }
    private int CoveringStation(int driver,V origin)
    {
        for(int i=0;i<postsInPlay.Count;i++)
        {
            var p=postsInPlay[i];
            if(p.Driver==driver&&p.Active(Time)&&p.Covers(origin))return i;
        }
        return -1;
    }
    private readonly record struct StructureChange(int Before,int After,int Guard,int Remaining);
    private StructureChange StrikeSolid(MossTarget kind,int id,Base? vehicle,int side,WeaponSpec model,double damage,bool personal)
    {
        bool east=side>0;
        int before=0,after=0,guard=0,remaining=0;
        switch(kind)
        {
            case MossTarget.Extractor:
                return HitExtractor(id,side,model.Shape switch
                {
                    "knife"=>0, "rocket" or "pulse" or "acid" or "flare"=>damage, _=>damage*.5
                });
            case MossTarget.Hull:
                before=vehicle!.Hull;
                HitUnit(vehicle,damage*Balance.AgainstHull(model,Balance.Chassis(vehicle.Unit)),personal,model);
                after=vehicle.Hull;break;
            case MossTarget.Shield:
            case MossTarget.Base:
                var team=BaseFor(east);
                before=team.Integrity;guard=team.Tower;
                StrikeBase(east,damage,personal&&model.Shape!="flare");
                after=team.Integrity;remaining=team.Tower;break;
            case MossTarget.Flag:
                before=sectors[id].Hull;BreakTower(id,damage);after=sectors[id].Hull;break;
            case MossTarget.Station:
                before=postsInPlay[id].Hull;HitStation(id,damage,personal&&model.Shape!="flare");after=postsInPlay[id].Hull;break;
            case MossTarget.Facility:
                before=endurance[id];DamageFacility(id,side,damage);after=endurance[id];break;
            case MossTarget.Factory:
                before=factoryHull;HitFactory(damage);after=factoryHull;break;
            case MossTarget.Post:
                before=posts[id].Hull;HitPost(id,damage);after=posts[id].Hull;break;
        }
        return new(before,after,guard,remaining);
    }
}
