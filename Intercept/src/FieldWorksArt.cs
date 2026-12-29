namespace CadDustLab;
internal static partial class WorldArt
{
    // One plinth, two silhouettes. The Dominion uses twin magazine caddies and
    // a panoramic visor. The Collective's lens floats between scanning vanes.
    private static void StationModel(Mesh m,V p,int side,bool active,double time,bool close)
    {
        bool east=side<0;
        V x=new(1,0,0),y=new(0,1,0);
        const int carbon=0x14283B,alloy=0x8197A9,white=0xD6E4E8;
        int paint=east?0x24BFAE:0xF97336;
        int lamp=active?0x71FFBD:0xB05945;
        int casing=east?0x28485D:white;
        m.Round(p+Z*10,p+Z*15,x,25,25,carbon,.91);
        m.Round(p+Z*15,p+Z*18,x,22,22,paint);
        m.Round(p+Z*18,p+Z*23,x,19,19,alloy,.78);
        m.Part(p+Z*32,p+Z*39,x,15,15,paint);
        m.Round(p+Z*45,p+Z*50,x,17,17,carbon);
        double turn=active?.48*Math.Sin(time*1.6):0;
        var front=new V(Math.Sin(turn),Math.Cos(turn),0);
        var right=front.Cross(Z);
        var hub=p+Z*60;
        for(int k=-1;k<=1;k+=2)
        {
            var rack=p+x*(k*23);
            if(east)
            {
                var joint=rack+x*(k*7)+Z*51;
                var tip=rack+x*(k*3)+Z*(79+(active?3*Math.Sin(time*2.7):0));
                m.Part(rack-x*(k*11)+Z*27,joint,y,6,4,carbon);
                m.Part(joint,tip,y,11,6,casing,.55);
                m.Part(joint+x*(k*6),tip+x*(3*k),y,6,1.3,paint,.45);
                m.Part(tip-Z*6,tip,y,4,3,lamp,.35);
            }
            else
            {
                m.Part(rack+Z*20,rack+Z*45,x,8,12,carbon);
                m.Part(rack+Z*39,rack+Z*58,x,10,14,paint,.76);
                m.Part(rack+Z*57,rack+Z*61,x,8,11,casing);
                if(close)for(int j=-1;j<=1;j++)
                {
                    var q=rack+x*(8.1*k)+y*(j*7);
                    m.Round(q+Z*23,q+Z*35,y,2.4,1.6,alloy);
                    m.Round(q+Z*35,q+Z*39,y,2.4,1.6,0xF8BA51,.25);
                }
            }
            var face=front*k;
            var center=hub+face*19;
            if(east)
            {
                m.Round(center-face*6,center+face*4,right,11,11,carbon,.91);
                m.Round(center+face*4,center+face*6,right,7,7,lamp,.64);
                if(close)m.Round(center+face*6,center+face*6.4,right,3,3,0xFFFFFF);
            }
            else
            {
                m.Part(center-face*9,center+face*3,Z,7,17,carbon,.84);
                m.Part(center+face*3,center+face*4,Z,2,12,lamp);
            }
            // Cross and coloured status strip are readable from either approach.
            V badge=p+y*(k*16)+Z*33;
            m.Part(badge-Z*10,badge+Z*10,x,11,1.5,carbon);
            m.Part(badge+y*(k*2)-Z*8,badge+y*(k*2)+Z*8,x,2.4,1,lamp);
            m.Part(badge+y*(k*2)-Z*2,badge+y*(k*2)+Z*2,x,8,1.2,lamp);
            if(close)
            {
                var rail=p+y*(k*25);
                m.Part(rail+Z*3,rail+Z*9,x,15,1,carbon);
                m.Part(rail+y*(1.3*k)+Z*5,rail+y*(1.3*k)+Z*7,x,active?10+3*Math.Sin(time*4):4,.65,lamp);
            }
        }
        m.Round(p+Z*68,p+Z*74,x,22,20,casing,.79);
        m.Round(p+Z*74,p+Z*76,x,12,12,carbon);
        m.Part(p+Z*76,p+Z*77,x,8,2,lamp);
        m.Part(p+Z*76,p+Z*77.1,x,2,8,lamp);
    }

    private static void GateModel(Mesh m,V wall,bool shut,bool close)
    {
        var mid=wall+new V(0,105,0);
        V x=new(1,0,0),y=new(0,1,0);
        for(int k=-1;k<=1;k+=2)
        {
            var frame=mid+x*(k*13);
            m.Part(frame+Z*83,frame+Z*89,y,30,1.1,0x182637);
            m.Part(frame+x*(k*1.25)+Z*85,frame+x*(k*1.25)+Z*88,y,23,.9,shut?0xFF9953:0x63FFBE);
            if(!close||!shut)continue;
            var panel=mid+x*(k*6.6);
            for(int j=0;j<4;j++)
            {
                var p=panel+Z*(7+18*j);
                m.Part(p,p+Z*13,y,37,.9,j%2==0?0x566C7A:0x415767);
            }
            for(int j=-1;j<=1;j+=2)
            {
                var p=panel+y*(j*26)+x*(k*1.5);
                m.Part(p+Z*7,p+Z*74,y,5,1.2,0x203245);
                for(int row=0;row<3;row++)
                    m.Part(p-y*5+x*(k*1.5)+Z*(31+9*row),p+y*5+x*(k*1.5)+Z*(35+9*row),x,.65,2.1,0xFFBA59);
            }
        }
    }

    private static void GunportModel(Mesh m,V pivot,V muzzle,int side,bool close,bool live)
    {
        V dir=(muzzle-pivot).Unit;
        int team=side<0?0x50F6E2:0xFF9843;
        var lateral=dir.Cross(Z).Unit;
        m.Part(pivot-dir*9,pivot+dir*11,lateral,13,9,0x25374A,.82);
        m.Round(pivot+dir*10,muzzle,Z,4.1,4.1,0x182737,.86);
        m.Round(muzzle-dir*10,muzzle-dir*6,Z,5,5,team);
        m.Round(muzzle-dir*5,muzzle,Z,5,5,0x576F84);
        m.Round(muzzle,muzzle+dir*.4,Z,3,3,0x0C1726);
        if(!close)return;
        V rear=new(-side,0,0),across=new(0,1,0);
        V panel=pivot+rear*18;
        int ready=live?0x90FFD6:0xDA5837;
        m.Part(panel-Z*10,panel+Z*10,across,15,2,0x0C1928);
        var glass=panel+rear*2.2;
        m.Part(glass-Z*6,glass+Z*7,across,12,.5,live?0x1C5367:0x262F3C);
        // Lit brackets, central dot, two handles and a separate power strip.
        var marker=glass+rear*.72;
        m.Part(marker-Z,marker+Z,across,1,.28,ready);
        m.Part(marker-Z*9,marker-Z*7,across,8,.28,live?team:ready);
        for(int k=-1;k<=1;k+=2)
        {
            var handle=panel+across*(18*k);
            m.Part(handle-Z*11,handle+Z*5,across,2.1,2.7,0x263344);
            m.Part(handle+Z*5,handle+Z*8,across,2.1,2.7,team);
            var corner=marker+across*(8*k);
            m.Part(corner-Z*2,corner+Z*3,across,.8,.28,ready);
            m.Part(corner-across*(1.9*k)+Z*2,corner-across*(1.9*k)+Z*3.4,across,2,.28,ready);
            V cap=pivot+lateral*(11*k);
            m.Part(cap-dir*6,cap+dir*9,lateral,3,5,team,.8);
            var point=pivot+new V(14*side,k*43,0);
            m.Part(point-Z*7,point+Z*6,new V(0,1,0),9,1,0x122336);
            for(int i=-1;i<=1;i++)
            {
                var vent=point+new V(side*1.5,0,4*i);
                m.Part(vent-Z,vent+Z,new V(0,1,0),6,.7,i==1?team:0x5C7688);
            }
        }
    }
}
