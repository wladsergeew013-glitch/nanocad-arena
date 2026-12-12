namespace CadDustLab;
internal static partial class WorldArt
{
    // Camera space. Closed, shaded rings use the character mesh renderer.
    // The palm and distal segments are occluded by the casing. Only the
    // near edge of the gauntlet is drawn in front of it.
    internal static IEnumerable<Patch> Sleeve(bool compact,double span,double drop,bool near)
    {
        var m=new Mesh(default,-6100);
        V At(double x,double y,double z)=>new(430+x*1.72,z*290,-309+y*1.65);
        V side=new(1,0,0);
        const int joint=0x172636, suit=0x244364, enamel=0x3E719C, rim=0x81B1CA;
        double z=compact?1.66:1.88;
        V wrist=At(-span+16,-drop-76,z);
        V elbow=At(-251,-171,z*.42);
        V palm=At(-span*.5,-drop-16,z*1.08);
        V forearm=wrist-elbow;
        V Band(double t)=>elbow+forearm*t;
        if(!near)
        {
            // Short sections maintain depth order between the sleeve and rim.
            void BandMesh(double a,double b,double r,int c,double tip)=>
                m.Round(Band(a),Band(b),side,r,r,c,tip,true);
            BandMesh(.22,.62,109,suit,.86);
            BandMesh(.62,.72,94,enamel,.98);
            BandMesh(.72,.76,92,rim,.97);
            BandMesh(.76,.79,89,joint,.97);
            BandMesh(.79,.87,86,0xC0733C,.97);
            BandMesh(.87,.89,83,0xFFDE91,.97);
            BandMesh(.89,1,77,joint,.81);
            m.Round(wrist-forearm*.11,palm,side,70,68,0x304866,.96,true);
            m.Round(palm,At(25,-drop+5,z*1.12),Z,47,63,0x1B293D,.75);
            for(int i=0;i<4;i++)
            {
                double d=z+(i*.116-.02);
                V a=At(-12,-drop-12,d), b=At(span*.77,-drop-5,d);
                m.Round(a,b,Z,16,16,0x213246,.91);
                m.Round(b,At(span+5,-20,d),side,14,14,joint,.85);
            }
        }
        else
        {
            V root=At(-span+10,-drop-38,z+.015);
            V bend=At(-span+8,-drop-6,z+.074);
            V edge=At(-span+3,-drop+8,z+.138);
            V axis=(edge-bend).Unit;
            m.Round(wrist-forearm*.055,root,side,74,71,0x233447,.96,true);
            m.Round(root-(bend-root)*.18,bend,side,64,58,0x294B68,.71,true);
            m.Round(bend-axis*11,edge,side,46,42,0x3D6B95,.77,true);
            m.Round(edge-axis,edge+axis*10,side,36,35,0x547EA0,.84,true);
            m.Round(edge+axis*10,edge+axis*17,side,29,28,0x78A0C2,.45);
        }
        foreach(var face in m.Sorted())yield return face;
        if(!near)yield break;
        // A short, curved inlay faces the viewer on the upper edge of the
        // cuff. Open ends avoid a cap obscuring the wrist at oblique angles.
        V outwards=(default(V)-wrist).Unit;
        V normal=(outwards-forearm.Unit*outwards.Dot(forearm.Unit)).Unit;
        V across=forearm.Unit.Cross(normal);
        for(int i=0;i<5;i++)
        {
            V Brim(int s,double t)
            {
                double a=(s-2.5)*.406;
                return Band(t)+(normal*Math.Cos(a)+across*Math.Sin(a))*87;
            }
            Patch Rim(double lo,double hi,int color)=>new(new[]{Brim(i,lo),Brim(i+1,lo),Brim(i+1,hi),Brim(i,hi)},color);
            yield return Rim(.803,.906,0x18283E);
            yield return Rim(.871,.904,i==2?0x53789A:0x264664);
            yield return Rim(.828,.863,i==2?0xFFDC97:0xEE9640);
        }
    }

    // Separate right-hand pose for sidearms. All sections share a single
    // wrist axis. The near thumb covers only the edge of the palm.
    internal static IEnumerable<Patch> SoloGauntlet(bool near)
    {
        var m=new Mesh(default,-6101);
        V At(double x,double y,double z)=>new(373+x,z*290,-258+y);
        V side=new(1,0,0);
        const int recess=0x172637, glove=0x2F516F, cap=0x4C799F, light=0x70A8CD;
        var wrist=At(31,-120,.992);
        var elbow=At(119,-207,.752);
        var axis=wrist-elbow;
        V Band(double t)=>elbow+axis*t;
        if(!near)
        {
            void Ring(double a,double b,double r,int tint,double tip=1)=>
                m.Round(Band(a),Band(b),side,r,r*.94,tint,tip,true);
            Ring(-.2,.46,110,glove,.91);
            Ring(.46,.61,102,cap,.94);
            Ring(.61,.65,95,light);
            Ring(.65,.81,97,recess,.93);
            Ring(.81,1,89,0x203D59,.82);
            // The back of the hand is continuous from cuff to knuckles.
            var palm=At(14,-80,1.052);
            m.Round(Band(.81),palm,side,75,63,0x1B324A,.95,true);
            m.Round(palm,At(1,-63,1.22),side,72,48,glove,.73,true);
            m.Round(At(40,-88,1.01),At(36,-31,1.09),side,38,35,cap,.82,true);
            for(int i=0;i<3;i++)
            {
                double d=1.198-i*.026;
                var a=At(36,-72-22*i,d);var b=At(-38,-73-20*i,d);
                m.Round(a,b,Z,14,26,glove,.97);
                m.Round(b,At(-45,-76-19*i,d-.093),side,14,12,recess,.82);
            }
        }
        else
        {
            var a=At(19,-109,.977);
            var b=At(-22,-81,1.016);
            var c=At(-45,-59,1.086);
            m.Round(a+(a-b)*.51,b,side,51,39,0x233F5F,.80,true);
            m.Round(b+(a-b)*.17,c,side,36,32,glove,.74,true);
            m.Round(c+(b-c)*.08,c+(c-b)*.25,side,26,23,cap,.87,true);
            m.Round(c+(c-b)*.25,c+(c-b)*.48,side,22,20,0x5E8FB6,.63,true);
            m.Round(b+(c-b)*.09,b+(c-b)*.24,side,34,30,0x203D59,.93,true);
            // One raised armour plate with a small enamel inset.
            var u=At(22,-106,.899);var v=At(-8,-92,.928);
            m.Part(u,v,Z,18,14,0x264664,.82);
            m.Part(u+Z*10,v+Z*10,Z,5,14,cap,.72);
        }
        foreach(var face in m.Sorted())yield return face;
        if(near)yield break;
        // Narrow light band across the visible arc, with an open centre.
        V gaze=(default(V)-wrist).Unit;
        V normal=(gaze-axis.Unit*gaze.Dot(axis.Unit)).Unit;
        V across=axis.Unit.Cross(normal);
        for(int i=0;i<6;i++)
        {
            V Point(int s,double t)
            {
                double a=(s-3)*.417;
                return Band(t)+(normal*Math.Cos(a)+across*Math.Sin(a))*95;
            }
            Patch Strip(double lo,double hi,int color)=>new(new[]{Point(i,lo),Point(i+1,lo),Point(i+1,hi),Point(i,hi)},color);
            yield return Strip(.699,.823,0x142539);
            yield return Strip(.718,.795,i is 2 or 3?0xFFCE76:0xCE7339);
        }
    }
}
