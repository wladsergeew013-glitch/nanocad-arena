namespace CadDustLab;
internal static partial class CommandScreen
{
    // One foreground marker, independent of the attack order and the map
    // inspector. The label stays inside the map even at high zoom.
    private static void SpawnBeacon(CombatSnapshot g,List<ScreenPolygon> list,
        List<ScreenLabel> labels,int firstLabel,V pin)
    {
        var front=g.Front;
        var view=g.Field.View;
        bool legal=(front.Available&(1<<front.Selected))!=0;
        bool inside=view.Inside(pin);
        int color=legal?gold:0xFF695E;
        string key=front.Selected is >=1 and <=4?g.Sectors[Sector.SpawnSite(front.Selected)].Name:ExitLabel(g,front.Selected);
        string name=(legal?g.Language.Pick("ВЫСАДКА","DEPLOY"):g.Language.Pick("ЗАКРЫТО","BLOCKED"))+"   "+key;
        var point=inside?pin:new V(Math.Clamp(pin.X,view.XMin+19,view.XMax-19),
            Math.Clamp(pin.Y,view.YMin+19,view.YMax-19),0);
        const double font=16,height=28;
        double width=31+name.Length*font*.61;
        double left=Math.Clamp(point.X-width*.5,view.XMin+5,view.XMax-width-5);
        bool above=point.Y+height+43<view.YMax;
        double y=above?point.Y+39:point.Y-39-height;
        // Prefer a free gap rather than obscuring the neighbouring icon.
        bool Occupied(double bottom)
        {
            foreach(var s in g.Sectors)
            {
                var other=view.Plot(s.Center);
                if(other.X>left-17&&other.X<left+width+17&&other.Y>bottom-18&&other.Y<bottom+height+18)
                    return true;
            }
            return false;
        }
        double otherY=above?point.Y-39-height:point.Y+39;
        if(Occupied(y)&&otherY>view.YMin+5&&otherY+height<view.YMax-5&&!Occupied(otherY))
        {above=!above;y=otherY;}
        for(int i=labels.Count-1;i>=firstLabel;i--)
        {
            var l=labels[i];
            if(l.Position.X<=left+width+3&&l.Position.X+l.Text.Length*l.Height*.62>=left-3&&
               l.Position.Y<y+height+2&&l.Position.Y+l.Height>y-2)labels.RemoveAt(i);
        }
        void Box(double x,double bottom,double w,double h,int c)=>PortHud.Box(list,x,bottom,w,h,c);
        if(inside)
        {
            double r=23+2*Math.Cos(g.Time*4.3);
            for(int i=0;i<4;i++)
            {
                int dx=(i&1)==0?-1:1,dy=i<2?1:-1;
                double x=point.X+r*dx,v=point.Y+r*dy;
                void Angle(double pad,int ink)
                {
                    Box(x-(dx>0?13:2)-pad,v-2-pad,15+2*pad,4+2*pad,ink);
                    Box(x-2-pad,v-(dy>0?13:2)-pad,4+2*pad,15+2*pad,ink);
                }
                Angle(2,bg);Angle(0,color);
            }
            if(front.Selected==5&&!g.Economy.Home.East)
            {
                Box(point.X-7,point.Y-7,14,14,bg);
                Box(point.X-4,point.Y-4,8,8,color);
            }
        }
        else
        {
            V n=(pin-point).Unit,side=new(n.Y,-n.X,0);
            list.Add(new(new[]{point+n*14,point-n*9+side*9,point-n*9-side*9},color));
        }
        double edge=above?y:y+height,tip=above?-1:1;
        double notch=Math.Clamp(point.X,left+12,left+width-12);
        void Chevron(double w,double h,int c)=>list.Add(new(new[]{new V(notch-w,edge,0),
            new V(notch+w,edge,0),new V(point.X,edge+tip*h,0)},c));
        Box(left-2,y-2,width+4,height+4,bg);Chevron(13,15,bg);
        Box(left,y,width,height,color);Chevron(10,12,color);
        if(legal)Glyph(list,DeskGlyph.Ready,left+14,y+14,bg,7);
        else Glyph(list,DeskGlyph.Locked,left+14,y+14,bg,7);
        labels.Add(new(new(left+26,y+7,90),name,font,bg));
    }
}
