namespace CadDustLab;

public static class DroppedWeapons
{
    public static IEnumerable<Patch> Draw(DropView drop)
    {
        var weapon = Combat.Catalog.First(item => item.Id == drop.Weapon);
        var forward = new V(Math.Sin(drop.Heading), Math.Cos(drop.Heading), 0);
        var side = new V(forward.Y, -forward.X, 0);
        double tip = weapon.Shape == "pistol" ? 13 : 31;
        int group = -10000 - drop.Id;
        V At(double x, double y, double height) => drop.Position + forward * x + side * y + new V(0, 0, height);
        yield return new Patch(new[] { At(-15, -5, .2), At(tip, -3, .2), At(tip, 3, .2), At(-15, 5, .2) }, weapon.Color, FaceId: group);
        yield return new Patch(new[] { At(-13, 0, .3), At(-6, 0, .3), At(-6, 13, .3), At(-16, 10, .3) }, 0x4C646D, FaceId: group);
        yield return new Patch(new[] { At(-14, -4, .4), At(tip, -3, .4), At(tip, -1, .4), At(-14, -2, .4) }, 0x9FB6BD, FaceId: group);
    }
}
