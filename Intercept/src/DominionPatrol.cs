namespace CadDustLab;
internal static partial class WorldArt
{
    private const int FieldCloth=0x344152,Strap=0x232B36,Fabric=0x514F4D,
        CombatWhite=0xEDE1C6,Boot=0x222731,Faceplate=0x0C2039,ShellPlate=0x506178;

    // Project local decals on the actual plates. Their vertices travel with the
    // limb through walking, a throw, field work and third-person replays.
    private static void Squadron(Mesh m,V c,V r,V up,double scale,V normal)
    {
        for(int j=0;j<2;j++)
        {
            V a=c+r*((j*1.65-1.6)*scale)-up*(1.07*scale);
            V b=a+r*1.32*scale;
            var lean=(up*2.35+r*1.28)*scale;
            m.Mark(normal,a,b,b+lean,a+lean,CombatWhite);
        }
    }

    private static void Stencil(Mesh m,V c,V r,V up,V f,int id,double scale)
    {
        // Seven-segment stencil cut from two independent shoulder digits.
        r=r*(-1);
        ReadOnlySpan<byte> table=stackalloc byte[]{63,6,91,79,102,109,125,7,127,111};
        for(int i=0;i<2;i++)
        {
            int k=Math.Abs(id%100),mask=table[i==0?k/10:k%10];
            V q=c+r*((i-.5)*2.02*scale);
            for(int j=0;j<7;j++)
            {
                if((mask&(1<<j))==0)continue;
                bool h=j is 0 or 3 or 6;
                V centre=q+r*((h?0:j<3?.69:-.69)*scale)+up*((j switch{0=>1.2,3=>-1.2,6=>0,1 or 5=>.6,_=>-.6})*scale);
                V a=r*((h?.72:.18)*scale),b=up*((h?.18:.55)*scale);
                m.Mark(f,centre-a-b,centre+a-b,centre+a+b,centre-a+b,CombatWhite);
            }
        }
        var tag=c-up*(2.5*scale);
        m.Part(tag-up*.62*scale,tag+up*.62*scale,r,1.98*scale,.18,Joint);
        for(int j=-1;j<2;j++)
        {
            V a=tag+f*.23+r*(j*1.25-.64)*scale-up*.5*scale,b=a+(up+r*.67)*scale;
            m.Mark(f,a,b,b+r*.62*scale,a+r*.62*scale,Hazard);
        }
    }

    private static void DominionTorso(Mesh m,ActorView actor,V hip,V chest,V neck,V head,
        V x,V f,V u,int paint,bool light,bool fine)
    {
        bool engineer=actor.Engineer,medic=actor.Medic,pilot=actor.Class==Specialty.Pilot;
        int accent=actor.Hit?paint:medic?Porcelain:engineer?SignalYellow:pilot?0x9CC8ED:paint;
        V C(double side,double outwards,double up)=>chest+x*side+f*outwards+u*up;
        var spine=chest-hip;
        m.Bevel(hip-Z*4,hip+spine*.6,x,7.6,5.9,FieldCloth,1.03);
        m.Bevel(hip+spine*.35,chest+u*3,x,7.45,5.25,Strap,1.37);
        m.Bevel(hip-u*.5,hip+u*3.2,x,8.94,6.53,Boot);
        m.Part(hip+f*6.66,hip+f*6.66+u*2.96,x,2.44,.45,AlloyEdge);
        m.Round(chest-u,neck+u*6,x,3.8,4,Joint);
        if(light)
        {
            // Bare textile sleeves, load-bearing webbing, asymmetric guard
            // and a short radio replace the rigid breastplate.
            m.Bevel(C(0,5,-12),C(0,5,1.5),x,7.7,2.4,0x444348,1.12);
            m.Round(C(0,0,.3),C(0,.3,5.23),x,8.61,7.46,paint,.84,true);
            m.Round(C(0,.86,2.61),C(0,.84,3.98),x,7.85,7.66,0xF77431,.98,true);
            m.Bevel(C(0,.4,4.7),C(0,.8,6.5),x,6.48,6.55,0xFF8A3E,.92);
            for(int s=-1;s<=1;s+=2)
            {
                m.Part(C(s*5,7.3,-12),C(s*7,6,3),x,1.27,1.03,Fabric);
                m.Part(C(s*6.34,7.8,-3),C(s*6.34,7.7,-1.12),x,1.62,1.04,AlloyEdge);
            }
            for(int i=-1;i<=1;i++)
            {
                var a=C(i*4.97,7.7,-12.24);
                m.Bevel(a,a+u*6.5,x,2.33,1.58,Fabric);
                m.Part(a+f*1.52+u*2.65,a+f*1.52+u*5.87,x,2.22,.42,0x716C61);
                if(fine)m.Part(a+f*1.88+u*1.54,a+f*1.88+u*4.22,x,.58,.34,Strap);
            }
            if(fine)Stencil(m,C(-2.2,7.65,-2.36),x,u,f,actor.Id,.93);
            if(!medic&&!engineer)
            {
                m.Bevel(C(0,-8,-11),C(0,-8,3),x,6,3.21,Strap);
                m.Bevel(C(0,-10,-9),C(0,-10,1.6),x,4.7,2,Fabric);
                if(pilot)FlightWeb(m,C(0,-13.68,-4.21),x,f,u);
                else m.Part(C(0,-12,-6),C(0,-12,-4),x,4,.37,accent);
            }
            V a1=C(6.6,-7.2,0);
            m.Part(a1-u*5,a1+u*5,x,1.6,1.9,Boot);
            m.Part(a1+u*4,a1+u*(pilot?9:19),x,.27,.27,Strap);
        }
        else
        {
            // Medium issue: protective neck yoke, split lobes, arm bands.
            m.Bevel(C(0,2,-14),C(0,2,2),x,8.4,6.9,0x793A29,1.33);
            m.Bevel(C(0,3,-10),C(0,3,3),x,8.88,6.96,paint,1.21);
            m.Bevel(C(0,1,1.6),C(0,1.8,5.51),x,10.69,7.4,Joint,.79);
            m.Bevel(C(0,1.3,4.75),C(0,1.4,6.1),x,9.2,7.63,CombatWhite,.91);
            for(int s=-1;s<=1;s+=2)
            {
                m.Bevel(C(.48*s,12.19,-1.7),C(8.7*s,9.63,4.8),f,1.03,1.87,CombatWhite,.87);
                m.Bevel(C(3.9*s,7.0,-17.5),C(4.5*s,7.7,-11),x,3.52,2.04,Fabric);
                m.Part(C(4.1*s,9.8,-16.3),C(4.1*s,9.8,-12),x,1,.35,Strap);
                if(fine)m.Part(C(4.1*s,10.2,-14.5),C(4.1*s,10.2,-12.9),x,.85,.23,AlloyEdge);
            }
            Cuirass(m,C(0,11.86,-4.24),x,f,u,paint,actor.Id,false);
            m.Bevel(C(0,12.41,-2.62),C(0,10.87,-.37),x,2.52,1.36,CombatWhite,1.16);
            m.Bevel(C(0,-10.11,-13),C(0,-10.22,7),x,8.38,4.77,Strap);
            m.Bevel(C(0,-11.2,5.2),C(0,-11.2,9),x,8.84,4.76,ShellPlate,.78);
            m.Bevel(C(0,-13,-10.6),C(0,-13,4),x,7.71,2.9,Ballast);
            m.Part(C(0,-15.99,-7),C(0,-15.99,-4.35),x,7.22,.29,paint);
            if(fine)for(int j=-1;j<=1;j++)
                m.Part(C(j*3,-16.15,-1),C(j*3,-16.15,2.86),x,.78,.28,Hazard);
        }
        m.Section(1);
        TacticalHelmet(m,actor,head,x,f,u,paint,light);
        m.Section(0);
    }
    private static void PatrolLimb(Mesh m,ActorView actor,V join,V elbow,V wrist,V thigh,V knee,V ankle,V x,V f,
        V up,int side,int paint,bool light,bool fine)
    {
        V outward=x*side,arm=elbow-join,fore=wrist-elbow,leg=knee-thigh,shin=ankle-knee;
        int patch=actor.Hit?paint:actor.Medic?Porcelain:actor.Engineer?SignalYellow:
            actor.Class==Specialty.Pilot?0x609BC1:paint;
        m.Round(join-arm*.16,elbow+arm*.14,x,4.52,4.63,FieldCloth,.82);
        m.Section(2);
        m.Round(elbow-fore*.11,wrist,x,3.8,4.14,FieldCloth,.68);
        m.Round(wrist-fore*.2,wrist,x,3.2,3.22,Boot,.87);
        m.Section(0);
        m.Round(thigh-leg*.12,knee+leg*.14,x,4.72,5.08,light?FieldCloth:ShellPlate,.78);
        m.Section(3);
        m.Round(knee-shin*.12,ankle,x,3.95,4.26,FieldCloth,.71);
        LandingBoot(m,ankle,knee,x,f,side,light);
        m.Section(0);
        V pouch=thigh+leg*.43+outward*4.12;
        m.Round(thigh+leg*.35,thigh+leg*.47,x,4.78,5.14,Boot);
        if(side>0)
        {
            m.Bevel(pouch-Z*3.48,pouch+Z*3.58,f,3.78,2.06,Fabric);
            m.Part(pouch+outward*2.17,pouch+outward*2.17+Z*2.37,f,2.95,.49,0x776F61);
            if(fine)m.Part(pouch+outward*2.6-Z*1.56,pouch+outward*2.6+Z*.85,f,.77,.21,Strap);
        }
        V pad=join+outward*1.54;
        if(light)
        {
            // Light-duty sleeves carry one task-specific band and a narrow cap.
            m.Round(join+arm*.31,join+arm*.48,x,4.91,5,patch,.96);
            if(side<0||actor.Medic||actor.Engineer||actor.Class==Specialty.Pilot)
            {
                m.Bevel(pad-up*3.17,pad+up*2.7,x,4.73,5.7,patch,.96);
                m.Bevel(pad+up*2.6,pad+up*4.92,x,4.51,5.52,patch,.62);
                V badge=pad+outward*4.91;
                if(actor.Medic)
                {
                    CrossBadge(m,badge,f,2.6,Surgical);
                    CrossBadge(m,pad+f*5.79,x,2.31,Surgical);
                }
                else if(actor.Engineer)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        var a=badge+f*(2.5*j-1.11)-up*2.29;
                        m.Mark(outward,a,a+f*1.28,a+f*3.12+up*4.31,a+f*1.84+up*4.31,Joint);
                    }
                }
                else Squadron(m,badge,f,up,1.08,outward);
            }
            m.Round(knee+f*2.51,knee+f*5.25,x,3.61,4.12,Boot,.89,true);
            m.Round(knee+f*5.06,knee+f*6.34,x,3.22,3.68,FieldCloth,.81,true);
            m.Section(3);
            m.Round(ankle-shin*.46,ankle-shin*.37,x,3.51,4.28,Boot,.94);
            m.Part(ankle-shin*.54+outward*3.7,ankle-shin*.39+outward*3.65,f,1.13,.37,AlloyEdge);
            m.Section(0);
            m.Round(thigh+leg*.14,thigh+leg*.26,x,5.15,5.31,FieldCloth,.95);
            m.Section(2);
            m.Bevel(elbow+fore*.11,elbow+fore*.49,x,3.67,4.25,FieldCloth,1.05);
            m.Round(elbow+fore*.6,elbow+fore*.78,x,3.84,3.99,Strap,.91);
            m.Section(3);
            m.Round(knee+shin*.51,knee+shin*.65,x,3.91,4.14,Boot);
            m.Part(ankle-shin*.32+f*3.87,ankle-shin*.22+f*3.87,x,1.18,.43,Hazard);
            return;
        }
        m.Bevel(pad+arm*.5,pad+arm*.24,x,5.26,5.77,paint,1.18);
        Pauldron(m,pad+up*.8,x,f,up,side,paint,false);
        m.Section(2);
        m.Bevel(elbow+fore*.11,wrist-fore*.21,x,4.43,4.81,paint,.82);
        for(int j=0;j<2;j++)
            m.Round(elbow+fore*(.45+j*.17),elbow+fore*(.55+j*.17),x,4.32-j*.18,4.71-j*.18,CombatWhite,.98);
        m.Section(0);
        m.Bevel(thigh+leg*.14,knee-leg*.19,x,5.27,5.76,ShellPlate,.92);
        m.Section(3);
        m.Bevel(ankle-shin*.12,knee+shin*.13,x,3.89,4.46,ShellPlate,1.26);
        m.Bevel(knee+f*2.67+shin*.24,knee+f*2.92-shin*.17,x,3.88,2.21,Joint,1.08);
        m.Stamp(knee+f*6.92,x,Z,f,CombatWhite,0xAEA89D,stackalloc (double,double)[]{
            (-3.81,-.6),(-2.31,-4.21),(1.72,-4.56),(3.86,-1.61),(3.71,2.65),(1.54,4.76),(-2.44,4.39),(-3.87,2.26)},.19,1.2);
        for(int i=-1;i<=1;i+=2)m.Round(knee+f*6.77+x*(i*2.29),knee+f*7.16+x*(i*2.29),x,.32,.32,Fabric);
        m.Section(0);
        m.Bevel(thigh+leg*.14+outward*3.36+f*1.17,thigh+leg*.52+outward*3.94+f*1.11,x,2.44,4.74,paint,.72);
        m.Section(3);
        m.Part(ankle-shin*.73+f*3.36,ankle-shin*.21+f*4.46,x,1.84,.93,Ballast,.86);
        m.Part(ankle-shin*.54+f*4.91,ankle-shin*.32+f*4.63,x,.68,.38,Hazard);
    }
}
