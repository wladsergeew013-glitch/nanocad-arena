namespace CadDustLab;

// Clip the map only. The command ribbon, the roster and their text remain in
// screen space. Both the CAD and WinForms painters receive the same outlines.
internal static class MapCrop
{
    internal static void Apply(List<ScreenPolygon> list,int from,List<ScreenLabel> labels,int firstLabel,TacticalView view=default)
    {
        int keep=from;
        for(int i=from;i<list.Count;i++)
        {
            var face=list[i];
            int any=0,all=15;
            foreach(var p in face.Points)
            {
                int mask=(p.X<view.XMin?1:p.X>view.XMax?2:0)|
                    (p.Y<view.YMin?4:p.Y>view.YMax?8:0);
                all&=mask;any|=mask;
            }
            if(all!=0)continue;
            if(any!=0)
            {
                var outline=Trim(face.Points,any,view);
                if(outline.Length<3)continue;
                face=face with{Points=outline};
            }
            list[keep++]=face;
        }
        list.RemoveRange(keep,list.Count-keep);
        keep=firstLabel;
        for(int i=firstLabel;i<labels.Count;i++)
        {
            var label=labels[i];
            var end=label.Position+new V(label.Text.Length*label.Height*.68,label.Height,0);
            if(view.Inside(label.Position)&&view.Inside(end))labels[keep++]=label;
        }
        labels.RemoveRange(keep,labels.Count-keep);
    }

    private static double Distance(V p,int side,TacticalView view)=>side switch
    {
        1=>p.X-view.XMin,2=>view.XMax-p.X,
        4=>p.Y-view.YMin,_=>view.YMax-p.Y
    };
    private static V[] Trim(V[] source,int any,TacticalView view)
    {
        int count=source.Length,capacity=count*4+16;
        Span<V> a=capacity<=128?stackalloc V[capacity]:new V[capacity];
        Span<V> b=capacity<=128?stackalloc V[capacity]:new V[capacity];
        source.CopyTo(a);
        for(int side=1;side<=8;side*=2)
        {
            if((side&any)==0)continue;
            V prev=a[count-1];double d=Distance(prev,side,view);int n=0;
            for(int j=0;j<count;j++)
            {
                var next=a[j];double e=Distance(next,side,view);
                if(d<0&&e>0||d>0&&e<0)b[n++]=prev+(next-prev)*(d/(d-e));
                if(e>=0)b[n++]=next;
                (prev,d)=(next,e);
            }
            if(n<3)return Array.Empty<V>();
            var swap=a;a=b;b=swap;count=n;
        }
        double area=0;
        for(int i=0;i<count;i++)
        {
            var p=a[i];var q=a[(i+1)%count];
            area+=p.X*q.Y-p.Y*q.X;
        }
        return Math.Abs(area)<.08?Array.Empty<V>():a.Slice(0,count).ToArray();
    }
}
