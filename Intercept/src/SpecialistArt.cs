namespace CadDustLab;
internal static partial class WorldArt
{
    // Team colours remain on helmet optics, sleeves, the rib cage and
    // knees. Shoulder silhouette and backpack communicate the field role.
    private const int Porcelain=0xE2F0EE,Surgical=0x1AAC79,SignalYellow=0xFFB32C;
    private const int SlateGuard=0x1C2A3A,Titanium=0x748C99;
    private static void CrossBadge(Mesh m,V center,V horizontal,double radius,int color)
    {
        V w=horizontal*radius,h=Z*radius;
        m.Quad(center-w-h*.34,center+w-h*.34,center+w+h*.34,center-w+h*.34,color);
        m.Quad(center-w*.34-h,center+w*.34-h,center+w*.34+h,center-w*.34+h,color);
    }

    private static void RolePlate(Mesh m,ActorView actor,V join,V front,V right,int sign,bool fine)
    {
        V side=right*sign;
        V pad=join+side*(actor.IsCt?3.7:1.75)+Z*(actor.IsCt?-.3:1.4);
        int color=actor.Hit?0xFFCE94:actor.Medic?Porcelain:SignalYellow;
        double w=actor.IsCt?6.25:7.85,d=actor.IsCt?7.4:9.25;
        int team=actor.IsCt?0x25C6BB:0xE65825;
        if(actor.Medic)
        {
            m.Bevel(pad-Z*5,pad+Z*3,right,w,d,color,.98);
            m.Bevel(pad+Z*3,pad+Z*7.9,right,w,d,color,.55);
            m.Bevel(pad-Z*6.2,pad-Z*4.9,right,w+.2,d+.3,Surgical);
            V tip=pad+side*(w+.15);
            CrossBadge(m,tip,front,3.8,0x098961);
            CrossBadge(m,pad+front*(d+.19)-Z*.7,right,3.12,0x078964);
            if(fine)
            {
                m.Part(pad+side*2.7+Z*5,pad+side*2.7+Z*7.9,right,.82,d*.63,team);
                m.Part(pad-front*d-Z*4,pad-front*d+Z*2,right,3.2,.7,Surgical);
            }
        }
        else
        {
            // Squared impact guards. The diagonal dark bands can be read
            // from either shoulder when a weapon covers the chest.
            m.Bevel(pad-Z*6,pad+Z*1,right,w,d,SlateGuard,1.08);
            m.Bevel(pad-Z*3,pad+Z*4,right,w*1.07,d*1.05,color,.98);
            m.Bevel(pad+Z*4,pad+Z*8.6,right,w*1.04,d*1.03,color,.72);
            V plate=pad+side*(w*1.075)+Z*.25;
            for(int j=-1;j<=1;j++)
            {
                V q=plate+front*(j*3.4);
                m.Part(q-front*1.3-Z*3,q+front*1.3+Z*3,front,.83,.3,SlateGuard);
            }
            if(fine)
            {
                m.Part(pad+front*(d+.55)-Z*2,pad+front*(d+.48)+Z*2,right,3.6,.6,SlateGuard);
                m.Part(pad+front*(d+1.15)-Z*.55,pad+front*(d+1.15)+Z*.55,right,2.4,.15,team);
                m.Part(pad+Z*8.7-front*4,pad+Z*8.7+front*4,right,1.2,.52,SlateGuard);
            }
        }
    }

    private static void FieldGuard(Mesh m,ActorView actor,V knee,V lower,V f,V r,double reach,bool fine)
    {
        // Follow the moving knee and shin even in a crouch.
        V center=knee+f*reach;
        int plate=actor.Hit?0xFFCE94:actor.Medic?Porcelain:SignalYellow;
        int stripe=actor.Medic?Surgical:SlateGuard;
        double w=reach>=8?5.5:actor.IsCt?3.5:4.2;
        m.Bevel(center-Z*3.4,center+Z*3.65,r,w,1.98,plate,.82);
        if(!fine)return;
        m.Part(center+f*2.01-Z*.94,center+f*2.01+Z*.38,r,w*.71,.18,stripe);
        V shin=center+(lower-knee)*.52-f*(reach*.17);
        m.Part(center-Z*2.9,shin,r,w*.88,1.51,actor.Medic?Surgical:SlateGuard,.63);
    }

    private static void MedicCase(Mesh m,ActorView actor,V basePoint,V f,V r,bool fine)
    {
        V pack=basePoint-f*13;
        m.Bevel(pack,pack+Z*21,r,10.8,6.6,SlateGuard,.96);
        m.Bevel(pack+Z,pack+Z*19.9,r,10,7,Porcelain);
        m.Bevel(pack+Z*16.5,pack+Z*20,r,10.4,7.3,Surgical);
        V panel=pack-f*7.3+Z*9.5;
        CrossBadge(m,panel,r,5.8,0x058464);
        for(int s=-1;s<=1;s+=2)
        {
            V tank=pack+r*(s*10.4);
            m.Round(tank+Z*2,tank+Z*21,r,3.07,3.3,Titanium,.9);
            m.Round(tank+Z*4,tank+Z*17,r,3.18,3.4,Porcelain);
            m.Round(tank+Z*10,tank+Z*14,r,3.35,3.56,Surgical);
            if(fine)
            {
                m.Round(tank+Z*21,tank+Z*22.2,r,1.8,1.8,0x7CFAC9);
                m.Part(panel+r*(s*8.2)-Z*6,panel+r*(s*8.2)+Z*6,r,.62,.45,Titanium);
            }
        }
        if(fine)m.Part(pack-r*4+Z*21,pack+r*4+Z*21,f,1.25,1.38,SlateGuard);
    }

    private static void FieldHelmet(Mesh m,ActorView actor,V head,V f,V r,V up,bool fine)
    {
        int trim=actor.Medic?Surgical:SlateGuard;
        int cap=actor.Hit?0xFFCE94:actor.Medic?Porcelain:SignalYellow;
        if(!actor.IsCt)
        {
            // Brim above the orange visor and reinforced temple attachments.
            m.Bevel(head-up*2.5,head-up*.8,r,8.05,9.25,trim);
            m.Bevel(head-up*.8,head+up*3.5,r,8,8.9,cap,.66);
            if(actor.Engineer)
            {
                m.Bevel(head+f*2-up*1.9,head+f*2-up*.6,r,8.6,9.8,cap,.93);
                m.Part(head-f*6+up*3.2,head+f*5+up*3.2,r,1.3,.77,SlateGuard);
            }
        }
        else
        {
            V roof=head+Z*(actor.Suit==0?1:0);
            m.Bevel(roof-Z*3,roof+Z*1.5,r,actor.Suit==0?7:10.1,7.7,cap,.78);
            m.Part(roof-f*5+Z,roof+f*4+Z,r,1.7,.91,trim);
        }
        if(!fine)return;
        double size=actor.IsCt&&actor.Suit!=0?9.8:7.6;
        for(int s=-1;s<=1;s+=2)
        {
            V ear=head+r*(s*size)-up*3;
            m.Round(ear-r*(s*.9),ear+r*(s*.93),f,3.6,3.65,SlateGuard,.91);
            m.Round(ear+r*(s*.93),ear+r*(s*1.36),f,2.23,2.23,cap);
            if(actor.Medic)CrossBadge(m,ear+r*(s*1.42),f,1.82,0x128665);
        }
    }
}
