namespace CadDustLab;

internal static partial class WorldArt
{
    // One assembly for the live first-person camera, field actors and the bench.
    private static void Hardware(Mesh mesh,WeaponMesh plan,V origin,V along,V right,
        Module parts)
    {
        const int carbon=WeaponMesh.Black,iron=WeaponMesh.Iron,rim=WeaponMesh.Alloy,
            seal=WeaponMesh.Seal,silver=WeaponMesh.Plate;
        int accent=plan.Collective?0x58F7DE:0xFF8438;
        var up=right.Cross(along);
        if((parts&Mounts.Magnifiers)!=0)
        {
            int power=(parts&Module.Scope4)!=0?4:(parts&Module.Scope3)!=0?3:2;
            V start=origin+along*14.64+up*plan.LensLine;
            double length=3+power*2.85;
            V At(double d)=>start+along*d;
            void Coat(double a,double b,double radius,int colour,double end=1)=>
                mesh.Round(At(a),At(b),right,radius,radius,colour,end,true);
            mesh.Bevel(At(.26)-up*2.79,At(length-1.11)-up*2.79,right,1.56,.54,iron);
            for(int i=0;i<2;i++)
            {
                V q=At(i==0?1.95:length-2.21);
                mesh.Bevel(q-up*1.08,q-up*4.25,right,1.41,.84,seal,1.15);
                mesh.Round(q+right*1.47-up*2.4,q+right*1.71-up*2.4,up,.41,.41,silver);
            }
            Coat(-.36,-.29,.62,0x217B8E);Coat(-.29,-.18,.97,0x184961);
            Coat(-.18,0,1.29,carbon);Coat(0,.61,1.61,rim);
            Coat(.61,.95,1.64,accent);Coat(.95,2.14,1.61,iron,.87);
            Coat(2.14,length-3.23,1.37,seal);
            if(power==2)
                mesh.Bevel(At(1.58),At(length-1.02),right,1.63,1.51,iron,.91);
            else
            {
                V dial=At(length*.47);
                mesh.Round(dial+up*1.04,dial+up*2.19,along,.81,.81,iron,1,true);
                mesh.Round(dial+up*2.19,dial+up*2.41,along,.88,.88,rim,1,true);
                mesh.Round(dial-right,dial-right*1.91,up,1,1,iron,.74,true);
            }
            double bell=1.48+(power-2)*.28;
            Coat(length-3.23,length-1.17,1.37,rim,bell/1.37);
            Coat(length-1.17,length-.81,bell,accent);
            Coat(length-.81,length,bell,seal);
            Coat(length,length+.09,bell*.74,0x235378);
        }
        if((parts&Mounts.Barrels)!=0)
        {
            V tip=origin+along*plan.Mouth.Y+up*plan.Mouth.Z+right*plan.Mouth.X;
            double radius=plan.Pistol?.91:1.55;
            V At(double d)=>tip+along*d;
            double end=Mounts.Extension(parts);
            mesh.Round(At(-.45),At(.49),right,radius*1.05,radius*1.05,rim,1,true);
            if((parts&Module.Precision)!=0)
            {
                mesh.Round(At(.49),At(1.06),right,radius,radius,accent,1,true);
                mesh.Round(At(1.06),At(end),right,radius,radius,iron,.78,true);
            }
            else
            {
                mesh.Bevel(At(.49),At(end),right,radius,radius,iron);
                for(int i=0;i<3;i++)
                {
                    var q=At(.84+.53*i);
                    mesh.Part(q+up*radius,q+up*(radius+.08),along,.16,radius*.61,carbon);
                }
            }
            mesh.Round(At(end),At(end+.03),right,radius*.64,radius*.64,carbon,1,true);
        }
        if((parts&Module.SupportGrip)!=0)
        {
            V saddle=origin+along*plan.Rest.Y+up*(plan.Rest.Z+.29);
            mesh.Bevel(saddle-along*2.7,saddle+along*3.4,right,1.53,.81,iron);
            mesh.Bevel(saddle,saddle-along*1.47-up*4.34,right,1.16,1.21,seal,.83);
            mesh.Part(saddle+along*3,saddle-along*1.49-up*4.18,right,1.14,.55,rim);
            mesh.Bevel(saddle-along*1.4-up*3.96,saddle-along*1.49-up*4.62,right,1.12,1,accent);
        }
        if((parts&Module.Tempo)!=0)
        {
            V seat=origin+along*plan.FeedPoint.Y+up*plan.FeedPoint.Z;
            mesh.Bevel(seat+up*1.56,seat-up*.15,right,plan.FeedWidth,1.61,iron,.83);
            for(int s=-1;s<=1;s+=2)
            {
                V q=seat+right*(s*plan.FeedWidth*.96);
                mesh.Part(q-along*1.42+up*1.05,q+along*1.44+up*1.05,right,.16,.29,accent);
            }
        }
    }
}
