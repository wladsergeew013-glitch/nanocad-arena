namespace CadDustLab;
internal static partial class WorldArt
{
    private static void Extras(Mesh m,V center,int unit,bool east,double course,Mount rig,Rig equipment,Pods poses,bool near,bool tagSockets)
    {
        const int carbon=0x101C29,shadow=0x26374A,ceramic=0xD5DFE6;
        int plate=east?0x32898B:0x52769D,stripe=east?0x51F6DC:0xFF883E;
        V f=Hardpoint.Direction(course,0),side=Z.Cross(f);
        V At(int slot)=>center+Hardpoint.Turn(Hardpoint.Center(unit,east,slot),course);
        if(equipment.Main.Grade>1&&unit==2&&east)
        {
            for(int j=0;j<equipment.Main.Grade;j++)
            {
                V q=center+f*29+Z*3+side*(4*(j-(equipment.Main.Grade-1)*.5));
                m.Part(q,q+f*2,side,1.1,1.1,stripe);
            }
        }
        else if(equipment.Main.Grade>1)
        {
            for(int k=0;k<equipment.Main.Grade;k++)
            {
                double d=4+k*5;
                var a=center+rig.Local(-d,0,10);
                m.Part(a,a+rig.Up*(4+2*k),rig.Along,1.4,10,k==0?stripe:ceramic,.75);
            }
        }
        if(equipment.Armor.Kind!=0)
        {
            if(tagSockets)m.SurfaceId=4;
            bool light=equipment.Armor.Kind==1;
            double width=unit switch{1=>east?26:19,2=>east?25:25,3=>12,_=>east?28:16};
            double height=unit switch{1=>1,2=>east?9:0,3=>0,_=>east?5:12};
            // Preserve the armor silhouette at the detail threshold. Only trim paint.
            int n=light?2:4;
            for(int k=-1;k<=1;k+=2)
            {
                V outward=side*k;
                for(int j=0;j<n;j++)
                {
                    double size=unit==4&&!east?5:unit==3?7:9;
                    V a=center+outward*width+Z*height+f*((j-(n-1)*.5)*size*1.72);
                    if(light)
                    {
                        m.Part(a-f*22+Z*7,a+f*6,f.Cross(Z),3,3,carbon,.45);
                        m.Part(a+Z*3,a-f*12+Z*13,outward,2,5,0x68E2E9,.14);
                    }
                    else
                    {
                        m.Part(a-Z*7,a+Z*6-outward*2,f,size,6.6,shadow,.94);
                        m.Part(a+outward*6-Z*6,a+outward*4+Z*6,f,size*.86,3.8,plate,.88);
                        if(near)m.Part(a+outward*8+Z*1,a+outward*8+Z*3,f,size*.85,1,j%2==0?ceramic:stripe,.88);
                    }
                }
            }
            V front=At(4);
            m.Part(front-f*8-Z*5,front+f*5+Z*3,side,unit==4&&!east?9:14,4,light?0x63DFF5:ceramic,.64);
            for(int j=0;j<equipment.Armor.Grade;j++)
                m.Part(front+f*4+side*(j*4-4),front+f*8+Z*2+side*(j*4-4),side,1.1,2,stripe);
        }
        if(Rig.Bastion(unit,east))return;
        for(int i=1;i<=3;i++)
        {
            Part p=equipment.At(i);if(p.Kind==0)continue;
            if(tagSockets)m.SurfaceId=i;
            var pose=poses.At(i);
            V pivot=At(i);
            var d=Hardpoint.Direction(course+pose.Yaw,pose.Pitch);
            var y=Hardpoint.Direction(course+pose.Yaw+Math.PI*.5,0);
            var z=d.Cross(y);
            V P(double along,double off=0,double h=0)=>pivot+d*along+y*off+z*h;
            int c=p.Kind==1?0xFFB756:p.Kind==2?0xBA8BFF:0x5DDFFF;
            V brace=i==3?pivot-Z*10+f*7:pivot-side*(i==1?8:-8)+(unit==3?Z*7:Z*(-4));
            m.Part(brace,pivot,f,7,5,carbon,.7);
            if(unit==2&&east)
            {
                m.Round(pivot-y*6,pivot+y*6,d,8,7,carbon,1,near);
                var outer=y*(i==1?1:-1);
                m.Round(pivot+outer*6,pivot+outer*7,d,6,6,ceramic,.88);
                m.Round(pivot+outer*7,pivot+outer*7.5,d,3,3,c,.85);
            }
            m.Round(P(-9),P(6),y,8,7,plate,.83);
            m.Part(P(-7,0,4),P(4,0,5),y,6,3,ceramic,.68);
            m.Part(P(4),P(7),y,7,6,shadow,.87);
            if(p.Kind==1)
            {
                m.Round(P(6),P(20),y,4.6,4.6,carbon,.87);
                m.Round(P(17),P(20),y,4.6,4.6,c);
                m.Round(P(20),P(23),y,4,4,shadow,.78);
                if(near)m.Round(P(-1,-9),P(-1,9),z,4.8,4.8,stripe);
            }
            else if(p.Kind==2)
            {
                m.Part(P(5),P(31),y,2.4,1.7,c,.6);
                for(int k=-1;k<=1;k+=2)
                {
                    m.Part(P(5,4*k),P(29,3*k),y,2,4.3,carbon,.7);
                    m.Part(P(9,4*k),P(17,4*k),y,2.3,4.8,plate,.87);
                    m.Part(P(25,3*k),P(27,3*k),y,2.1,3.6,c);
                }
            }
            else
            {
                m.Part(P(-4),P(14),y,8,7,shadow,.93);
                for(int k=-1;k<=1;k+=2)
                {
                    m.Round(P(14,3.5*k),P(16,3.5*k),y,3,3,c,.72);
                    m.Part(P(-4,7*k,2),P(9,7*k,3),y,2,5,ceramic,.84);
                }
            }
            if(near)for(int j=0;j<p.Grade;j++)
                m.Part(P(-6+j*4,0,8),P(-4+j*4,0,8),y,4,1,c);
            if(pose.Pulse>0)
            {
                double span=Hardpoint.Span(p.Kind);
                m.Round(P(span),P(span+14*pose.Pulse),y,6,6,c,.03);
            }
        }
    }
}
