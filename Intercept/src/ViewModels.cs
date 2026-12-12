namespace CadDustLab;

public static class ViewModels
{
    public static void Draw(List<ScreenPolygon> shapes, CombatSnapshot game)
    {
        if (game.Dead || (game.Scoped && game.Weapon.Shape == "sniper"))
            return;

        double amount = Math.Min(1, game.MoveSpeed / 180);
        double rhythm = game.WalkPhase * Math.PI * 2;
        double x = Math.Sin(rhythm) * 7 * amount + game.Recoil * 10;
        double y = Math.Abs(Math.Cos(rhythm)) * 6 * amount + game.Recoil * 12 - Math.Sin(game.Reload * Math.PI) * 145;
        int plate = game.Weapon.Color;

        void Add(int color, params (double X, double Y)[] coordinates) =>
            shapes.Add(new ScreenPolygon(coordinates.Select(p => new V(p.X + x, p.Y + y, 0)).ToArray(), color));

        Add(0x26343F, (365, -450), (669, -450), (501, -270), (371, -250), (299, -310));
        Add(0x415767, (362, -418), (519, -450), (452, -331), (374, -289), (332, -302));
        if (game.Weapon.Shape == "knife")
        {
            Add(0x9CC0CC, (365, -298), (270, -241), (178, -125), (209, -133), (331, -236), (408, -274));
            Add(0xD6EBEF, (273, -244), (178, -125), (197, -166), (255, -252));
            Add(plate, (396, -326), (440, -300), (364, -243), (336, -263));
            return;
        }

        bool compact = game.Weapon.Shape == "pistol";
        bool longArm = game.Weapon.Shape is "sniper" or "shotgun";
        double muzzleX = compact ? 308 : longArm ? 126 : 181;
        double muzzleY = compact ? -195 : longArm ? -117 : -143;
        Add(0x18262E, (409, -348), (564, -330), (473, -247), (389, -226), (322, -263));
        if (!compact)
        {
            Add(0x24323B, (muzzleX + 80, muzzleY - 44), (muzzleX - 23, muzzleY - 16),
                (muzzleX - 22, muzzleY - 5), (muzzleX + 82, muzzleY - 27));
            Add(0x59737E, (muzzleX - 18, muzzleY - 5), (muzzleX - 22, muzzleY - 8),
                (muzzleX + 64, muzzleY - 30), (muzzleX + 64, muzzleY - 26));
        }
        Add(0x263944, (463, -269), (461, -217), (muzzleX + 30, muzzleY - 5), (muzzleX, muzzleY - 19), (muzzleX + 9, muzzleY - 39));
        Add(plate, (410, -251), (468, -215), (muzzleX + 55, muzzleY - 1), (muzzleX + 9, muzzleY - 15), (muzzleX + 28, muzzleY - 36));
        Add(0xADC7CF, (463, -213), (muzzleX + 52, muzzleY + 1), (muzzleX + 47, muzzleY + 4), (459, -207));
        Add(0x405964, (390, -272), (422, -294), (450, -270), (415, -254));
        if (!compact)
        {
            Add(0x354956, (318, -264), (387, -285), (417, -333), (378, -356), (350, -315));
            Add(0x6E8D97, (285, -206), (318, -189), (342, -208), (314, -222));
            Add(0x273945, (muzzleX + 81, muzzleY - 15), (muzzleX + 92, muzzleY - 18),
                (muzzleX + 90, muzzleY + 1), (muzzleX + 84, muzzleY + 2));
        }
        Add(0x131F2C, (412,-245),(470,-218),(516,-270),(460,-302),(409,-278));
        Add(0x456277, (418,-241),(467,-222),(500,-259),(450,-274));
        Add(0x0A1925, (440,-245),(467,-234),(487,-254),(457,-263));
        Add(game.Ammo<=5?0xFF805C:0x70FAD6, (447,-246),(466,-239),(479,-252),(458,-256));
        Add(0x151E28, (395,-254),(416,-243),(442,-276),(422,-289));
        if (!compact)
        {
            Add(0x162638,(226,-171),(271,-158),(370,-189),(337,-209));
            Add(0xB9CDD4,(231,-168),(270,-161),(367,-190),(356,-195));
            Add(0xFF7B45,(234,-174),(270,-167),(279,-171),(245,-179));
            for(int i=0;i<5;i++)
            {
                double offset=i*16;
                Add(0x202B35,(276+offset,-206-offset*.32),(282+offset,-201-offset*.32),
                    (287+offset,-203-offset*.32),(281+offset,-208-offset*.32));
            }
        }
        if (game.Weapon.Shape == "sniper")
            Add(0x192934, (286, -178), (369, -219), (394, -197), (307, -151));
        if (game.Flash)
            Add(0xF9CA79, (muzzleX + 21, muzzleY - 15), (muzzleX - 10, muzzleY - 30), (muzzleX - 20, muzzleY - 9),
                (muzzleX - 61, muzzleY + 12), (muzzleX - 25, muzzleY + 14), (muzzleX - 17, muzzleY + 37), (muzzleX + 5, muzzleY + 14));
    }
}
