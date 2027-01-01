namespace CadDustLab;
internal static partial class WorldArt
{
    private sealed partial class Mesh
    {
        // Each row describes half a head from the bridge to the nape.
        // On the front, curved goggles share their silhouette with the hood.
        // A separate row extends forward for the peak of the patrol cap.
        public void CrewHead(V c,V x,V f,V u,int paint,int badge,bool medic,bool engineer,bool pilot)
        {
            ReadOnlySpan<(double a,double b)> profile=stackalloc (double,double)[]{
                (0,1),(.109,.997),(.31,.975),(.72,.86),(.91,.67),
                (1,.21),(.986,-.33),(.76,-.77),(.45,-.96),(0,-1)};
            Span<V> previous=stackalloc V[10];
            Span<V> current=stackalloc V[10];
            int main=pilot?0xD1DCDE:medic?0xE1E9E1:engineer?0xD47419:paint;
            int stripe=pilot?0x457FA5:medic?0x0B9B77:engineer?0xFEB437:0x575F67;
            int dark=0x171C24;
            for(int s=-1;s<=1;s+=2)
            {
                for(int row=0;row<14;row++)
                {
                    HeadRing cut=row switch
                    {
                        0=>new(-11.82,3.04,3.65,3.29),
                        1=>new(-9.18,3.58,4.52,5.25,-1.34),
                        2=>new(-7.12,4.38,4.98,5.92,-.94),
                        3=>new(-6.19,4.76,5.32,pilot?7.21:6.42,-.57),
                        4=>new(-5.83,4.98,5.55,pilot?7.65:6.99,-.48),
                        5=>new(-5.48,5.08,5.67,pilot?7.82:7.17,-.41),
                        6=>new(-3.38,5.13,5.82,pilot?7.98:7.28,-.04),
                        7=>new(-3.07,5.22,5.91,pilot?7.77:7.04,-.04),
                        8=>new(-2.51,5.38,6.12,6.64,.15),
                        9=>new(-2.17,5.51,6.29,6.79,.32),
                        10=>new(-.37,5.19,5.97,6.04,.26),
                        11=>new(1.38,4.36,5.06,4.84,.12),
                        12=>new(2.42,2.77,3.29,2.96,.07),
                        _=>new(2.82,.05,.05,.05)
                    };
                    for(int i=0;i<profile.Length;i++)
                    {
                        var (a,b)=profile[i];
                        double dx=a*cut.W,dy=b*(b<0?cut.Back:cut.Front);
                        double z=cut.H+Math.Max(0,b)*cut.Slope;
                        if(i<5)
                        {
                            if(!pilot&&row is >=3 and <=5)
                            {
                                z+=i switch{0=>1.15,1=>1,2=>-.1,4=>.39,_=>0};
                                if(i<=1)dy+=row==3?.38:.12;
                            }
                            if(row==2&&i<2)dy+=.78;
                            if(pilot&&row is 3 or 4 or 5)z-=.88*(1-a);
                            if(row>=8&&row<=10)z+=.51*(1-a);
                        }
                        if(row is 8 or 9&&i>=5)z-=.69*(1-b);
                        if(!pilot&&row>=9)
                        {
                            double crown=Math.Clamp((row-9)*.36,0,1);
                            if(!engineer)
                            {
                                z-=.68*crown;
                                dy-=.31*crown;
                                dx*=.977;
                            }
                            else
                            {
                                dx*=1.067;
                                if(i<=2||row==13)z+=.37*crown;
                            }
                        }
                        if(row is 1 or 2&&i>=4)dy*=.82;
                        if(row==2&&i>1&&i<=5)z+=.37*(a-.6);
                        if(row==1&&i<=2)dy+=.49;
                        if(row==7&&i<=4)z+=.29*b;
                        if(row==6&&i<=4)z+=.28*b;
                        if(pilot&&row>=8)
                        {
                            z+=.2;
                            if(i>=5){dy*=1.062;z-=.88*Math.Clamp((12-row)/4d,0,1);}
                        }
                        current[i]=c+x*(s*dx)+f*dy+u*z;
                    }
                    if(row==0){current.CopyTo(previous);continue;}
                    for(int i=0;i<profile.Length-1;i++)
                    {
                        V a=previous[i],b=previous[i+1],e=current[i+1],d=current[i];
                        V n=(b-a).Cross(d-a).Unit*(-s);
                        if(n.Dot(eye-a)<=0&&((e-d).Cross(e-b)*(-s)).Dot(eye-e)<=0)continue;
                        int color=row switch
                        {
                            1=>0x282E36,
                            2=>i<2?0x434958:0x303743,
                            3=>i<2?0x393F49:0x353B47,
                            4=>i<4?0x454954:0x242931,
                            5 or 7=>dark,
                            6 when i>=4=>pilot?paint:0x30363D,
                            6 when pilot=>i switch {0 or 1=>0x19334D,2=>0x132A47,_=>0x102032},
                            6 when engineer=>i switch {0 or 1=>0xBD5023,2=>0xEC7822,_=>0x9E3719},
                            6=>i switch {0 or 1=>0xE9920B,2=>0xF9A51C,_=>0xCA6B02},
                            8=>pilot?0x202B3E:0x292D36,
                            9=>pilot?stripe:engineer?0x673E26:0x29323D,
                            _ when medic&&i>=3=>i==3?0x388D7D:0x384551,
                            _ when engineer&&i>=4&&row==10=>0xB06421,
                            _=>pilot&&i<=1?paint:engineer&&i==2?stripe:main
                        };
                        double gain=row==6?1:Math.Clamp(.95+.22*n.Z-.11*n.X-.07*n.Y,.63,1.22);
                        int C(int v)=>Math.Clamp((int)(gain*(v&255)),0,255);
                        int shade=C(color>>16)<<16|C(color>>8)<<8|C(color);
                        shade=Coated(color,shade,n);
                        // Partition the cap itself. The cross cannot dip behind
                        // the curved surface at grazing angles or when split.
                        if(medic&&row is 10 or 11&&i<2)
                        {
                            double fraction=row==10?i==0?.23:.66:i==0?.83:.35;
                            V left=a+(d-a)*fraction,right=b+(e-b)*fraction;
                            Quad(a,b,right,left,row==10?shade:badge);
                            surfaces[^1].Finish=Finish.Enamel;
                            Quad(left,right,e,d,row==10?badge:shade);
                            surfaces[^1].Finish=Finish.Enamel;
                            continue;
                        }
                        if(row==2&&i is >=2 and <=4&&!pilot)
                        {
                            V l=a+(d-a)*(.51+(i-3)*.14),r=b+(e-b)*(.51+(i-2)*.14);
                            Quad(a,b,r,l,0x29323E);
                            surfaces[^1].Finish=Finish.Hood;
                            Quad(l,r,e,d,shade);
                            surfaces[^1].Finish=Finish.Hood;
                            continue;
                        }
                        Quad(a,b,e,d,shade);
                        surfaces[^1].Finish=row==6&&i<4?pilot?Finish.Flight:Finish.Amber:
                            row>=9?Finish.Enamel:row is 5 or 7?Finish.Seal:Finish.Hood;
                    }
                    if(row==9&&!pilot)
                    {
                        double reach=engineer?1.65:3.09;
                        V lastBase=default,lastTip=default;
                        for(int i=0;i<=4;i++)
                        {
                            double k=profile[i].a;
                            V inner=current[i]-u*.14;
                            V tip=inner+f*(reach*(1-k*k))-u*(engineer?.16:.64);
                            if(i>0)
                            {
                                V lip=u*.34;
                                int ink=engineer?stripe:medic?0x374850:0x434A57;
                                Mark(u,lastBase,inner,tip,lastTip,ink);
                                Mark(u*(-1),lastTip-lip,tip-lip,inner-lip,lastBase-lip,0x151F2B);
                                Mark((f+x*(s*k)).Unit,lastTip,tip,tip-lip,lastTip-lip,0x222934);
                            }
                            lastTip=tip;lastBase=inner;
                        }
                    }
                    current.CopyTo(previous);
                }
            }
        }
    }
}
