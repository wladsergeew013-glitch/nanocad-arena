namespace CadDustLab;
internal static class KitArt
{
    internal static int Color(WeaponSpec model,int paint)=>paint switch{1=>0xFF764E,2=>0x46E2C3,3=>0xB89CFF,_=>model.Color};
    internal static int Enamel(WeaponSpec model)=>model.Color!=Combat.Kits[model.Id].Color?model.Color:
        model.MenuSlot switch{1=>0xEC6B3B,2=>0x359D9B,3=>0xB4C4CF,_=>0xCC653E};
    internal static int Signal(WeaponSpec model)=>model.MenuSlot switch
        {1=>0xFFE9A1,2=>0x97FFDE,3=>0xFFB63D,_=>0x50F5FF};
    // Shared in the shop, world pickups and cached first-person meshes.
    internal static int Windows(WeaponSpec model)=>model.Shape switch
    {
        "shotgun" or "rotor"=>0,"pulse"=>5,"flare" or "vapor" or "acid"=>4,
        _=>Math.Min(7,model.MenuSlot+2)
    };
    internal static int Crown(WeaponSpec model,int paint=0)=>model.Id switch
    {
        "vesper"=>0xDCFDF5,"kite"=>Color(model,paint),_=>0xBED1DD
    };
    // The card and equipped preview use the same local silhouette coordinates.
    internal static void Model(List<ScreenPolygon> list,WeaponSpec w,double x,double y,double k,int paint=0)
    {
        const int shadow=0x081321,steel=0x6E899F,light=0xBED1DD,white=0xDCFDF5;
        int c=Color(w,paint);
        void R(double a,double b,double width,double height,int fill)=>PortHud.Box(list,x+a*k,y+b*k,width*k,height*k,fill);
        void P(int fill,params (int x,int y)[] p)=>list.Add(new(p.Select(t=>new V(x+t.x*k,y+t.y*k,0)).ToArray(),fill));
        if(w.Category==0)
        {
            P(light,(-81,18),(45,-4),(47,-17),(-53,2));R(43,-18,42,13,steel);return;
        }
        int j=w.MenuSlot;
        if(w.Category==1)
        {
            c=Enamel(w with{Color=c});
            int glow=Signal(w);
            P(shadow,(-44,8),(-17,5),(-29,-29),(-53,-29));
            P(steel,(-40,3),(-24,1),(-32,-24),(-48,-24));
            R(-24,-8,24,4,steel);R(-2,-6,4,9,steel);
            R(-46,2,63,14,steel);R(-44,16,12,5,light);
            if(j==1)
            {
                R(14,7,17,9,shadow);
                P(c,(-22,19),(17,19),(26,14),(18,1),(-6,0));
                P(white,(-19,18),(14,18),(10,22),(-23,22));
                R(2,7,14,4,shadow); R(6,8,7,2,glow);
            }
            if(j==2)
            {
                R(16,6,40,9,steel);R(41,5,4,11,c);
                P(c,(-37,18),(23,19),(14,10),(-39,9));R(-7,12,19,3,glow);
            }
            if(j==3)
            {
                P(c,(-46,17),(-19,25),(43,25),(51,11),(42,-4),(-45,1));
                R(-17,2,49,12,0x775239);
                for(int i=0;i<3;i++)R(-10+i*13,6,7,5,glow);
            }
            if(j==4)
            {
                R(-23,6,66,8,glow);
                P(c,(-33,23),(33,29),(19,17),(-39,12));
                P(c,(-24,6),(26,4),(43,-3),(-16,0));
                for(int i=0;i<3;i++)R(-18+i*9,2,4,19,glow);
            }
            return;
        }
        bool compact=w.Category==3;
        int end=compact?62:w.Shape=="sniper"?99:w.Category==2?94:82;
        int start=compact?-66:-95;
        P(steel,(start,12),(-37,12),(-29,2),(start,-11));
        R(start,-12,6,26,light);
        R(-50,-2,73,18,shadow);R(-50,6,67,10,steel);
        P(light,(-41,1),(-27,1),(-37,-20),(-50,-20));
        R(0,7,end,7,light);R(end-9,5,12,11,steel);
        R(-14,2,end-19,15,c);R(-14,15,end-19,3,light);
        int shift=(j%3)*7;
        if(w.Shape=="rotor")
        {
            R(-36,-12,47,38,c);R(-28,-7,31,26,shadow);
            for(int a=-1;a<=1;a++)R(9,a*10+4,83,7,light);
            R(28,-10,11,33,steel);R(73,-10,10,35,c);
            R(-50,25,51,6,light);R(-48,15,7,12,light);
        }
        else if(w.Shape is "flare" or "acid" or "vapor")
        {
            R(-43,-3,94,23,steel);
            if(w.Shape=="flare"){R(47,-5,29,30,c);R(-55,-25,27,42,c);R(-51,-20,17,31,shadow);}
            else if(w.Shape=="acid"){R(-14,-21,20,25,c);R(11,-21,20,25,c);R(38,1,35,17,c);}
            else for(int i=-1;i<=1;i++)R(24,i*12+6,63,6,c);
            for(int slot=0;slot<Windows(w);slot++)R(-36+slot*12,2,5,14,c);
        }
        else if(w.Shape=="pulse")
        {
            R(-57,-6,122,29,c);R(-69,-10,17,36,light);R(56,-10,18,36,steel);
            for(int i=0;i<Windows(w);i++)R(-38+i*17,-2,8,21,shadow);
        }
        else if(w.Category==2)
        {
            R(-35,-6,104,8,steel);R(4+shift,-9,32,14,c);if(j==2)R(-34,-21,18,16,light);
        }
        else
        {
            int mag=w.Id=="aug"?-62:compact?-25:shift-10;
            P(steel,(mag,4),(mag+17,4),(mag+22,-21),(mag+6,-21));
            R(mag+5,-22,18,5,c);
            for(int i=0;i<Windows(w);i++)R(4+7*i,5,4,8,shadow);
            if(w.Shape=="sniper"){R(-48,22,63,8,light);R(4,19,15,14,c);R(-40,16,5,8,steel);}
            if(w.Shape=="machinegun"){R(-21,-20,42,27,c);R(-17,-15,34,17,shadow);R(-22,20,38,5,light);}
            if(w.Id=="vesper")R(-20,17,53,6,Crown(w,paint));
            if(w.Id=="kite")R(-38,17,58,5,Crown(w,paint));
        }
        R(-43,8,14,4,white);
    }
    internal static void Symbol(List<ScreenPolygon> list,int n,double x,double y,int c)
    {
        void R(int a,int b,int w,int h)=>PortHud.Box(list,x+a,y+b,w,h,c);
        void Ring(int k)
        {
            for(int i=0;i<12;i++)
            {
                V P(int j,int r)=>new(x+r*Math.Cos(j*Math.PI/6),y+r*Math.Sin(j*Math.PI/6),0);
                list.Add(new(new[]{P(i,k-4),P(i,k),P(i+1,k),P(i+1,k-4)},c));
            }
        }
        switch(n)
        {
            case 0:Ring(18);R(-2,-22,4,12);R(-2,10,4,12);R(-22,-2,12,4);R(10,-2,12,4);break;
            case 1:for(int i=0;i<3;i++)for(int j=-3;j<=3;j++)R(-19+i*12+Math.Abs(j)*3,j*5,6,5);break;
            case 2:Ring(19);R(-3,-10,6,20);R(-10,-3,20,6);R(-12,-12,24,4);break;
            case 3:R(-6,-19,12,38);R(-19,-6,38,12);break;
            case 4:Ring(18);R(-21,-7,11,6);R(10,4,11,6);R(-4,-5,8,10);break;
            case 5:Ring(21);Ring(11);R(-2,-3,4,6);break;
            case 8:R(-19,1,38,17);R(-15,-8,30,9);R(-9,-16,18,8);R(-4,-20,8,5);break;
            case 9:R(-22,-13,44,25);R(-11,13,5,6);R(6,13,5,6);R(-11,18,22,4);break;
            default:for(int i=0;i<(n==6?4:2);i++){R(-14+9*i,-15,6,27);R(-13+9*i,13,4,5);}break;
        }
    }
}
