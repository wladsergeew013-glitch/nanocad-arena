namespace CadDustLab;

public sealed partial class Scene
{
    // Hull bounds include the open space below a walker. Snap only the
    // visual arc to the actual plates already emitted for this frame.
    private struct RepairBeam
    {
        public readonly int Tag;
        private readonly V start,path;
        private double best;
        private readonly V? fallback;

        internal RepairBeam(CombatSnapshot g)
        {
            this=default;
            if(!g.ShoulderView||g.Dead||g.Drive.Active||g.Tools.Care is not {HullTarget:{} target} care)return;
            bool east=g.PlayerTeam==Team.CT;
            Tag=east?-5010:-5011;
            var forward=new V(Math.Sin(g.PlayerYaw),Math.Cos(g.PlayerYaw),0);
            start=g.PlayerEye+forward*30-new V(0,0,east?44:33);
            path=target-start;
            best=1;fallback=care.Contact;
        }
        internal V? Surface=>best>0&&best<1?start+path*best:fallback;

        internal void Test(Patch face)
        {
            V d=face.Center-start;
            if(d.Dot(d)>320*320)return;
            var p=face.Points;
            if(p.Length<3)return;
            var a=p[0];var diff=start-a;
            for(int i=1;i+1<p.Length;i++)
            {
                V e=p[i]-a,h=p[i+1]-a;
                var normal=path.Cross(h);
                double det=e.Dot(normal);
                if(Math.Abs(det)<1e-8)continue;
                double u=diff.Dot(normal)/det;
                if(u<0||u>1)continue;
                var cross=diff.Cross(e);
                double v=path.Dot(cross)/det;
                if(v<0||u+v>1)continue;
                double t=h.Dot(cross)/det;
                if(t>0&&t<best)best=t;
            }
        }
    }
}
