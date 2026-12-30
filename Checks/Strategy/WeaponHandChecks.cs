namespace CadDustLab;
public sealed partial class Combat
{
    private static void CheckWeaponHand()
    {
        var scene=Scene.Load(ArenaDefinition.Port);
        int count=0;
        foreach(bool east in new[]{false,true})
        {
            var game=Range(scene,east,out var p);
            double before=p.Yaw;
            game.SetSensitivity(10);
            game.Advance(p,new GameInput(Dx:20),.016);
            double first=AngleTo(before,p.Yaw);
            before=p.Yaw;game.SetSensitivity(20);
            game.Advance(p,new GameInput(Dx:20),.016);
            ExpectArms(Math.Abs(first)>.0001&&Math.Abs(AngleTo(before,p.Yaw)-first*2)<.00001,"mouse yaw responds linearly");
            var snapshot=game.Snapshot() with{Dead=false,Hidden=false,Menu=-1};
            foreach(var model in Catalog.Append(WeaponMesh.Icebreaker))
            foreach(bool recoil in new[]{false,true})
            {
                var right=snapshot with{Weapon=model,Flash=recoil,ShotAge=recoil?.016:2,Recoil=recoil?.6:0,
                    SpentBrass=recoil?new[]{.12}:Array.Empty<double>(),MoveSpeed=0,LeftHanded=false,Scoped=false};
                var left=right with{LeftHanded=true};
                List<ScreenPolygon> Draw(CombatSnapshot g)
                {
                    var shapes=new List<ScreenPolygon>();
                    ViewModels.Draw(shapes,g);
                    return shapes;
                }
                var a=Draw(right);var b=Draw(left);var repeat=Draw(right);
                string name=model.Id+" / "+east+" / "+recoil;
                ExpectArms(a.Count>0&&a.Count==b.Count&&repeat.Count==a.Count,"arm mesh "+name);
                for(int i=0;i<a.Count;i++)
                {
                    var firstPanel=a[i];
                    ExpectArms(firstPanel.Color==b[i].Color&&firstPanel.Opacity==b[i].Opacity&&
                        firstPanel.Points.SequenceEqual(repeat[i].Points)&&
                        firstPanel.Points.All(v=>b[i].Points.Any(q=>Math.Abs(v.X+q.X)+Math.Abs(v.Y-q.Y)<.0001)),
                        "mirror without cache mutation "+name);
                }
                V tip=ViewModels.Muzzle(right),mirrored=ViewModels.Muzzle(left);
                ExpectArms(Math.Abs(tip.X+mirrored.X)+Math.Abs(tip.Y-mirrored.Y)<.00001,"tip "+name);
                count++;
            }
        }
        Console.WriteLine($"PASS {count} paired first-person poses, flashes, brass, muzzles and mouse yaw");
    }
}
