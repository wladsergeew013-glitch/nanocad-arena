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
        if((parts&Module.VerticalGrip)!=0)
        {
            V root=origin+along*plan.VerticalRoot.Y+up*plan.VerticalRoot.Z;
            V Drop(double d)=>root-up*d;
            mesh.Bevel(root-along*2.59,root+along*2.63,right,1.67,.88,iron);
            mesh.Bevel(Drop(.3),Drop(1.47),right,1.66,1.69,seal,.83);
            if(plan.Collective)
            {
                // A servo couples to the weapon directly, with two outer return struts.
                mesh.Bevel(Drop(1.21),Drop(5.43),right,1.05,1.06,carbon,.81);
                mesh.Round(Drop(1.32),Drop(4.64),right,1.56,1.46,accent,.89,true);
                for(int j=0;j<3;j++)
                    mesh.Round(Drop(1.55+j*1.14),Drop(1.78+j*1.14),right,1.66,1.53,seal,.98,true);
                for(int s=-1;s<=1;s+=2)
                {
                    V arm=along*s;
                    mesh.Bevel(Drop(.63)+arm*1.93,Drop(4.93)+arm*1.39,right,1.78,.69,silver,.65);
                    mesh.Bevel(Drop(4.91)+arm*1.39,Drop(5.84)+arm*.35,right,1.18,.5,rim,.8);
                    V bearing=Drop(.52)+right*(s*1.72);
                    mesh.Round(bearing,bearing+right*(s*.28),up,.62,.62,rim);
                }
                mesh.Round(Drop(4.52),Drop(5.22),right,1.53,1.53,seal,.89);
                mesh.Bevel(Drop(5.52),Drop(5.99),right,1.11,1.11,iron,.84);
            }
            else
            {
                mesh.Round(Drop(1.17),Drop(8.46),right,1.38,1.53,seal,1,true);
                mesh.Bevel(Drop(1.38),Drop(2.07),right,1.55,1.69,accent,.88);
                for(int j=0;j<5;j++)
                    mesh.Round(Drop(2.48+j*1.09),Drop(3.19+j*1.09),right,1.52,1.62,iron,.96);
                mesh.Round(Drop(7.98),Drop(8.81),right,1.53,1.69,iron,1.19,true);
                mesh.Round(Drop(8.79),Drop(9.14),right,1.81,1.96,seal,.85,true);
                for(int s=-1;s<=1;s+=2)
                {
                    var bolt=root+right*(s*1.67)-along*1.12;
                    mesh.Round(bolt,bolt+right*(s*.19),up,.5,.5,rim);
                    mesh.Bevel(Drop(2.04)+right*(s*1.46),Drop(7.98)+right*(s*1.46),along,.63,.24,seal);
                    mesh.Part(Drop(2.52)+right*(s*1.73),Drop(3.83)+right*(s*1.73),along,.29,.08,accent);
                }
            }
        }
        if((parts&Module.SupportGrip)!=0)
        {
            V saddle=origin+along*plan.Rest.Y+up*(plan.Rest.Z+.29);
            mesh.Bevel(saddle-along*2.7,saddle+along*3.4,right,1.53,.81,iron);
            mesh.Bevel(saddle,saddle-along*1.47-up*4.34,right,1.16,1.21,seal,.83);
            mesh.Part(saddle+along*3,saddle-along*1.49-up*4.18,right,1.14,.55,rim);
            mesh.Bevel(saddle-along*1.4-up*3.96,saddle-along*1.49-up*4.62,right,1.12,1,accent);
        }
        if((parts&Module.Drum)!=0)
        {
            // The drum replaces the original box and attaches at its receiver.
            // Machine weapons seat a plasma rotor under their arm connector.
            bool cell=plan.Collective;
            V root=origin+along*plan.FeedRoot.Y+up*plan.FeedRoot.Z;
            V hub=root-up*(cell?3.62:6.25)+along*(cell?.31:1.04);
            double r=cell?3.47:4.63;
            mesh.Bevel(root+up*.76,hub,right,1.54,2.02,iron,1.12);
            mesh.Bevel(root,root-up*1.52,right,1.79,2.18,cell?silver:seal);
            mesh.Round(hub-right*2.85,hub+right*2.85,up,r,r,carbon,1,true);
            for(int i=-1;i<=1;i+=2)
            {
                V P(double d)=>hub+right*(d*i);
                void Band(double from,double to,double size,int color)=>
                    mesh.Round(P(from),P(to),up,r*size,r*size,color,1,true);
                Band(1.62,2.31,1.035,cell?0x129EAB:iron);
                Band(2.31,2.65,1.045,cell?accent:rim);
                Band(2.65,3.01,1.01,cell?0xC6E0E6:seal);
                Band(3.01,3.10,.83,cell?0x10556A:iron);
                Band(3.10,3.16,.60,carbon);
                Band(3.16,3.33,.39,cell?accent:rim);
                Band(3.33,3.40,.23,cell?0xE2FFFF:seal);
                for(int k=0;k<8;k++)
                {
                    double a=k*Math.PI/4;
                    V axis=along*Math.Cos(a)+up*Math.Sin(a);
                    mesh.Part(P(3.14)+axis*r*.65,P(3.14)+axis*r*.89,right,.078,.27,cell||k<3?accent:rim);
                }
            }
        }
        else if((parts&Module.Extended)!=0)
        {
            V foot=origin+along*plan.FeedPoint.Y+up*plan.FeedPoint.Z;
            bool cell=plan.Collective;
            V axis=up*(-1)+along*(cell?0:Math.Clamp((plan.FeedPoint.Y-plan.FeedRoot.Y)*.08,-.29,.43));
            double reach=plan.Pistol?2.36:cell?4.7:3.34;
            V End(double d)=>foot+axis*d;
            double width=cell?Math.Clamp(plan.FeedWidth,1.7,2.5):1.47;
            double depth=plan.Pistol?1.49:2.08;
            mesh.Bevel(End(-1.26),End(reach),right,width,depth,cell?0xC0DDE4:iron,.94);
            mesh.Bevel(End(-.91),End(-.31),right,width+.15,depth+.13,seal);
            mesh.Bevel(End(reach-.59),End(reach-.27),right,width+.08,depth+.12,accent);
            mesh.Bevel(End(reach-.27),End(reach+.42),right,width+.2,depth+.21,carbon,.94);
            for(int i=-1;i<=1;i+=2)
            {
                V side=right*(i*width);
                mesh.Part(End(-.22)+side,End(reach-.67)+side,right,.08,depth*.72,seal);
                for(int k=-1;k<=1;k++)
                {
                    V inset=side*1.08+along*(k*depth*.4);
                    mesh.Part(End(.02)+inset,End(reach-.91)+inset,right,.06,.17,cell?accent:k==1?WeaponMesh.Brass:rim);
                }
            }
        }
        else if((parts&Module.Tempo)!=0)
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
