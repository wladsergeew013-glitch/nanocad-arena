namespace CadDustLab;

internal enum MenuChoice { Edit, Start, Cancel, Network }

// Model-space UI. Cursor coordinates are in the same 1600 x 900 artwork
// plane as the transient. Layout drives both drawing and hit testing.
internal sealed partial class ModelMenu
{
    internal readonly record struct Rect(int X,int Y,int Width,int Height)
    {
        internal bool Has(double x,double y)=>x>=X&&x<X+Width&&y>=Y&&y<Y+Height;
    }
    private const int Start=12,Back=13,Network=14;
    private int CardCount=>Draft.Map.Demolition?Cards.Length:
#if LINUX
        14;
#else
        15;
#endif
    private static readonly Rect[] Cards={
        new(60,154,866,142),new(60,308,866,142),new(60,462,866,142),
        new(60,669,427,112),new(499,669,427,112),
        new(980,154,560,60),new(980,219,560,60),new(980,284,560,60),
        new(980,349,560,60),new(980,414,560,60),new(980,479,560,60),
        new(980,544,560,60),new(980,669,560,112),new(980,811,560,57),new(928,29,258,58),new(1198,29,342,58)
    };
    private static readonly ArenaDefinition[] Arenas={ArenaDefinition.Port,ArenaDefinition.Glacier,ArenaDefinition.Foundry};
    private static readonly Rect Hands=new(980,611,560,50);
    private static readonly Rect Restore=new(366,812,295,63);
    private readonly MatchPlan? lastChoice;
    private readonly int limit;
    private readonly bool started;
    private bool firing,mouse;
    private int focus;
    private double x=942,y=450;
#if NANOCAD26
    private static readonly Rect DisplayMode=new(692,29,229,58);
    internal bool InWindow {get;set;}
#endif
    internal MatchPlan Draft {get;private set;}
    internal int Focus=>focus;
    private ModelGallery? gallery;
    private DifficultyEditor? difficultyEditor;
    private bool pending=true;
    private bool visible;
    internal bool Dirty {get=>pending||visible&&gallery?.Due==true;private set=>pending=value;}
    internal ModelMenu(MatchPlan draft,int botLimit,bool started,MatchPlan? lastChoice=null)
    {
        Draft=draft;limit=botLimit;this.started=started;focus=Array.IndexOf(Arenas,Draft.Map);
        this.lastChoice=lastChoice;
    }
    private void RestoreChoice()
    {
        if(lastChoice is not {} saved)return;
        Draft=saved;
        focus=Array.IndexOf(Arenas,Draft.Map);
        Dirty=true;
    }
    private int Hit()
    {
        for(int i=0;i<CardCount;i++)if(Cards[i].Has(x,y))return i;
        return -1;
    }
    internal void Refresh(){firing=false;Dirty=true;}
    private MenuChoice Change(int index,int direction)
    {
        if(index<0)return MenuChoice.Edit;
        Dirty=true;
        focus=index;
        if(index==Network&&!Draft.Map.Demolition)return MenuChoice.Network;
        if(index>=14)
        {
            if(Draft.Map.Demolition)Draft=Draft.Step(index==14?MatchOption.Rounds:MatchOption.Switch,direction,limit);
            return MenuChoice.Edit;
        }
        if(index==Back)return MenuChoice.Cancel;
        if(index==Start)return MenuChoice.Start;
        if(index<3)Draft=Draft.WithMap(Arenas[index]);
        else if(index<5)Draft=Draft.WithSide(index==3?Team.T:Team.CT);
        else Draft=Draft.Step((MatchOption)(index-5),direction,limit);
        return MenuChoice.Edit;
    }
    internal MenuChoice Read(GameInput input)
    {
        bool click=input.Fire&&!firing;firing=input.Fire;
        if(input.Dx!=0||input.Dy!=0)
        {
            double scale=input.PointerScale>0?input.PointerScale:1;
            x=Math.Clamp(x+input.Dx*scale,2,1597);
            y=Math.Clamp(y+input.Dy*scale,2,896);
            mouse=Dirty=true;
        }
        if(difficultyEditor!=null)
        {
            void Tune(int code)
            {
                if(difficultyEditor==null)return;
                int result=difficultyEditor.Input(code);
                if(result>0)Draft=Draft with{TeamSettings=difficultyEditor.Settings};
                if(result!=0)difficultyEditor=null;
                Dirty=true;
            }
            if(input.Actions!=null)foreach(int action in input.Actions)Tune(action);
            if(click&&difficultyEditor!=null)
            {
                if(Cards[Start].Has(x,y)){Tune(13);return MenuChoice.Start;}
                Tune(difficultyEditor.Hit(x-980,y-154));
            }
            return MenuChoice.Edit;
        }
        if(gallery==null&&(input.Actions?.Contains((int)'H')==true||click&&Cards[5].Has(x,y)&&x<1235))
        {
            difficultyEditor=new(Draft,Draft.TeamSettings.Language);Dirty=true;
            return MenuChoice.Edit;
        }
        if(gallery!=null)
        {
            if(input.Fire&&!click)
            {
                int target=gallery.Hit(x,y);
                if(target>=0x3000)gallery.Press(target);else gallery.Drag(input.Dx,input.Dy);
            }
            if(input.Actions!=null)foreach(int k in input.Actions)
                if(!gallery.Press(k)){gallery=null;Dirty=true;return MenuChoice.Edit;}
            if(click&&!gallery.Press(gallery.Hit(x,y))){gallery=null;Dirty=true;}
            return MenuChoice.Edit;
        }
#if NANOCAD26
        if(input.Actions?.Contains((int)'O')==true||click&&DisplayMode.Has(x,y))
        {
            InWindow=!InWindow;
            Dirty=true;return MenuChoice.Edit;
        }
#endif
        if(input.Actions?.Contains((int)'C')==true||click&&x>=469&&x<685&&y>=29&&y<87)
        {
            gallery=new(Draft.TeamSettings.Language,null,Draft.TeamSettings.LeftHanded);
            gallery.Customize(Draft.TeamSettings.Side==Team.CT,true);Dirty=true;return MenuChoice.Edit;
        }
        if(input.Actions?.Contains((int)'G')==true||click&&x>=675&&x<951&&y>=812&&y<=875)
        {
            gallery=new(Draft.TeamSettings.Language,null,Draft.TeamSettings.LeftHanded);Dirty=true;return MenuChoice.Edit;
        }
        if(input.Actions!=null)foreach(int key in input.Actions)
        {
            if(key==27)return MenuChoice.Cancel;
            if(key=='9'){Draft=Draft.Step(MatchOption.Hand,1,limit);Dirty=true;continue;}
            if(key=='R'){mouse=false;RestoreChoice();continue;}
            if(key==13)return !mouse&&focus==Back?MenuChoice.Cancel:
                !mouse&&focus==Network&&!Draft.Map.Demolition?MenuChoice.Network:MenuChoice.Start;
            if(key is KeyActions.NextWeapon or KeyActions.PreviousWeapon)
            {
                int row=mouse?Hit():focus;
                if(row is >=5 and <Start)Change(row,key==KeyActions.PreviousWeapon?1:-1);
                continue;
            }
            if(key is '6' or '7'&&Draft.Map.Demolition)
            {
                mouse=false;Change(key=='6'?14:15,1);continue;
            }
            if(key is >= '1' and <= '5')
            {
                mouse=false;Change(key-'1',1);continue;
            }
            if(key is >=0x25 and <=0x28)
            {
                mouse=false;Dirty=true;
                int dir=key is 0x25 or 0x26?-1:1;
                int size=CardCount;
                if(key is 0x26 or 0x28)focus=(focus+dir+size)%size;
                else if(focus<Start||Draft.Map.Demolition&&focus>=14)Change(focus,dir);
            }
        }
        if(click)
        {
            mouse=true;Dirty=true;
            if(Restore.Has(x,y)){RestoreChoice();return MenuChoice.Edit;}
            if(Hands.Has(x,y))
            {
                if(x<1240||(x<1390)!=Draft.TeamSettings.LeftHanded)Draft=Draft.Step(MatchOption.Hand,1,limit);
                return MenuChoice.Edit;
            }
            int index=Hit();
            if(index==7&&x is >=1298 and <=1475)return Change(index,MatchPlan.SensitivityAt(x,1304,164)-Draft.TeamSettings.MouseSensitivity);
            return Change(index,x<(index==14?1057:1288)?-1:1);
        }
        return MenuChoice.Edit;
    }
}
