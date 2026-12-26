namespace CadDustLab;

internal static partial class WorldArt
{
    // One barrel assembly for the tripod in the field and the gunner's view.
    private static void RailGun(Mesh body,V pad,V d,V side,double size,int light,bool close)
    {
        V At(double y,double z=0,double x=0)=>pad+(d*y+Z*z+side*x)*size;
        body.Bevel(At(-16),At(26),side,8*size,9*size,0x293F56);
        body.Bevel(At(-7),At(19),side,8.35*size,9.34*size,0x47667B);
        body.Bevel(At(19),At(23),side,8.69*size,9.5*size,0x132235);
        body.Round(At(25),At(36),side,7.15*size,7.15*size,0x172535,.91);
        body.Round(At(36),At(50.5),side,5.5*size,5.5*size,0x7596A8,.91);
        body.Round(At(50.4),At(59),side,6.52*size,6.52*size,0x213449,1.08);
        body.Round(At(59),At(61.5),side,7.13*size,7.13*size,light);
        body.Round(At(61.47),At(63.3),side,7.12*size,7.12*size,0x182535,.91);
        if(!close)return;
        body.Round(At(63.31),At(63.54),side,4.41*size,4.41*size,0x090E1B);
        body.Round(At(47),At(49.3),side,5.63*size,5.63*size,0x30546F);
        body.Round(At(46.4),At(47.12),side,5.74*size,5.74*size,light);
        body.Round(At(27),At(31.3),side,8.38*size,8.38*size,0x51677C,.92);
        body.Bevel(At(-18),At(-16),side,6.6*size,7.63*size,0x7B99AC);
        body.Bevel(At(-18.46),At(-18),side,4.9*size,5.65*size,0x152636);
        body.Part(At(-18.65,2.1),At(-18.46,2.1),side,3.3*size,.96*size,light);
        body.Bevel(At(-12,9.31),At(16,9.31),side,4.9*size,1.14*size,0x152636);
        for(int i=0;i<5;i++)
        {
            double x=11-i*4.05;
            body.Part(At(x,10.64),At(x+2,10.64),side,3.76*size,.32*size,i==0?light:0x708C9C);
        }
        for(int n=-1;n<=1;n+=2)
        {
            body.Part(At(-2,1.13,8.51*n),At(13,1.13,8.51*n),side,.23*size,3.3*size,0x213041);
            for(int i=0;i<4;i++)body.Part(At(i*3,1.13,8.8*n),At(i*3+1.65,1.13,8.8*n),
                side,.32*size,2.46*size,i==0?light:0x6E90A1);
        }
    }

    private static readonly Lazy<ScreenPolygon[]> StationView=new(()=>
    {
        V eye=new(0,-29,25.9),right=new(1,0,0),d=new(0,1,0);
        var body=new Mesh(eye,-5840,pivot:d*15);
        for(int s=-1;s<=1;s+=2)
        {
            V pad=right*(s*18);
            RailGun(body,pad,d,right,1,0x69FFE2,true);
            V cradle=pad-Z*12;
            body.Bevel(cradle-d*8,cradle+d*14,right,10.4,4.83,0x273A52);
            V shield=pad+right*(12*s)+d*14;
            body.Bevel(shield-Z*17,shield+Z*14,d,4.7,9,0x1C3348,.72);
            body.Bevel(shield-Z*14-d*2.7,shield+Z*12-d*2.7,d,2.4,8.33,0x698798,.75);
            body.Part(shield+Z*8-d*4.8,shield+Z*10-d*4.8,d,.77,5.77,0xFFA452);
        }
        V Project(V p)=>new(p.X*586/(p.Y-eye.Y),(p.Z-eye.Z)*586/(p.Y-eye.Y),0);
        var result=new List<ScreenPolygon>();
        foreach(var face in body.Sorted(true))
        {
            var poly=face.Points.Select(Project).ToArray();
            poly=Clip(poly,p=>p.Y+450);
            poly=Clip(poly,p=>800-Math.Abs(p.X));
            if(poly.Length>=3)result.Add(new(poly,face.Color));
        }
        return result.ToArray();
    });

    internal static void MountedView(List<ScreenPolygon> list,CombatSnapshot game)
    {
        var p=game.Calls;
        var s=(p.Left&1)==0?1:-1;
        V tip=new(115*s,-164,0);
        if(game.Flash)
        {
            list.Add(new(new[]{tip+new V(-61,5,0),tip+new V(-17,20,0),tip+new V(-s*36,79,0),
                tip+new V(25,27,0),tip+new V(65,-5,0),tip-new V(0,46,0)},0x57E5DA));
            list.Add(new(new[]{tip+new V(-33,4,0),tip+new V(-9*s,48,0),tip+new V(28,7,0),tip-new V(0,36,0)},0xEBFFF8));
        }
        foreach(var face in StationView.Value)
        {
            var center=face.Points[0];
            if(game.Recoil<=0||s*center.X<=0||s*center.X>290){list.Add(face);continue;}
            var kick=new V(s*game.Recoil*3,-game.Recoil*12,0);
            var vertices=new V[face.Points.Length];
            for(int i=0;i<vertices.Length;i++)vertices[i]=face.Points[i]+kick;
            ViewModels.AddPanel(list,new(vertices,face.Color));
        }
    }
}
