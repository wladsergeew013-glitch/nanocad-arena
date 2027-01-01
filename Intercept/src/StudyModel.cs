namespace CadDustLab;

internal static partial class WorldArt
{
    // All studies are fixed illustrations. Cache projected geometry, never a
    // mutable game state, a mouse position or the player's personal equipment.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int Id,bool East),ScreenPolygon[]> specimens=new();
    internal static ScreenPolygon[] Specimen(int index,bool east)
        =>specimens.GetOrAdd((index,east),key=>
        {
            var art=StudyModel(key);
            foreach(var face in art)
                for(int j=0;j<face.Points.Length;j++)face.Points[j]+=new V(523,134,0);
            return art;
        });

    private static ScreenPolygon[] StudyModel((int Id,bool East) key)
    {
        int id=key.Id;
        bool east=key.East;
        const int carbon=0x172638,slate=0x3D5872,white=0xE2EEEF,steel=0x8BA5B9;
        V x=new(1,0,0),y=new(0,1,0);
        int tint=east?0x25E7CF:0xFF8335,glow=east?0x93FFF2:0xFFE09A;
        V eye=(id switch{
            4 or 5 or Tech.Guidance=>new V(-1,-.28,.19),
            7 or 8 or Tech.Autopilot=>new V(.81,-.74,.47),
            13 or Tech.FactoryReserve=>new V(east?-1:1,-.48,.46),
            18=>new V(.35,-1,.16),
            _=>new V(.62,-1,.35)}).Unit;
        ScreenPolygon[] Profile(IEnumerable<Patch> parts)=>KitArt.Profile(parts,eye,380,123);
        if(id==Tech.ContactFuse)return FieldGearProfile(4,east,365,110,2);
        if(id==Tech.Guidance)return Profile(DisplayWeapon(WeaponMesh.Icebreaker,eye*480,.23,east));
        if(id is 4 or 5)
            return Profile(DisplayWeapon(Combat.Kits[id==4?"kite":"orion"],eye*480,.23,east));
        if(id is 7 or 8 or Tech.Autopilot)
            return Profile(Vehicle(eye*450,east,id==8?3:id==7?2:1,default,0,0,.4));
        if(id==18)
        {
            IEnumerable<Patch> Infantry()
            {
                for(int s=-1;s<=1;s++)
                {
                    var p=x*(s*72)+y*(s==0?-3:0)+Z*64;
                    var actor=new ActorView(s+4,p,east,s*.43,0,false)
                    {Suit=s==0?2:1,Kit=s==0?"cyclone":s<0?"galil":"kite",Heading=Math.PI-s*.37+(s==0?-.41:0)};
                    foreach(var part in Soldier(actor,eye*460,null))yield return part;
                }
            }
            return Profile(Infantry());
        }
        if(id is 3 or 15 or 16)
            return FieldGearProfile(id==3?0:id==15?1:2,east,358,125,1);
        if(id is 13 or Tech.FactoryReserve)
        {
            int k=Combat.CampusSlot(east,id==13);
            var team=new BaseView(east,1,0,0,0,0,default,0){Campus=new(2,2,null,0)};
            var m=new Mesh(Combat.CampusPad(k)+eye*640,-5103);
            foreach(var wall in Combat.CampusBody(east,id==13,2))
            {
                var span=(wall.High-wall.Low)*.5;
                var c=wall.Low+span;
                m.Part(c-Z*span.Z,c+Z*span.Z,x,span.X,span.Y,wall.Tint);
            }
            CampusModel(m,k,team,.4,true);
            return Profile(m.Sorted(true));
        }
        var model=new Mesh(eye*680,-5104);
        void Plate(V p,double w,double d,double h,int c,double bevel=0)
            =>model.Housing(p,x,Z,w,d,h,Math.Min(3,d*.27),c,bevel);
        void Ring(V p,double height,double r,int c,double taper=1)
            =>model.Round(p,p+Z*height,x,r,r,c,taper,true);
        if(id is 9 or 10 or 11)
        {
            DrawEmplacement(model,default,east,id==10?1.14:2.34,1,tint,false,true);
            if(id==10)
            {
                for(int i=0;i<3;i++)
                {
                    V p=x*(47+i*9)+Z*(48+i*14);
                    model.Part(p,p+x*18,y,3,1.8,white,.71);
                    model.Part(p+x*5-y*8,p+x*5+y*8,x,3,1.6,tint);
                }
            }
            else if(id==11)
            {
                for(int j=0;j<3;j++)
                {
                    V p=x*(37+j*14)+Z*(65+j*7);
                    model.Round(p,p+x*15+Z*7,y,2,2,glow,.21);
                    model.Round(p+x*15+Z*7,p+x*22+Z*10,y,1.6,1.6,tint,.66);
                }
            }
        }
        else if(id is 0 or 1 or 2 or 17)
        {
            // Angled, overlapping armour with exposed fasteners and impact core.
            int panels=id==17?3:id+1;
            for(int j=panels-1;j>=0;j--)
            {
                V q=x*(j*23)+y*(j*7)+Z*(j*5);
                Plate(q,46,9,47,carbon,1);
                Plate(q-y*5,42,5,43,j==0?steel:slate,.75);
                for(int s=-1;s<=1;s+=2)
                {
                    Plate(q+x*(15*s)-y*8,6,2,37,tint);
                    model.Bevel(q+x*(17*s)-y*4-Z*20,q-y*4-Z*33,y,5,6,steel,.74);
                    for(int t=-1;t<=1;t+=2)
                    {
                        V p=q+x*(16*s)-y*9-Z*(14*t);
                        model.Round(p,p-y*.9,x,1.87,1.87,carbon);
                        model.Round(p-y*.89,p-y*1.35,x,.91,.91,white);
                    }
                }
                Plate(q-y*9,21,5,40,slate,.7);
                if(id==17)
                {
                    Plate(q-y*12,18,2,6,white);Plate(q-y*12.01,6,2,18,white);
                }
                else for(int n=0;n<3;n++)for(int s=-1;s<=1;s+=2)
                {
                    V p=q-y*12+Z*(7-n*8);
                    model.Part(p+x*(8*s)+Z*4,p,y,1,1.8,n<panels?glow:carbon);
                }
            }
        }
        else if(Tech.IsInfluence(id))
        {
            int stacks=id==Tech.InfluenceI?1:2;
            for(int j=0;j<stacks;j++)
            {
                V c=x*(j*27)+Z*(j*7)+y*(j*4);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<3;i++)
                    {
                        V q=c-Z*(i*11);
                        model.Bevel(q+x*(18*s)+Z*8,q,y,5,4.7,0x714327);
                        model.Part(q+x*(18*s)+Z*8-y*5,q-y*5,y,1.3,4,0xFFBE49);
                        model.Part(q+x*(18*s)+Z*9-y*6.35,q+Z-y*6.35,y,.45,1.3,0xFFEFB8);
                    }
                }
            }
        }
        else if(id is 19 or 20)
        {
            for(int j=-2;j<=(id==20?3:0);j++)
            {
                V p=x*(j*14)+y*(j*j*.95);
                Ring(p,5,6.1,carbon);Ring(p+Z*4,2,6.3,glow);
                Ring(p+Z*6,20,5.63,east?0x306B84:0xB6944C);
                Ring(p+Z*25,4,5.63,steel,east?.9:.65);
                Ring(p+Z*29,13,east?5.1:3.71,east?glow:tint,east?.9:.05);
                Plate(p+Z*10-y*6,15,2,7,slate);
                Plate(p+Z*10-y*7.3,7,1,4,white);
                if(east)Ring(p+Z*42,3,5.2,carbon,.71);
            }
        }
        else
        {
            for(int j=0;j<=(id==14?2:id==12?1:0);j++)
            {
                V p=x*(j*38)+y*(j%2*13);
                int signal=id==6?glow:0x6BDAFF;
                Ring(p,3,19,steel);Ring(p+Z*3,6,17,carbon,.78);
                Ring(p+Z*8,31,11,slate);
                for(int k=0;k<4;k++)Ring(p+Z*(11+k*6),3,12,signal);
                for(int k=0;k<4;k++)
                {
                    double a=Math.Tau*k/4;
                    V d=x*Math.Cos(a)+y*Math.Sin(a),at=p+d*13.4;
                    model.Bevel(at+Z*7,at+Z*40,d,2.4,3.8,white);
                    model.Part(at+d*2.7+Z*10,at+d*2.7+Z*26,d,.5,1.78,tint);
                }
                Ring(p+Z*38,4,17,steel,.81);Ring(p+Z*42,3,12,carbon,.64);Ring(p+Z*45,2,8,signal);
            }
        }
        return Profile(model.Sorted(true));
    }
}
