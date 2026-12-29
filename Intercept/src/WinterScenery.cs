namespace CadDustLab;

public sealed partial class Scene
{
    // Cosmetic details use the same BSP clipping and painter as combat
    // models. Any full-size cover, including the tram, belongs to the level
    // brushes and therefore has both a visible and a physical surface.
    private readonly WinterCluster[] winterDetails=Array.Empty<WinterCluster>();
    private readonly record struct WinterLeaf(int Id,Patch[] Parts);
    private readonly record struct WinterCluster(Bounds Box,double Range,int[] Ancestors,WinterLeaf[] Leaves);
    private void SnowDetails(Dictionary<int,List<Patch>> leaves,V eye,in RenderCone lens,double focal)
    {
        foreach(ref readonly var group in winterDetails.AsSpan())
        {
            var box=group.Box;
            var delta=box.Center-eye;
            double far=group.Range*(focal/720)+box.Radius;
            if(delta.Dot(delta)>far*far||lens.Outside(box)||Occluded(box.Center,box.Radius+1))continue;
            foreach(int n in group.Ancestors)occupiedNodes[n]=true;
            foreach(ref readonly var leaf in group.Leaves.AsSpan())
            {
                if(!leaves.TryGetValue(leaf.Id,out var list))leaves[leaf.Id]=list=new();
                list.AddRange(leaf.Parts);
            }
        }
    }

    private sealed partial class WinterSet
    {
        private readonly List<WinterCluster> clusters=new();
        private readonly Scene scene;
        private readonly int[] parent;
        private readonly Dictionary<int,List<Patch>> clipped=new();
        private readonly HashSet<int> ancestors=new();

        public WinterSet(Scene owner)
        {
            scene=owner;
            parent=new int[owner.nodes.Length+owner.leaves.Length];
            Array.Fill(parent,-1);
            for(int i=0;i<owner.nodes.Length;i++)
                for(int j=1;j<=2;j++)
                    parent[owner.nodes[i][j]+owner.leaves.Length]=i;
        }
        private readonly List<Patch> parts=new();
        private readonly Random dice=new(4284);
        private static readonly V Up=new(0,0,1),X=new(1,0,0),Y=new(0,1,0);
        private const int Black=0x1E2834,Steel=0x36434F,Rust=0x865B4F,Frost=0xA8BECE,Snow=0xDDEAF2;
        private int id=-710000;
        private double Pick(double lo,double hi)=>lo+(hi-lo)*dice.NextDouble();

        public WinterCluster[] Bake(Winter.Foot[] feet,System.Text.Json.JsonElement level)
        {
            Trolley();
            OutsideSteps(level);
            StreetLighting();
            BrokenEdges(scene.faces.Values,scene.materials);
            Scree(feet);
            return clusters.ToArray();
        }
        private void Finish(double range)
        {
            if(parts.Count==0)return;
            V low=new(double.MaxValue,double.MaxValue,double.MaxValue),high=low*(-1);
            foreach(var part in parts)foreach(var p in part.Points)
            {
                low=new(Math.Min(low.X,p.X),Math.Min(low.Y,p.Y),Math.Min(low.Z,p.Z));
                high=new(Math.Max(high.X,p.X),Math.Max(high.Y,p.Y),Math.Max(high.Z,p.Z));
            }
            // Clip each static facet exactly once. On a turn the renderer only
            // appends the visible lists, including their occupied ancestors.
            foreach(var part in parts)scene.Insert(scene.root,part,clipped);
            parts.Clear();
            if(clipped.Count==0)return;
            var leaves=new WinterLeaf[clipped.Count];
            int i=0;
            foreach(var pair in clipped)
            {
                leaves[i++]=new(pair.Key,pair.Value.ToArray());
                int n=pair.Key;
                for(n=parent[n+scene.leaves.Length];n>=0;n=parent[n+scene.leaves.Length])
                    if(!ancestors.Add(n))break;
            }
            clusters.Add(new(new Bounds(low,high),range,ancestors.ToArray(),leaves));
            clipped.Clear();ancestors.Clear();
        }
        private void Piece(int c,params V[] points)=>parts.Add(new(points,c,null,id--));
        private void Rod(V a,V b,double width,int c,int shade=Black)
        {
            var axis=(b-a).Unit;
            var side=axis.Cross(Math.Abs(axis.Z)>.91?X:Up).Unit*(.5*width);
            var rise=side.Cross(axis);
            if(width<3)
            {
                var slant=rise+side*.6;
                Piece(c,a-slant,b-slant,b+slant,a+slant);
                return;
            }
            Piece(c,a-rise,b-rise,b+rise,a+rise);
            parts.Add(new(new[]{a-side,b-side,b+side,a+side},shade,null,id+1));
        }
        private void Ice(V p,V axis,double width,double length)
        {
            var edge=axis*(width*.5);
            var tip=p+(axis*Pick(-.33,.33))*width-Up*length;
            var ridge=p+axis.Cross(Up)*(.31*width);
            Piece(0x94AEBF,p-edge,ridge,tip);
            parts.Add(new(new[]{ridge,p+edge,tip},0xEBF4FB,null,id+1));
        }
        private void OutsideSteps(System.Text.Json.JsonElement level)
        {
            if(!level.TryGetProperty("stairs",out var stairs))return;
            foreach(var flight in stairs.EnumerateArray())
            {
                V origin=new(flight[0].GetDouble(),flight[1].GetDouble(),0);
                var along=X*Math.Sign(flight[3].GetDouble()-origin.X);
                foreach(var room in scene.Rooms)
                {
                    if(room.X!=origin.X&&room.Right!=origin.X)continue;
                    double offset=origin.Y-(room.Y+room.Top)*.5;
                    if(Math.Abs(offset)!=282)continue;
                    var outer=Y*Math.Sign(offset);
                    // Ten solid 30 × 15 steps, measured along the flight from
                    // the data used by the movement and navigation systems.
                    V Lip(int i)=>origin+along*(36+i*30)+Up*(15*(i+1)+.26);
                    for(int i=0;i<10;i++)
                    {
                        var a=Lip(i)+along*2.7;
                        var b=a+along*4;
                        Piece(0x899AAC,a-outer*27,b-outer*27,b+outer*26,a+outer*26);
                        Piece(i%3==2?0xAE8D65:0xBD9764,a-outer*22,b-outer*22,b+outer*11,a+outer*19);
                    }
                    Finish(893);
                    V Post(int i)=>Lip(i)+along*12+outer*37;
                    foreach(int i in new[]{0,3,7,9})
                    {
                        var p=Post(i);
                        Rod(p,p+Up*33,3,Steel);
                        Rod(p+Up*3,p+Up*8,4.7,Rust);
                    }
                    foreach(int i in new[]{0,7})
                    {
                        V p=Post(i)+Up*32,q=Post(i==0?3:9)+Up*32;
                        Rod(p,q,4.3,Steel);
                        Rod(p+Up*2,q+Up*2,2.1,Snow);
                        Rod(p-Up*18,q-Up*18,1.8,Rust);
                    }
                    Rod(Post(3)+Up*32,Post(3)+Up*41+along*27+outer*16,3.8,Steel);
                    Rod(Post(7)+Up*32,Post(7)-along*25+outer*18-Up*6,3.5,Rust);
                    Finish(1420);
                    break;
                }
            }
        }
        private void StreetLighting()
        {
            // The fixing clamps use the solid corner columns of the halls.
            // Every arm projects above the door and away from the flight.
            int index=0;
            foreach(var room in scene.Rooms)
            {
                bool west=index%3!=1;
                V direction=west?X*(-1):X,along=west?Y:Y*(-1);
                V corner=new(west?room.X:room.Right,west?room.Top-43:room.Y+43,0);
                if(index%4==3){index++;continue;}
                var basePoint=corner+direction*11;
                V foot=basePoint+Up*37,neck=basePoint+Up*128;
                var crown=neck+Up*(37+index%4*11)+direction*5+along*(index%5*4-7);
                Rod(foot,neck,4.6,Steel);
                Rod(neck,crown,4.4,Black);
                foreach(int h in new[]{46,104})
                    Rod(corner+Up*h,basePoint+Up*h,5.2,Rust);
                var elbow=crown+direction*17+Up*13;
                var tip=elbow+direction*(23+index%4*4)-Up*(index%2==0?4:24);
                Rod(crown,elbow,4,Steel);
                Rod(elbow,tip,4,Black);
                Rod(elbow+Up*2,tip+Up*2,1.9,Snow);
                Rod(crown-Up*27,elbow+direction*9,2.1,Steel);
                if(index%4==2)
                {
                    var broken=tip-Up*17+along*6;
                    Rod(tip,broken,1.8,Rust);
                    Rod(broken,broken-Up*19-direction*3,1.7,Black);
                }
                else
                {
                    var shade=tip+direction*4-Up*3;
                    V a=shade-along*5-direction*11,b=shade+along*5-direction*11;
                    V c=shade+along*4+direction*9,d=shade-along*4+direction*9;
                    Piece(0x46525E,a,b,tip);Piece(Steel,b,c,tip);
                    Piece(Black,c,d,tip);Piece(Steel,d,a,tip);
                    Piece(index%2==0?0x9AABBA:0xA7A191,a,b,c,d);
                }
                Finish(1550);
                index++;
            }
        }
        private void BrokenEdges(IEnumerable<Face> faces,string[] skins)
        {
            foreach(var f in faces)
            {
                string skin=skins[f.Texture];
                if(f.Points.Length!=4||f.Normal.Z<.99||skin is not ("ruinpanel" or "masonry" or "brick" or "rubble" or "lintel" or "vault"))continue;
                double z=f.Points[0].Z;
                if(z<88)continue;
                var a=f.Points[0];
                var u=f.Points[1]-a;
                var v=f.Points[3]-a;
                if(u.Length<v.Length)(v,u)=(u,v);
                double w=u.Length,h=v.Length;
                if(w<35||h<13||w*h<630||h>96)continue;
                if(skin=="rubble"&&w is >=75 and <=87&&h<=30&&z<=150)continue;
                if(skin=="ruinpanel"&&z is 186 or 187)continue;
                if(w>41&&h>15&&skin is "rubble" or "masonry" or "brick" or "ruinpanel")
                {
                    // The cap is a small tapered drift. A broken crest gives
                    // the remnant an uneven outline against the sky.
                    double at=Pick(.07,.31);
                    V left=a+u*at+v*.08,right=a+u*Pick(.71,.99)+v*.05;
                    V back=a+u*.94+v*.77,end=a+u*.15+v*.96;
                    V ridge=a+u*Pick(.36,.68)+v*.43+Up*Pick(3.2,9.5);
                    Piece(Frost,left,right,ridge);Piece(0xBFCDDB,right,back,ridge);
                    Piece(Snow,back,end,ridge);Piece(0xD4E1EB,end,left,ridge);
                    Finish(1260);
                }
                // Top edges torn open to the weather. Keep the low parapets
                // clear for sight lines and the flights of steps clear of iron.
                if(skin!="vault"&&z>=123&&dice.Next(4)!=0)
                {
                    var p=a+u*Pick(.17,.53)+v*Pick(.23,.77);
                    var dir=u.Unit;
                    var tilt=dir*Pick(-9,12)+v.Unit*Pick(-4,7);
                    int rods=dice.Next(2,w<52?4:5);
                    for(int i=0;i<rods;i++)
                    {
                        var root=p+dir*(6*i-4);
                        var end=root+tilt+Up*Pick(11,28);
                        Rod(root,end,1.9,0x563D3D);
                        if(i==1)Rod(end,end+dir*Pick(-12,10)-Up*4,1.7,Steel);
                    }
                    Finish(1030);
                }
                if(skin!="vault"&&skin!="lintel")continue;
                var edge=a+u*Pick(.12,.37)-v.Unit*.8;
                if(dice.Next(4)==0)continue;
                for(int i=0;i<5;i++)
                {
                    var p=edge+u.Unit*(i*4.5+Pick(-1.3,1.3));
                    Ice(p,u.Unit,Pick(2,5),Pick(7,28));
                }
                Finish(865);
            }
        }
        private void Scree(Winter.Foot[] feet)
        {
            foreach(var wall in feet)
            {
                V line=wall.B-wall.A;
                if(wall.Overhead||wall.Height<43||line.Length<47||dice.Next(5)==0)continue;
                var center=wall.A+line*Pick(.19,.81);
                // Low pieces of masonry are well below a single step.
                int count=dice.Next(2,5);
                for(int i=0;i<count;i++)
                {
                    var angle=Pick(-1.8,1.8);
                    var p=center+line.Unit*Pick(-27,27)+wall.Outside*Pick(5,34)+Up*.07;
                    var axis=new V(Math.Cos(angle),Math.Sin(angle),0);
                    var u=axis*Pick(4,15);
                    var v=Up.Cross(axis)*Pick(3,8.5);
                    double rise=Pick(3.2,10.7);
                    // Project all three corners towards one apex. Even the
                    // sloped fragments retain planar sides when clipped.
                    var apex=p+Up*(rise*2.24)+v*.41;
                    V a=p-u-v,b=p+u-v*.86,c=p-u*.21+v*1.28;
                    V e=a+(apex-a)*.53,f=b+(apex-b)*.31,g=c+(apex-c)*.42;
                    void Face(int color,params V[] points)
                    {
                        var n=(points[1]-points[0]).Cross(points[2]-points[0]).Unit;
                        parts.Add(new(points,color,n,id));
                    }
                    Face(i==1?0x684D48:0x374858,a,b,f,e);
                    Face(0x253546,b,c,g,f);
                    Face(i==0?0x536273:0x3E4853,c,a,e,g);
                    Face(i==1?0x997160:i==3?Frost:Snow,e,f,g);
                    id--;
                }
                Finish(675);
            }
        }
    }
}
