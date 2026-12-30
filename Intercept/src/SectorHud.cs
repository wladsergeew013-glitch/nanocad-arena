namespace CadDustLab;

// The banner and the small direction arrow must use the same destination.
internal static class SectorHud
{
    private const int Ink=0xF5FAFC,Muted=0xABC3D7,Panel=0x0C1928,Slate=0x23384B,
        Gold=0xFFDB72,Hot=0xFF795C,Blue=0x88DAFF;

    internal readonly record struct Goal(V Where,int Id,string Caption,bool Defend=false);
    internal static Goal Current(CombatSnapshot game)
    {
        string L(string ru,string en)=>game.Language.Pick(ru,en);
        var field=game.Field;
        var home=game.Economy.Home;
        int mine=home.East?-1:1,gate=Strongholds.Gate(home.East);
        var sites=game.Sectors;
        Goal At(int i,string title,bool guard=false)=>new(Sector.Location(i),i,title+" "+(char)('A'+i),guard);
        Goal Mark(V p,bool guard)=>new(p,-1,guard?L("УДЕРЖИВАЙТЕ РУБЕЖ","HOLD POSITION"):L("К МЕТКЕ","MOVE TO MARK"),guard);
        if(field.Ping is {} pin&&field.Signal!=RadioCall.Mark)return Mark(pin,field.Signal==RadioCall.Guard);
        if((uint)field.Priority<(uint)sites.Length&&sites[field.Priority].Owner!=mine)
            return At(field.Priority,L("АТАКУЙТЕ","ATTACK"));
        if(field.Rally is {} rally)return Mark(rally,field.Hold);
        if(Strongholds.Open(sites,home.East))return At(gate,L("ВЕРНИТЕ","RETAKE"),true);
        if(sites.Length>gate&&sites[gate].Attacked(mine))
            return At(gate,L("ЗАЩИТИТЕ","DEFEND"),true);
        if(home.Alert&&home.CoreHitFor<=0)
            return new(Strongholds.Position(home.East),-1,L("ЗАЩИТИТЕ БАЗУ","DEFEND BASE"),true);
        if(Strongholds.Open(sites,!home.East))
            return new(Strongholds.Beacon(!home.East),-1,L("РАЗРУШЬТЕ ЯДРО","DESTROY CORE"));
        return At(Strongholds.Objective(sites,home.East),L("ЗАХВАТИТЕ","CAPTURE"));
    }

    internal static V Draw(List<ScreenPolygon> shapes,List<ScreenLabel> labels,CombatSnapshot game)
    {
        var order=Current(game);
        var home=game.Economy.Home;
        V eye=game.Drive.Active?home.Position:game.PlayerEye;
        double scale=Combat.InterfaceScale(game.InterfaceSize);
        double offsetX=0,offsetY=0;
        string L(string ru,string en)=>game.Language.Pick(ru,en);
        void Rect(double x,double y,double w,double h,int c)=>PortHud.Box(shapes,x+offsetX,y+offsetY,w,h,c);
        void Poly(int c,params double[] xy)
        {
            var p=new V[xy.Length/2];
            for(int i=0;i<p.Length;i++)p[i]=new(xy[2*i]+offsetX,xy[2*i+1]+offsetY,0);
            shapes.Add(new(p,c));
        }
        void Text(double x,double y,string s,double height,int c=Ink)
        {
            double h=height*scale;
            labels.Add(new(new V(x+offsetX-h*s.Length*.3,y+offsetY-h*.39,90),s,h,c));
        }
        void Plate(double x,double y,double w,double h,int cut,int c)
            =>Poly(c,x,y+h,x+w,y+h,x+w,y+cut,x+w-cut,y,x+cut,y,x,y+cut);
        double Range2(V to)
        {
            var d=to-eye;
            return d.X*d.X+d.Y*d.Y;
        }

        bool magnified=game.Scoped&&!game.Calls.Single&&!game.Drive.Active&&!game.Calls.Seated&&
            Optics.FullScreen(game.Weapon,game.Modules);
        if(magnified)offsetY=15;
        // Seven fixed slots in map order. A border locates the objective
        // without replacing the owner's colour or capture progress.
        Plate(-210,385,420,48,11,Panel);
        int west=0,east=0;
        Sector? local=null;
        double nearest=330*330;
        foreach(var s in game.Sectors)
        {
            if(s.Owner>0)west++;
            if(s.Owner<0)east++;
            double range=Range2(s.Center);
            if(range<nearest&&(s.Contains(eye)||s.Contested||s.Capturing!=0))
            {nearest=range;local=s;}
            int x=(s.Id-3)*42;
            bool target=s.Id==order.Id;
            if(target)
            {
                Rect(x-19,389,38,40,Gold);
                Rect(x-17,391,34,36,Panel);
                Poly(Gold,x-6,388,x+6,388,x,382);
            }
            int owner=Banner.Owner(s.Owner);
            int face=s.Contested?Gold:s.Owner!=0?owner:Slate;
            Plate(x-15,395,30,30,5,face);
            Text(x,410,s.Name,21,s.Owner==0&&!s.Contested?Ink:Panel);
            if(s.Contested)
            {
                Rect(x-14,392,13,3,Banner.Human);Rect(x+1,392,13,3,Banner.Machine);
            }
            else if(!s.Secure&&(s.Capturing!=0||s.Lift!=0))
            {
                double w=Math.Abs(s.Lift)*28;
                Rect(x-14,392,28,3,Slate);
                Rect(s.Lift>0?x-14:x+14-w,392,w,3,Banner.Owner(Math.Sign(s.Lift)));
            }
        }
        void Side(bool machine,int count)
        {
            int dir=machine?1:-1,x=dir*191,c=Banner.Color(machine);
            int pole=x+dir*6;
            Rect(dir*150-1,395,2,28,Slate);
            Rect(pole-1,400,2,19,c);
            Poly(c,pole,419,pole-dir*14,419,pole-dir*11,414,pole-dir*14,409,pole,409);
            Text(dir*168,410,count.ToString(),24,c);
            if(home.East==machine)Rect(dir*180-18,388,36,3,c);
        }
        Side(false,west);Side(true,east);

        void Core(BaseView team)
        {
            if(team.CoreHitFor<=0||team.MaxIntegrity<=0)return;
            int x=team.East?214:-324,c=Banner.Color(team.East);
            bool locked=!Strongholds.Open(game.Sectors,team.East);
            Plate(x,386,110,47,9,Panel);
            Rect(x+9,392,92,4,Slate);
            Rect(x+9,392,92d*team.Integrity/team.MaxIntegrity,4,c);
            int edge=locked?Blue:Hot;
            int px=x+19;
            Poly(edge,px-10,420,px,424,px+10,420,px+8,408,px,402,px-8,408);
            if(locked)
            {
                Rect(px-4,410,8,6,Panel);
                Rect(px-3,415,6,5,Panel);Rect(px-1,416,2,2,edge);
            }
            else
            {
                Rect(px-1.5,412,3,8,Panel);Rect(px-1.5,407,3,3,Panel);
            }
            Text(x+69,413,team.Integrity+" HP",17);
        }
        Core(home);Core(game.Economy.Rival);

        // The inspection card occupies y=266..334, and the kill feed starts
        // at x=329. Dock capture next to the order, never over the target.
        bool nearby=local.HasValue&&!game.Dead;
        if(magnified){offsetX=-545;offsetY=48;}
        else if(nearby)offsetX=-148;
        int accent=order.Defend?Blue:Gold;
        Plate(-177,346,354,36,9,Panel);
        Text(-132,365,game.MatchClock(),20);
        Rect(-91,355,2,19,Slate);
        if(order.Defend)
            Poly(accent,-77,370,-69,373,-61,370,-62,361,-69,355,-76,361);
        else
            for(int i=-82;i<=-73;i+=9)Poly(accent,i,371,i+5,371,i+11,365,i+5,359,i,359,i+6,365);
        Text(25,365,order.Caption,17,accent);
        Rect(112,355,2,19,Slate);
        int distance=(int)Math.Round(Math.Sqrt(Range2(order.Where))/36);
        Text(143,365,distance+L(" м"," m"),16,Muted);
        if(nearby&&local is {} point)
        {
            if(!magnified){offsetX=180;offsetY=39;}
            int mine=home.East?-1:1;
            string state=point.Contested?L("СПОРНАЯ","CONTESTED"):
                point.Capturing!=0?(point.Capturing==mine?L("ЗАХВАТ","CAPTURING"):L("АТАКА ВРАГА","UNDER ATTACK")):
                game.Drive.Active&&point.Owner!=mine?L("НУЖНА ПЕХОТА","NEED INFANTRY"):
                point.Owner==0?L("СВОБОДНА","OPEN"):point.Owner==mine?L("НАША ТОЧКА","HELD"):L("ПРОТИВНИК","ENEMY HELD");
            int col=PlanDrawing.SectorColor(point,home.East);
            Plate(-145,304,290,39,9,Panel);
            Rect(-139,314,26,25,col);
            Text(-126,327,point.Name,18,Panel);
            Text(-46,327,state,15);
            Text(30,327,point.West.ToString(),17,Banner.Human);
            Text(49,327,":",16,Muted);
            Text(68,327,point.East.ToString(),17,Banner.Machine);
            Text(114,327,Math.Abs(point.Lift).ToString("0%"),16,Banner.Owner(Math.Sign(point.Lift)));
            double width=Math.Abs(point.Lift)*135;
            Rect(-135,307,270,4,Slate);
            Rect(point.Lift>0?-width:0,307,width,4,Banner.Owner(Math.Sign(point.Lift)));
            Rect(-1,305,2,8,Ink);
        }
        return order.Where;
    }
}
