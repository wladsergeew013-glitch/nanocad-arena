namespace CadDustLab;

public sealed partial class Combat
{
    // Find a genuinely drivable straight on each map. Only the two walls
    // of the narrow test are artificial. Keep terrain, planner and hulls.
    private V Straight()
    {
        for(int y=-2950;y<=2950;y+=140)for(int x=-3750;x<=3750;x+=180)
        {
            bool open=true;
            for(int j=-270;j<=270&&open;j+=90)for(int i=-780;i<=780;i+=60)
            {
                V pt=Ride(2,new V(x+i,y+j,64),0);
                if(!VehicleSpace(2,pt,0)){open=false;break;}
            }
            if(open)return new(x,y,64);
        }
        throw new InvalidOperationException("No straight in "+scene.Arena.Snow);
    }

    private static int ColumnChecks()
    {
        int total=0,broken=0;
        foreach(var map in new[]{ArenaDefinition.Port,ArenaDefinition.Glacier})
        {
            var scene=Scene.Load(map);
            var g=new Combat(scene,true);
            var p=new Player(scene);
            g.RestartRound(p,true);
            g.Health=0;
            g.Bots.Clear();
            var center=g.Straight();
            Console.WriteLine($"Straight snow={map.Snow} at {center}");
            foreach(double step in new[]{.08,.04,1.0/60})
            foreach(int sign in new[]{1,-1})
            foreach(string leg in new[]{"slow","parked","opposite","single","queue"})
            {
                total++;
                if(!g.ColumnLeg(center,sign,step,leg))broken++;
            }
        }
        Console.WriteLine($"Convoys: {total-broken}/{total} passed");
        return broken>0?1:0;
    }

    private bool ColumnLeg(V center,int sign,double dt,string leg)
    {
        bool narrow=leg is "single" or "queue", oncoming=leg is "single" or "opposite",moving=leg!="parked";
        var axis=new V(sign,0,0);
        V At(double x)=>center+axis*x;
        scene.Shelters=narrow?new[]{
            new ShelterWall(center+new V(-215,101,-100),center+new V(215,390,500),0),
            new ShelterWall(center+new V(-215,-390,-100),center+new V(215,-101,500),0)}:Array.Empty<ShelterWall>();
        Base Enter(int unit,double from,double to)
        {
            double angle=sign*(to-from)>0?0:Math.PI;
            var b=new Base {Unit=unit,Course=angle,Autonomous=true,Position=Ride(unit,At(from),angle)};
            b.SetTrip(Ride(unit,At(to),angle));
            b.Walls=scene.CollisionWalls;
            b.Route.Add(b.Destination);
            return b;
        }
        home=Enter(oncoming?2:1,-745,leg=="queue"?430:745);
        rival=Enter(2,oncoming?745:moving?-457:0,oncoming?-745:leg=="slow"?405:740);
        var a=home;var b=rival;
        double safe=Clearance(a.Unit)+Clearance(b.Unit),min=double.MaxValue,side=0;
        bool overlap=false,pass=false,bothInside=false,early=false;
        int n=0;
        for(;n*dt<28;n++)
        {
            Time+=dt;
            bool next=(n&1)==0;
            if(moving&&next&&Across(b.Position,b.Destination)>3)FollowRoute(b,dt);
            if(Across(a.Position,a.Destination)>3)FollowRoute(a,dt);
            if(moving&&!next&&Across(b.Position,b.Destination)>3)FollowRoute(b,dt);
            double distance=Across(a.Position,b.Position);
            min=Math.Min(min,distance);
            overlap|=distance+.001<safe||!VehicleSpace(a.Unit,a.Position,a.Course)||!VehicleSpace(b.Unit,b.Position,b.Course);
            double front=(a.Position-b.Position).Dot(axis);
            if(Math.Abs(front)<25)side=Math.Max(side,Math.Abs(a.Position.Y-b.Position.Y));
            if(narrow&&Math.Abs(a.Position.X-center.X)<205&&Math.Abs(b.Position.X-center.X)<205&&oncoming)bothInside=true;
            if(front>0){pass=true;if(Across(b.Position,b.Destination)>68)early=true;}
            if(Across(a.Position,a.Destination)<30&&(!moving||Across(b.Position,b.Destination)<30))break;
        }
        bool complete=n*dt<28&&!overlap&&!bothInside&&
            (leg=="queue"?!pass:pass&&side>safe-5)&&(leg!="slow"||early);
        if(!complete)Console.WriteLine(FormattableString.Invariant(
            $"FAIL {leg} sign={sign} step={dt:F3} t={n*dt:F1} min={min:F1} side={side:F1} inside={bothInside} overlap={overlap} a={a.Position-center} b={b.Position-center}"));
        scene.Shelters=Array.Empty<ShelterWall>();
        return complete;
    }
}
