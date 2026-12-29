namespace CadDustLab;

internal static partial class WorldArt
{
    // One seeded emitter per contact. No particle list or retained meshes.
    private static void CannonBlast(Mesh m,BlastView shot,double age,V eye,PlumeView plume,bool snow)
    {
        if(age<0||age>=1.52)return;
        var center=shot.Center;
        var range=(center-eye).Length;
        var fine=range<1610;
        bool west=shot.Side>0;
        double scale=shot.Radius/216;
        m.LongRange=true;
        var right=plume.Right;var up=plume.Up;
        var seed=shot.Id*2.347;
        // The initial white flash and hot cloud give way to a dimmer,
        // ascending column. Both layers share world depth with the target.
        Eruption(m,center,eye,age*.75,shot.Id,1.35+.53*scale,false,west);
        m.VapourAge=age;
        double t=age/1.52;
        if(age>.095)
        {
            double q=(age-.095)/1.425;
            var wind=new V(34,8,0)*q;
            for(int i=0;i<(fine?13:7);i++)
            {
                double a=seed+2.4*i;
                var dir=new V(Math.Cos(a),Math.Sin(a),0);
                double rise=22+q*(68+i%5*37);
                var p=center+(dir*((19+i%4*11)*(1+q))+Z*rise+wind)*scale;
                var size=(17+i%4*5+26*Math.Sqrt(q))*scale;
                double opacity=149*Math.Min(1,q*6)*(1-q*q);
                m.Haze(p,right,up*1.12,size,i%3==0?0x1C2637:0x384556,opacity,a+q);
            }
        }
        // An expanding front kicks up snow or earth. Airbursts throw
        // shrapnel, but cannot paint a dust disc in empty sky.
        if(shot.Ground&&age<.93)
        {
            double v=age/.93;
            for(int i=0;i<(fine?26:14);i++)
            {
                double a=seed+i*2.39996;
                var dir=new V(Math.Cos(a),Math.Sin(a),0);
                var p=center+dir*(shot.Radius*(.73+.026*(i%9))*(1-Math.Pow(1-v,4)))+Z*(7+(16+i%4*7)*v);
                m.Haze(p,right*1.45,up*(.44+v*.45),(10+26*Math.Sqrt(v)+i%4)*scale,
                    snow?0xC4D3E5:0xB09B82,148*(1-v*v),a+v);
            }
        }
        if(age>1.31)return;
        // Uneven fans of dark ejecta. Projectiles turn over in flight;
        // pieces get one low bounce before they disappear into the dust.
        int pieces=fine?29:13;
        for(int i=0;i<pieces;i++)
        {
            double a=seed+i*2.39996, speed=94+(i*83%247);
            var radial=new V(Math.Cos(a),Math.Sin(a),0);
            var direction=(radial-shot.Direction*.21) with{Z=0};
            const double halfG=349;
            double lift=85+(i*159%284);
            double landing=lift/halfG;
            double hop=age-landing;
            if(hop>landing*.24)continue;
            double z=hop>0?hop*(lift*.24-halfG*hop):age*(lift-halfG*age);
            var p=center+direction*(speed*scale*age/(1+.53*age))+Z*(3+z);
            double rotation=a+age*(11+i%6*4);
            var axis=radial*Math.Cos(rotation)+Z*Math.Sin(rotation);
            double size=(1.34+.5*(i%4))*scale*(fine?1:1.55);
            if(hop>0)size*=1-hop/(landing*.24);
            int tint=i%3==0?0x5C524C:i%3==1?0x232D38:0x455362;
            m.Part(p-axis*size*2,p+axis*size*2,radial.Cross(Z),size,size*.6,tint,.45);
            if(age<.39&&hop<0)
            {
                var trail=direction*(speed*scale*.054)+Z*((lift-2*age*halfG)*.054);
                m.Streak(p-trail,p,size*.6,west?0xFFAE39:0x6EFAFF);
                if(fine&&i%3==1)m.Haze(p-trail,right,up,size*3,0x3A3941,97*(1-age/.39),a);
            }
        }
    }
}
