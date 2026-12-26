using System.Text.Json;

namespace CadDustLab;

public sealed partial class PlanDrawing
{
    internal TacticalTerrain Terrain {get;}
}

// Read the footprints, hills and entrances from each level. All layers share
// one world transform, including the underlying scout visibility circles.
internal sealed class TacticalTerrain
{
    private readonly record struct Block(V Low,V High);
    private readonly record struct Ridge(V Center,double Radius,V[][] Rings);
    private readonly record struct Place(V Point,string En,string Ru);
    private readonly List<Block> blocks=new();
    private readonly List<Block> overhead=new();
    private readonly List<Ridge> ridges=new();
    private readonly List<Place> names=new();
    private readonly Winter.Room[] rooms;
    private readonly bool snow;
    internal TacticalTerrain(JsonElement level,bool winter)
    {
        snow=winter;
        rooms=Winter.ReadRooms(level);
        foreach(var wall in level.GetProperty("walls").EnumerateArray())
        {
            if(wall.GetProperty("depth").GetInt32()!=0)continue;
            var corners=wall.GetProperty("points");
            V A(int i)=>new(corners[i][0].GetDouble(),corners[i][1].GetDouble(),0);
            var a=A(0);var b=A(2);
            blocks.Add(new(new V(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),0),new V(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y),0)));
        }
        foreach(var row in level.GetProperty("labels").EnumerateArray())
        {
            var en=row[0].GetString()!;
            if(en is "HQ" or "CORE")continue;
            names.Add(new(new(row[2].GetDouble(),row[3].GetDouble(),0),en,row[1].GetString()!));
        }
        if(level.TryGetProperty("spans",out var spans))
            foreach(var a in spans.EnumerateArray())
                overhead.Add(new(new(a[0].GetDouble(),a[1].GetDouble(),0),new(a[2].GetDouble(),a[3].GetDouble(),0)));
        if(!level.TryGetProperty("hills",out var hills))return;
        foreach(var h in hills.EnumerateArray())
        {
            V center=new(h[0].GetDouble(),h[1].GetDouble(),0);
            double width=h[2].GetDouble(),height=h[3].GetDouble();
            // Height is h * (1-r²)² in the terrain bake. Shift only the inner
            // shading toward the light. The outside edge stays at the true footprint.
            double elevation=h[4].GetDouble();
            int layers=6;
            V[][] rings=new V[layers][];
            for(int i=0;i<layers;i++)
            {
                double radius=1-i*.15;
                double sun=(1-radius)*.61;
                var ring=rings[i]=new V[24];
                for(int j=0;j<ring.Length;j++)
                {
                    double angle=j*Math.Tau/ring.Length;
                    double x=Math.Cos(angle),y=Math.Sin(angle);
                    double rise=(1-radius*radius)*elevation/146;
                    ring[j]=center+new V((x*radius-sun)*width,(y*radius+sun*rise)*height,0);
                }
            }
            ridges.Add(new(center,Math.Max(width,height),rings));
        }
    }

    private static readonly int[] Port={0x10232F,0x132A34,0x173239,0x1A3A3D,0x1D4042,0x224749};
    private static readonly int[] Frost={0x132538,0x192F45,0x203951,0x26425D,0x2C4A67,0x345570};
    internal void Paint(List<ScreenPolygon> list,CombatSnapshot game)
    {
        var view=game.Field.View;
        V P(double x,double y)=>view.Plot(new(x,y,0));
        void Box(double x,double y,double w,double h,int c)
        {
            double l=Math.Max(TacticalView.Left,x),r=Math.Min(TacticalView.Right,x+w);
            double b=Math.Max(TacticalView.Bottom,y),t=Math.Min(TacticalView.Top,y+h);
            PortHud.Box(list,l,b,r-l,t-b,c);
        }
        // Tile the area at powers of two so grid density stays readable.
        Box(-733,-247,726,458,snow?0x274159:0x21404A);
        if(snow)
        {
            var channel=P(721,0);
            Box(channel.X,-247,286*view.Scale,458,0x286080);
            for(int j=0;j<2;j++)Box(channel.X+j*286*view.Scale,-247,2,458,0x63ADCA);
        }
        Recon.Shade(list,game.Sight,view.Plot,(int)(96*view.Zoom),view);
        if(snow)
        {
            Box(P(721,0).X,-247,1.3,458,0x436884);
            Box(P(1007,0).X,-247,1.3,458,0x436884);
        }
        var palette=snow?Frost:Port;
        foreach(var hill in ridges)
        {
            var c=view.Plot(hill.Center);
            double r=hill.Radius*view.Scale;
            if(c.X+r< -733||c.X-r> -7||c.Y+r< -247||c.Y-r>211)continue;
            bool lit=game.Seen(hill.Center);
            for(int k=0;k<hill.Rings.Length;k++)
            {
                var ring=hill.Rings[k];
                var outline=new V[ring.Length];
                for(int j=0;j<ring.Length;j++)outline[j]=view.Plot(ring[j]);
                list.Add(new(outline,palette[k]+(lit?0x0B2220:0)));
            }
        }
        int grid=view.Level>2?96:view.Level>0?192:384;
        var origin=P(TacticalView.West,TacticalView.South);
        for(double x=origin.X;x< -7;x+=grid*view.Scale)Box(x,-247,1.25,458,0x192F3F);
        for(double y=origin.Y;y<211;y+=grid*view.Scale)Box(-733,y,726,1.25,0x192F3F);
        // Raised structures leave their ground route visible. Solid feet draw on top.
        foreach(var span in overhead)
        {
            V a=view.Plot(span.Low),b=view.Plot(span.High);
            if(a.X>TacticalView.Right||a.Y>TacticalView.Top||b.X<TacticalView.Left||b.Y<TacticalView.Bottom)continue;
            int edge=game.Seen((span.Low+span.High)*.5)?0xFFCA7A:0x9E8767;
            for(double x=a.X;x<b.X;x+=10)
            {
                double d=Math.Min(6,b.X-x);
                Box(x,a.Y,d,1.8,edge);Box(x,b.Y-1.8,d,1.8,edge);
            }
            for(double y=a.Y;y<b.Y;y+=10)
            {
                double d=Math.Min(6,b.Y-y);
                Box(a.X,y,1.8,d,edge);Box(b.X-1.8,y,1.8,d,edge);
            }
        }
        foreach(var room in rooms)
        {
            V a=P(room.X,room.Y),b=P(room.Right,room.Top);
            if(a.X> -7||a.Y>211||b.X< -733||b.Y< -247)continue;
            Box(a.X,a.Y,b.X-a.X,b.Y-a.Y,0x195256);
            Box(a.X+3,a.Y+3,b.X-a.X-6,b.Y-a.Y-6,0x183A48);
            double y=(a.Y+b.Y)/2;
            for(int k=-1;k<=1;k+=2)
            {
                double x=k<0?a.X:b.X;
                var lip=new V(x-k*6,y,0);
                DraftGeometry.AddLine(list,new V(x+k*4,y-5,0),lip,0x5EF3D6,1.7);
                DraftGeometry.AddLine(list,new V(x+k*4,y+5,0),lip,0x5EF3D6,1.7);
            }
            if(view.Level>=2)
                for(int j=0;j<4;j++)
                {
                    var seat=view.Plot(Combat.SeatAt(room,j).Eye);
                    Box(seat.X-4,seat.Y-4,8,8,0x419A9A);
                    Box(seat.X-2,seat.Y-2,4,4,0x143044);
                }
        }
        foreach(var block in blocks)
        {
            V a=view.Plot(block.Low),b=view.Plot(block.High);
            if(a.X> -7||a.Y>215||b.X< -737||b.Y< -247)continue;
            double w=b.X-a.X,h=b.Y-a.Y;
            if(w>=6&&h>=6)Box(a.X+2,a.Y-3,w,h,0x091521);
            bool seen=game.Seen((block.Low+block.High)*.5);
            Box(a.X,a.Y,w,h,seen?0x7594AA:0x40576B);
            if(w>=4&&h>=4)Box(a.X+1,a.Y+1,w-2,h-2,seen?0x43657A:0x22384B);
            if(w>=14&&h>=14)Box(a.X,a.Y+h-2,w,2,seen?0xBAD7DC:0x62798C);
        }
        // The small dashed perimeter is the real square capture area.
        foreach(var site in game.Sectors)
        {
            var p=view.Plot(site.Center);
            double r=Sector.Radius*view.Scale;
            if(p.X+r< -733||p.X-r> -7||p.Y+r< -247||p.Y-r>211)continue;
            int color=site.Contested?0xFFD055:site.Owner==0?0x587189:Banner.Owner(site.Owner);
            for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)
            {
                double x=p.X+sx*r,y=p.Y+sy*r,len=Math.Min(23,r*.43);
                Box(x+(sx>0?-len:0),y-1,len,2,color);
                Box(x-1,y+(sy>0?-len:0),2,len,color);
            }
        }
    }

    internal void Labels(List<ScreenLabel> labels,CombatSnapshot game)
    {
        var field=game.Field;var view=field.View;
        foreach(var name in names)
        {
            if(view.Level==0&&name.En is not ("VIADUCT" or "QUARRY" or "SHIP" or "SHED"))continue;
            V spot=view.Plot(name.Point);
            if(!TacticalView.Contains(spot))continue;
            string label=game.Language.Pick(name.Ru,name.En);
            double half=label.Length*4.6;
            // Do not hide a caption for a concealed actor. That would give away its position.
            bool Near(V point)
            {
                V gap=view.Plot(point)-spot;
                return Math.Abs(gap.X)<half+23&&Math.Abs(gap.Y)<28;
            }
            if(game.Actors.Any(a=>a.Fall==0&&(a.IsCt==game.Economy.Home.East||a.Veil<.6&&game.Seen(a.Eye))&&Near(a.Eye))||
               !game.Dead&&Near(game.PlayerEye)||game.Sectors.Any(s=>Near(s.Center))||
               field.Ping is {} pin&&Near(pin)||field.Direct&&field.Squad.Any(s=>field.Chosen(s.Id)&&s.Route.Any(t=>Near(t.Point))))continue;
            labels.Add(new(new V(spot.X-half,spot.Y-6,90),label,15,game.Seen(name.Point)?0xACD4E1:0x65819A));
        }
    }

    internal string Location(V point,UiLanguage lang)
    {
        Place? closest=null;
        double distance=255;
        foreach(var place in names)
        {
            double d=((point-place.Point) with{Z=0}).Length;
            if(d>=distance)continue;
            closest=place;distance=d;
        }
        return closest is {} label?lang.Pick(label.Ru,label.En):"";
    }
    internal bool RoomAt(V point)
    {
        foreach(var room in rooms)
            if(point.X>=room.X&&point.X<=room.Right&&point.Y>=room.Y&&point.Y<=room.Top)return true;
        return false;
    }
}
