namespace CadDustLab;
internal static partial class WorldArt
{
    private static void CampusModel(Mesh m,int k,BaseView b,double time,bool close)
    {
        bool lab=Combat.LabSlot(k),east=b.East;
        V p=Combat.CampusPad(k),f=new(east?-1:1,0,0),r=Z.Cross(f);
        int white=east?0x87B7BF:0xC6D9E3,body=east?0x265969:0x395574,
            paint=east?0x32D8CA:0xFF813B,lamp=east?0x87FFF1:0xFFE0A0;
        const int carbon=0x142232,iron=0x586F81;
        if(lab)
        {
            // Alternating polarisation vanes are functional tier markers.
            int tier=b.Campus.Lab;
            var roof=p+Z*(117+14*tier);
            m.Round(roof-Z*10,roof+Z*5,f,51,51,white,.78);
            m.Round(roof+Z*5,roof+Z*11,f,34,34,carbon);
            m.Round(roof+Z*11,roof+Z*16,f,30,30,lamp,.7);
            for(int j=0;j<tier;j++)
            {
                V q=p+Z*(85+j*16);m.Round(q,q+Z*6,r,46,46,paint);
                m.Round(q+Z*6,q+Z*9,r,44,44,lamp);
            }
            int sides=east?3:4;
            for(int j=0;j<sides;j++)
            {
                double a=(j+.5)*Math.Tau/sides;
                V d=new(Math.Cos(a),Math.Sin(a),0),u=Z.Cross(d);
                var low=p+d*72+Z*14;var high=p+d*61+Z*91;
                m.Part(low,high,u,12,10,white,.78);
                m.Part(low+d*10,high+d*7,u,6,2,body,.78);
                if(close)m.Part(low+d*13+Z*6,high+d*10-Z*11,u,2,1,lamp);
                if(east)m.Part(high,roof+d*47+Z*19,u,8,7,iron,.12);
            }
            if(!close)return;
            for(int j=0;j<3;j++)
            {
                double a=j*Math.Tau/3+time*.56;
                V d=new(Math.Cos(a),Math.Sin(a),0);
                m.Part(roof+d*22+Z*15,roof+d*30+Z*38,Z.Cross(d),6,4,white,.5);
            }
            foreach(int s in new[]{-1,1})
            {
                var screen=p+f*(52*s)+Z*46;
                m.Part(screen-r*23,screen+r*23,Z,11,2,carbon);
                m.Part(screen-r*19+f*(2*s),screen+r*19+f*(2*s),Z,7,1,0x71DFEF);
            }
            return;
        }

        // Assembly hall. Roll-up door, gantry rails and paired vents.
        var face=p+f*88;
        m.Part(face+Z*14,face+Z*88,r,49,3,carbon);
        for(int j=0;j<7;j++)
        {
            var a=face+f*4+Z*(21+j*10);
            m.Part(a-r*42,a+r*42,Z,4.2,2,j==4?paint:iron);
        }
        foreach(int s in new[]{-1,1})
        {
            var q=p+r*(65*s);
            m.Part(q-f*94+Z*97,q+f*106+Z*97,Z,14,10,white);
            m.Part(q+f*92+Z*3,q+f*92+Z*95,r,10,12,white,.7);
            m.Part(q+f*104+Z*46,q+f*104+Z*85,r,3,2,lamp);
            m.Part(q-f*70+Z*109,q+f*61+Z*109,Z,3,8,paint);
            if(!close)continue;
            for(int j=-2;j<=2;j++)
            {
                var leg=q+f*(j*34)+r*(s*11);
                m.Part(leg+Z*16,leg+Z*91,f,6,5,white);
                m.Part(leg+Z*20+r*(s*5),leg+Z*51+r*(s*5),f,3,2,body);
            }
            var vent=p-f*54+r*(s*30)+Z*125;
            m.Round(vent,vent+Z*30,r,16,16,iron);
            m.Round(vent+Z*25,vent+Z*31,r,17,17,paint);
            m.Round(vent+Z*31,vent+Z*33,r,12,12,carbon);
        }
        if(b.Campus.Works==2)
        {
            var top=p+Z*127;
            m.Round(top,top+Z*14,f,34,34,carbon,.7);
            var d=new V(Math.Cos(time),Math.Sin(time),0);
            m.Part(top+Z*22-d*41,top+Z*22+d*41,Z,6,7,white);
            m.Part(top+Z*29-d*37,top+Z*29+d*37,Z,1,6,lamp);
        }
    }

    private static IEnumerable<Patch> SitePad(BaseView b,int k,V eye,double time)
    {
        var p=Combat.CampusPad(k)+Z*1.1;
        V x=new(1,0,0),y=new(0,1,0);
        bool lab=Combat.LabSlot(k);
        int paint=b.East?0x61EADB:0xFF923E;
        var m=new Mesh(eye,-8900-k);
        var c=b.Campus;
        bool active=c.Construction==(lab?Purchase.Lab:Purchase.Works);
        int a=lab?72:102,d=lab?70:82;
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
        {
            var q=p+x*(i*a)+y*(j*d);
            m.Part(q-x*(i*37),q,Z,1,4,paint);
            m.Part(q-y*(j*36),q,Z,1,4,paint);
            if(!active)continue;
            var top=q+Z*(4+c.Progress*133);
            m.Part(q,top,x,3,3,0x647D8B);
            m.Part(top,top-x*(i*a),Z,1.4,1.4,paint);
            m.Part(top,top-y*(j*d),Z,1.4,1.4,paint);
            m.Part(q,top-x*(i*a),y,1,1,0x95AEBC);
        }
        if(active&&c.Progress>.05)
        {
            double progress=c.Progress;
            m.Part(p,p+Z*(3+15*Math.Min(1,progress*4)),x,a-4,d-4,0x354854,.94);
            for(int j=0;j<4;j++)
            {
                double stage=Math.Clamp((progress-.3-j*.14)*7,0,1);
                if(stage<=0)break;
                var panel=p+Z*(18+24*j);
                m.Part(panel,panel+Z*(22*stage),x,a-13,d-12,j%2==0?0x415767:0x273945,.97);
                m.Part(panel+Z*(22*stage),panel+Z*(22*stage+2),x,a-11,d-11,j<3?0x7794A0:paint);
            }
            if(progress>.9)
                m.Part(p+Z*115,p+Z*123,x,a-14,d-15,paint,.68);
        }
        if(lab)
        {
            m.Round(p,p+Z,x,32,32,0x31435B);
            m.Round(p+Z,p+Z*2,x,24,24,paint);
            m.Round(p+Z*2,p+Z*3,x,18,18,0x253448);
        }
        else for(int i=-1;i<=1;i++)
        {
            V m1=p+x*(i*26);
            m.Part(m1-y*20-x*9,m1+x*12,Z,1.2,4,paint);
            m.Part(m1+y*20-x*9,m1+x*12,Z,1.2,4,paint);
        }
        return m.Sorted();
    }
}
