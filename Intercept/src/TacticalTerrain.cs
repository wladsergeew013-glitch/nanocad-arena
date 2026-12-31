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
    private readonly record struct Block(V Low,V High,bool Hull=false);
    private readonly record struct Ridge(V Center,double Radius,V[][] Rings);
    private readonly record struct Place(V Point,string En,string Ru);
    private readonly List<Block> blocks=new();
    private readonly List<Block> overhead=new();
    private readonly List<Ridge> ridges=new();
    private readonly List<Place> names=new();
    private readonly Winter.Room[] rooms;
    private readonly Passage[] passages,stairs;
    private readonly bool snow;
    internal readonly Harbor? Coast;
    internal TacticalTerrain(JsonElement level,bool winter)
    {
        snow=winter;
        Coast=Harbor.Read(level);
        rooms=Winter.ReadRooms(level);
        passages=Passage.Read(level,"breaches");
        stairs=Passage.Read(level,"stairs");
        foreach(var wall in level.GetProperty("walls").EnumerateArray())
        {
            if(wall.GetProperty("depth").GetInt32()!=0)continue;
            var corners=wall.GetProperty("points");
            V A(int i)=>new(corners[i][0].GetDouble(),corners[i][1].GetDouble(),0);
            var a=A(0);var b=A(2);
            blocks.Add(new(new V(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),0),new V(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y),0),
                wall.TryGetProperty("hull",out var hull)&&hull.GetBoolean()));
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
            // Windward face and crest share the same height footprint. Keep
            // the dock approaches clear of the old dark concentric hill symbols.
            if(Coast!=null)
            {
                V P(double x,double y)=>center+new V(x*width,y*height,0);
                double t=Math.Clamp(elevation/200,.16,.76);
                ridges.Add(new(center,Math.Max(width,height),new[]{
                    new[]{P(-.93,.03),P(-.54,-.58),P(.18,-.82),P(.68,-.46),P(.94,.1),P(.36,.79),P(-.55,.62)},
                    new[]{P(-.93,.03),P(.68,-.46),P(.76,-.15),P(.36,.79),P(-.55,.62)},
                    new[]{P(-.93,.03),P(-.21,.23*t),P(.36,.79),P(-.55,.62)}
                }));
                continue;
            }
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

    private static readonly int[] Port={0x302C2D,0x443934,0x58463A};
    private static readonly int[] Hills={0x24282D,0x302F31,0x373231,0x443832,0x4F4035,0x5A493E};
    private static readonly int[] Frost={0x132538,0x192F45,0x203951,0x26425D,0x2C4A67,0x345570};
    internal void Paint(List<ScreenPolygon> list,CombatSnapshot game)
    {
        var view=game.Field.View;
        V P(double x,double y)=>view.Plot(new(x,y,0));
        void Box(double x,double y,double w,double h,int c)
        {
            double l=Math.Max(view.XMin,x),r=Math.Min(view.XMax,x+w);
            double b=Math.Max(view.YMin,y),t=Math.Min(view.YMax,y+h);
            PortHud.Box(list,l,b,r-l,t-b,c);
        }
        // Tile the area at powers of two so grid density stays readable.
        double width=view.XMax-view.XMin,height=view.YMax-view.YMin;
        Box(view.XMin,view.YMin,width,height,snow?0x274159:Coast==null?0x21404A:0x61463C);
        Func<V,V> plot=view.Plot;
        if(Coast!=null)
            foreach(ref readonly var p in Coast.Ground.AsSpan())list.Add(new(p.Plot(plot),p.Chart));
        if(snow)
        {
            var channel=P(721,0);
            Box(channel.X,view.YMin,286*view.Scale,height,0x286080);
            for(int j=0;j<2;j++)Box(channel.X+j*286*view.Scale,view.YMin,2,height,0x63ADCA);
        }
        Recon.Shade(list,game.Sight,plot,(int)(96*view.Zoom),view,Coast);
        if(snow)
        {
            Box(P(721,0).X,view.YMin,1.3,height,0x436884);
            Box(P(1007,0).X,view.YMin,1.3,height,0x436884);
        }
        Coast?.Outline(list,plot,1.35);
        var palette=snow?Frost:Coast==null?Hills:Port;
        foreach(var hill in ridges)
        {
            var c=view.Plot(hill.Center);
            double r=hill.Radius*view.Scale;
            if(c.X+r<view.XMin||c.X-r>view.XMax||c.Y+r<view.YMin||c.Y-r>view.YMax)continue;
            bool lit=game.Seen(hill.Center);
            for(int k=0;k<hill.Rings.Length;k++)
            {
                var ring=hill.Rings[k];
                var outline=DisplayProjection.Outline(list,ring.Length);
                for(int j=0;j<ring.Length;j++)outline[j]=view.Plot(ring[j]);
                list.Add(new(outline,palette[k]+(lit?0x0B2220:0)));
            }
        }
        int grid=view.Level>2?96:view.Level>0?192:384;
        var origin=P(TacticalView.West,TacticalView.South);
        for(double x=origin.X;x<view.XMax;x+=grid*view.Scale)Box(x,view.YMin,1.25,height,0x192F3F);
        for(double y=origin.Y;y<view.YMax;y+=grid*view.Scale)Box(view.XMin,y,width,1.25,0x192F3F);
        // Raised structures leave their ground route visible. Solid feet draw on top.
        foreach(var span in overhead)
        {
            V a=view.Plot(span.Low),b=view.Plot(span.High);
            if(a.X>view.XMax||a.Y>view.YMax||b.X<view.XMin||b.Y<view.YMin)continue;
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
            if(a.X>view.XMax||a.Y>view.YMax||b.X<view.XMin||b.Y<view.YMin)continue;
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
            if(a.X>view.XMax||a.Y>view.YMax+4||b.X<view.XMin-4||b.Y<view.YMin)continue;
            double w=b.X-a.X,h=b.Y-a.Y;
            if(w>=6&&h>=6)Box(a.X+2,a.Y-3,w,h,0x091521);
            bool seen=game.Seen((block.Low+block.High)*.5);
            if(block.Hull)
            {
                // Use the physical length, beam and bow from the level. Hatch
                // covers distinguish a deck from adjacent warehouse roofs.
                Box(a.X,a.Y,w,h,seen?0xF5C88A:0xB08261);
                if(w>3&&h>3)Box(a.X+1,a.Y+1,w-2,h-2,seen?0xA45339:0x743E31);
                if(Math.Max(w,h)>15&&Math.Min(w,h)>5)
                    for(int i=0;i<3;i++)
                    {
                        double u=.1+.285*i;
                        Box(a.X+w*(w>h?u:.22),a.Y+h*(w>h?.22:u),w*(w>h?.22:.56),h*(w>h?.56:.22),
                            seen?0xDE9766:0x9B5B41);
                    }
                continue;
            }
            Box(a.X,a.Y,w,h,seen?0x7594AA:0x40576B);
            if(w>=4&&h>=4)Box(a.X+1,a.Y+1,w-2,h-2,seen?0x43657A:0x22384B);
            if(w>=14&&h>=14)Box(a.X,a.Y+h-2,w,2,seen?0xBAD7DC:0x62798C);
        }
        if(snow&&view.Level>0)DrawPassages(list,game);
        // The small dashed perimeter is the real square capture area.
        foreach(var site in game.Sectors)
        {
            var p=view.Plot(site.Center);
            double r=Sector.Radius*view.Scale;
            if(p.X+r<view.XMin||p.X-r>view.XMax||p.Y+r<view.YMin||p.Y-r>view.YMax)continue;
            int color=site.Contested?0xFFD055:site.Owner==0?0x587189:Banner.Owner(site.Owner);
            for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)
            {
                double x=p.X+sx*r,y=p.Y+sy*r,len=Math.Min(23,r*.43);
                Box(x+(sx>0?-len:0),y-1,len,2,color);
                Box(x-1,y+(sy>0?-len:0),2,len,color);
            }
        }
    }

    private void DrawPassages(List<ScreenPolygon> list,CombatSnapshot game)
    {
        var view=game.Field.View;
        void Line(V a,V b,int color,double width)=>DraftGeometry.AddLine(list,a,b,color,width);
        for(int i=0;i<passages.Length;i++)
        {
            var site=passages[i];
            V c=view.Plot(site.Center),size=view.Plot(site.To)-view.Plot(site.From);
            if(!view.Inside(c))continue;
            V u=size.X>size.Y?new(1,0,0):new(0,1,0),v=new(-u.Y,u.X,0);
            double r=size.Dot(u)*.5,h=Math.Max(4,Math.Abs(size.Dot(v)));
            bool seen=game.Seen(site.Center)&&i<game.Breaches.Length;
            if(seen&&game.Breaches[i].Hull==0)
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    V end=c+u*(r*sign);
                    Line(end-v*h*.5,end+v*h*.5,0x68F0D8,2);
                    Line(c+v*(h*.3*sign),c+v*(h*sign),0x68F0D8,2);
                }
                continue;
            }
            // In fog the muted stripes only show the original location.
            Line(c-u*r,c+u*r,0x192331,h+2);
            for(double x=-r+h*.5;x<=r-h*.25;x+=h)
                Line(c+u*(x-h*.28)-v*(h*.43),c+u*(x+h*.28)+v*(h*.43),
                     seen?0xF9B970:0x967B60,h*.41);
        }
        if(view.Level<2)return;
        foreach(var stair in stairs)
        {
            V a=view.Plot(stair.From),b=view.Plot(stair.To),u=(b-a).Unit,v=new(-u.Y,u.X,0);
            if(!view.Inside((a+b)*.5))continue;
            double length=(b-a).Length;
            int color=game.Seen(stair.Center)?0xA9E9FF:0x83B1CC;
            Line(a,b,0x132638,10);
            for(double x=4;x<length-13;x+=6)Line(a+u*x-v*4,a+u*x+v*4,color,1.3);
            Line(b-u*14,b,color,2.4);
            for(int sign=-1;sign<=1;sign+=2)Line(b,b-u*8+v*(6*sign),color,2.4);
        }
    }

    internal string PassageHint(CombatSnapshot game)
    {
        var view=game.Field.View;
        if(!snow||view.Level==0)return "";
        bool Over(Passage p)
        {
            var d=game.Front.Pointer-view.Plot(p.Center);
            var extent=(p.To-p.From)*(view.Scale*.5);
            return Math.Abs(d.X)<=Math.Abs(extent.X)+5&&Math.Abs(d.Y)<=Math.Abs(extent.Y)+5;
        }
        for(int i=0;i<passages.Length;i++)
        {
            var site=passages[i];
            if(!Over(site))continue;
            if(!game.Seen(site.Center)||i>=game.Breaches.Length)
                return game.Language.Pick("Кладка вне обзора","Wall out of sight");
            int hp=game.Breaches[i].Hull;
            return hp>0?game.Language.Pick("Хрупкая кладка  ","Fragile wall  ")+hp+" HP":
                game.Language.Pick("Пролом открыт","Passage open");
        }
        if(view.Level>=2)
            foreach(var stair in stairs)if(Over(stair))return game.Language.Pick("Лестница на этаж","Stairs up");
        return "";
    }

    internal void Labels(List<ScreenLabel> labels,CombatSnapshot game)
    {
        var field=game.Field;var view=field.View;
        foreach(var name in names)
        {
            if(view.Level==0&&name.En is not ("VIADUCT" or "QUARRY" or "SHIP" or "SHED" or "BEACH" or "SALT FLAT" or "TANK FARM"))continue;
            V spot=view.Plot(name.Point);
            string label=game.Language.Pick(name.Ru,name.En);
            double half=label.Length*4.6;
            // Keep the text off the cargo hatches and the walkable breach.
            // Location() still uses the real landmark rather than its caption.
            if(Coast!=null)
            {
                if(name.En=="SHIP")spot+=new V(0,90*view.Scale+11,0);
                if(name.En=="WRECK")spot+=new V(half+4,0,0);
                if(spot.X-half<view.XMin||spot.X+half>view.XMax||
                   spot.Y-8<view.YMin||spot.Y+8>view.YMax)continue;
            }
            if(!view.Inside(spot))continue;
            // Do not hide a caption for a concealed actor. That would give away its position.
            bool Near(V point)
            {
                V gap=view.Plot(point)-spot;
                return Math.Abs(gap.X)<half+23&&Math.Abs(gap.Y)<28;
            }
            if(game.Actors.Any(a=>a.Fall==0&&(a.IsCt==game.Economy.Home.East||a.Veil<.6&&game.Seen(a.Eye))&&Near(a.Eye))||
               !game.Dead&&Near(game.PlayerEye)||game.Sectors.Any(s=>Near(s.Center))||
               field.Ping is {} pin&&Near(pin)||field.Direct&&field.Squad.Any(s=>field.Chosen(s.Id)&&s.Route.Any(t=>Near(t.Point))))continue;
            labels.Add(new(new V(spot.X-half,spot.Y-6,90),label,15,game.Seen(name.Point)?0xACD4E1:Coast==null?0x65819A:0x91AABC));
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
