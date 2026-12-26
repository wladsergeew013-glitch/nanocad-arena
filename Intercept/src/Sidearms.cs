namespace CadDustLab;

internal sealed partial class WeaponMesh
{
    private void UtilityBlade()
    {
        Dock(33,16,1.3,1.4,4);
        Tube(10.67,11.38,1.37,Iron);
        Tube(10.63,10.97,1.44,Copper,level:1);
        Tube(11.34,18.3,1.23,Seal);
        for(int i=0;i<4;i++)Tube(11.94+i*1.47,12.58+i*1.47,1.34,Iron,level:2);
        Shell(18.27,19.78,.11,1.36,2.27,Alloy,tip:.88);
        Shell(19.68,20.28,.17,1.29,1.98,Copper,tip:.9);
        Disc(18.97,.64,-1.45,-.08,.46,Seal,level:1);
        Disc(18.97,.64,-1.56,-.1,.22,Brass,level:2);
        Tube(20.24,20.61,1.22,Black,level:1);
        Shell(20.3,28.6,.18,.43,1.71,0xA1B8C6,tip:.89);
        for(int s=-1;s<=1;s+=2)
        {
            Strut(P(20.3,-1.05,.41*s),P(28.49,-.94,.37*s),X,.091,.38,Frost,.87,1);
            Strut(P(28.01,-.96,.4*s),P(32.97,1.32,.08*s),X,.081,.36,Frost,.04,1);
            Box(20.4,22.9,1.36,.08,.19,Iron,.46*s,level:2);
            Box(20.5,20.86,1.37,.11,.14,Brass,.46*s,level:2);
        }
        Strut(P(27.93,.18),P(33,1.32),X,.39,1.6,Plate,.015,0,drive:Mechanism.Knife);
        Box(20.3,28.4,.51,.47,.23,Iron,tip:.34,level:1);
        Strut(P(20.1,-1.47),P(28.5,-1.27),X,.38,.27,Frost,.87,1);
        Strut(P(28.15,-1.31),P(33,1.32),X,.37,.31,Frost,.05,1);
        for(int i=0;i<4;i++)Box(20.66+i*.78,21.1+i*.78,1.82,.39,.2,Alloy,tip:.52,level:2);
    }
    private void Sidearm()
    {
        Strut(P(15.1,-.8),P(12.5,-7.2),X,1.54,1.88,Seal,.83);
        Strut(P(12.95,-6.8),P(12.43,-7.86),X,1.7,1.97,trim,.97,1);
        Shell(12.36,20,-.77,1.73,1.1,Iron);
        Box(14.86,18.98,-3.22,.55,.24,Alloy,level:1);
        Strut(P(18.84,-1.13),P(18.85,-3.33),X,.56,.27,Alloy,level:1);
        for(int i=0;i<3;i++)Box(12.43+i*.43,15.26+i*.46,-5.7+i*.95,1.57,.14,Iron,level:2);
        switch(gun.Id)
        {
            case "glock":
                // Lark. Exposed tip, compact chamfered slide, recessed rear vent.
                Dock(25.02,16,2,1.94,4.14,.91);
                Tube(19.7,25.02,.92,Seal,z:.91);
                Shell(11.45,18.17,1.06,1.98,1.54,c,tip:.96,drive:Mechanism.Slide);
                Shell(13.13,18.1,2.52,1.19,.28,Plate,level:1,drive:Mechanism.Slide);
                Shell(18.17,23.6,1.22,1.83,1.57,trim,tip:.76,level:1,drive:Mechanism.Slide);
                for(int i=0;i<4;i++)
                    for(int s=-1;s<=1;s+=2)
                        Strut(P(12.24+i*.76,.35,1.95*s),P(12.67+i*.76,1.79,1.95*s),X,.105,.23,Seal,1,1,drive:Mechanism.Slide);
                Box(18.86,22.58,.85,.11,.44,Black,-1.82,level:2,drive:Mechanism.Slide);
                Box(19.43,21.13,.91,.11,.15,signal,-1.96,level:2,drive:Mechanism.Slide);
                Box(18.88,21.5,2.8,.74,.1,Black,level:2,drive:Mechanism.Slide);
                Tube(24.67,25.1,.64,Black,z:.91,level:1);
                break;
            case "usp":
                // Mica. Long integral can and a low, uninterrupted top strap.
                Dock(30,16,2,1.87,4,.65);
                Shell(11.5,22.94,.76,1.84,1.48,c,tip:.86,drive:Mechanism.Slide);
                Box(12.56,22.22,2.13,1.33,.21,trim,level:1,drive:Mechanism.Slide);
                Tube(22.84,24.22,1.07,Black,z:.65);
                Tube(24.21,29.52,1.59,Iron,z:.65);
                Tube(24.36,25,1.65,Alloy,z:.65,level:1);
                Tube(29.5,30,1.67,trim,z:.65);
                Tube(30,30.05,.82,Black,z:.65,level:1);
                Ports(15.17,20,1.04,1.81,3,.42);
                break;
            case "deagle":
                // Anvil. Crown ridge, floating compensator and three hot vents.
                Dock(27.5,16,2.38,2.32,5.25,1.07);
                Shell(10.91,22.7,1.06,2.33,2.14,c,drive:Mechanism.Slide);
                Strut(P(13.4,3.29),P(22.64,3.29),X,1.21,.41,Plate,.6,1,drive:Mechanism.Slide);
                Shell(22.7,23.73,1.05,1.91,1.74,Seal);
                Shell(23.7,27.5,1.05,2.29,1.99,trim,tip:.89);
                Tube(27.45,27.61,1.15,Black,z:1.07,level:1);
                Ports(16.1,22.5,.62,2.31,3,.76,0x97552E);
                for(int i=0;i<3;i++)Box(24+i*1.09,24.62+i*1.09,2.97,1.27,.13,Black,level:1);
                break;
            case "arc":
                // Arc. A central emitter sits between independent diverging prongs.
                Dock(26.9,16,2.03,1.96,4.87,.95);
                Shell(11.6,18.2,.74,2.03,1.87,Iron);
                Tube(17.91,25.84,1,signal,z:.84);
                for(int j=-1;j<=1;j+=2)
                {
                    Strut(P(16.28,.97,1.15*j),P(26.9,1.1,1.74*j),X,.97,2.13,c,.42,drive:Mechanism.Cell,sides:8);
                    Box(18.55,23.55,1.14,.14,.21,signal,2.29*j,level:1,drive:Mechanism.Cell);
                }
                Disc(15.59,1.15,-2,-.33,1.31,Seal);
                Disc(15.59,1.15,-2.36,-.14,.78,signal);
                break;
            default:throw new InvalidOperationException(gun.Id);
        }
        double tail=gun.Id switch{"deagle"=>10.91,"arc"=>11.6,"usp"=>11.5,_=>11.45};
        var driven=gun.Id=="arc"?Mechanism.Fixed:Mechanism.Slide;
        double dz=gun.Id=="usp"?.76:1.04;
        switch(gun.Id)
        {
            case "glock":
                Shell(tail-.31,tail,dz,1.31,.87,Iron,level:1,drive:driven);
                Box(tail-.46,tail-.31,dz,1.08,.41,Black,level:1,drive:driven);
                Box(tail-.49,tail-.46,dz,.69,.1,trim,level:1,drive:driven);
                break;
            case "usp":
                Box(tail-.17,tail,dz,1.47,.84,Seal,level:1,drive:driven);
                for(int i=-1;i<=1;i++)Box(tail-.28,tail-.17,dz,.19,.52,i==0?signal:trim,i*.67,level:1,drive:driven);
                break;
            case "deagle":
                Shell(tail-.47,tail,dz,1.73,1.48,Seal,level:1,drive:driven);
                Strut(P(tail-.65,dz-.73),P(tail-1.55,dz+1.53),X,.69,.58,Alloy,1.16,1);
                Box(tail-1.85,tail-1.31,dz+1.39,.81,.21,Brass,level:2);
                break;
            case "arc":
                Tube(tail-.48,tail,1.4,Black,z:dz,level:1,drive:driven);
                Tube(tail-.55,tail-.48,1.09,0x327692,z:dz,level:1);
                Tube(tail-.62,tail-.55,.66,signal,z:dz,level:1);
                break;
        }
        double crown=Sight-1.42;
        for(int s=-1;s<=1;s+=2)
        {
            Box(12,13.27,crown+.04,.41,.58,Seal,.81*s,level:1);
            Box(11.9,11.99,crown+.26,.215,.23,signal,.81*s,level:2);
        }
        double fore=gun.Id=="usp"?21.65:gun.Id=="arc"?16.4:Mouth.Y-2.95;
        Box(fore,fore+1,crown,.38,.71,Seal,level:1);
        Box(fore-.12,fore,crown+.39,.17,.22,signal,level:2);
    }
}
