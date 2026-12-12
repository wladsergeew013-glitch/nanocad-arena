namespace CadDustLab;

internal static class PortGraphics
{
    // Negative palette entries identify paint that switches with the active terminal.
    internal static DraftMark Resolve(DraftMark stroke, int active)
    {
        if (stroke.Color >= 0) return stroke;
        if (active<0)return stroke with {Color=stroke.Color==-1?0xFFB559:0x73DBF1};
        return stroke with { Color = stroke.Color == -1 - active ? 0xFFE880 : 0x65768B };
    }

    internal static void Paint(Dictionary<int, DraftMark[]> drawing, DraftFace[] faces,bool demolition)
    {
        var floor = new List<DraftMark>();
        for (int i = 0; demolition && i < 2; i++)
        {
            var terminal = new TerminalState(i, 0, 0, Occupancy.Empty);
            V center = terminal.Center-new V(0,0,64.03);
            const double r = TerminalState.Radius;
            var corners = new V[] { new(-r,-r,0), new(r,-r,0), new(r,r,0), new(-r,r,0) };
            for (int edge = 0; edge < 4; edge++)
            {
                V a = corners[edge], b = corners[(edge + 1) % 4];
                floor.Add(new(center + a, center + b, -1 - i, 3.5));
                floor.Add(new(center + a * .92, center + a * .92 + (b - a) * .17, -1 - i, 5));
                floor.Add(new(center + b * .92, center + b * .92 + (a - b) * .17, -1 - i, 5));
            }
            for (int side = -1; side <= 1; side += 2)
            for (int step = 0; step < 3; step++)
            {
                V tip = center + new V(side * (38 + step * 23), 0, 0);
                floor.Add(new(tip + new V(side * 13, -22, 0), tip, -1 - i, 3));
                floor.Add(new(tip + new V(side * 13, 22, 0), tip, -1 - i, 3));
            }
        }
        foreach (var face in faces)
        {
            var lines = new List<DraftMark>();
            if (face.Texture == "dock"&&face.Normal.Z>.9)
                lines.AddRange(floor.Where(m=>Math.Abs(m.A.Z-face.Points[0].Z)<.1));
            if(demolition&&face.Texture=="dock"&&face.Normal.Z>.9)
            {
                double level=face.Points[0].Z;
                if(level>0&&level<=168)
                {
                    foreach(int off in new[]{-384,2592})
                    {
                        double y=-96-48*(level/14-1);
                        for(int j=0;j<2;j++)
                            lines.Add(new(new(off+2,y-2-j*4,level),new(off+478,y-2-j*4,level),j==0?0xF9B459:0x172734,3));
                    }
                }
            }
            if (demolition && face.Texture == "signal" && Math.Abs(face.Normal.Y) > .9 &&
                Math.Abs(face.Points[0].Y - 672) < 550)
            {
                int index = face.Normal.Y > 0 ? 0 : 1;
                V P(double x, double z) => new(864 - x * face.Normal.Y, face.Points[0].Y, z);
                void Trace(params (double X, double Z)[] nodes)
                {
                    for (int j = 1; j < nodes.Length; j++)
                        lines.Add(new(P(nodes[j-1].X, nodes[j-1].Z), P(nodes[j].X, nodes[j].Z), -1-index, 7));
                }
                if (index == 0)
                {
                    Trace((-34,112),(0,192),(34,112));
                    Trace((-22,138),(22,138));
                }
                else
                {
                    Trace((-26,112),(-26,192),(10,192),(28,180),(28,163),(10,152),(-26,152));
                    Trace((10,152),(30,140),(30,122),(12,112),(-26,112));
                }
                Trace((-99,224),(99,224));
                Trace((-76,113),(-76,189));
                Trace((76,113),(76,189));
            }
            if(face.Texture=="signal"&&Math.Abs(face.Normal.Y)>.9&&Math.Abs(face.Points[0].Y-672)>550)
            {
                V P(double x,double z)=>new(864+x*face.Normal.Y,face.Points[0].Y,z);
                for(int s=-1;s<=1;s+=2)
                {
                    lines.Add(new(P(s*84,0),P(s*84,250),0x152939,6));
                    lines.Add(new(P(s*80,48),P(s*80,129),0xF5A357,3));
                    for(int i=0;i<4;i++)
                        lines.Add(new(P(s*(9+17*i),182),P(s*(21+17*i),182),i==0?0x91E6D8:0x557992,6));
                }
                lines.Add(new(P(-108,166),P(108,166),0x1A2E3E,5));
                lines.Add(new(P(-108,207),P(108,207),0x86DFDA,2));
                for(int j=0;j<3;j++)
                {
                    lines.Add(new(P(-30,74+18*j),P(0,89+18*j),0x81ACBC,4));
                    lines.Add(new(P(30,74+18*j),P(0,89+18*j),0x81ACBC,4));
                }
            }
            if (face.Texture == "quay" && Math.Abs(face.Normal.Z) < .1)
            {
                bool alongX = Math.Abs(face.Normal.Y) > .5;
                V P(double x, double z) => alongX ? new(x,face.Points[0].Y,z) : new(face.Points[0].X,x,z);
                for (int i = 0; i < 12; i++)
                {
                    double x = i * 155 + 13;
                    double z = 163 + (i * 97 % 130);
                    lines.Add(new(P(x,z), P(x+103,z), 0x72829A, 2));
                    lines.Add(new(P(x,z), P(x,115), 0x344256, 2));
                    for (int j=0; j<3; j++)
                        lines.Add(new(P(x+10+30*j,z-21), P(x+26+30*j,z-21), j==i%3?0xFFD49D:0x899EB2, 3));
                }
            }
            if (lines.Count == 0) continue;
            var clipped = DraftGeometry.ClipMarks(lines.ToArray(), face.Points, face.Normal);
            drawing[face.Id] = drawing[face.Id].Concat(clipped).ToArray();
        }
    }
}
