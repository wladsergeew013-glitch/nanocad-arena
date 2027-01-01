using System.IO;
using System.Text.Json;
namespace CadDustLab;

// HSV is stored as integers so sliders round-trip through all three hosts.
internal readonly record struct Lacquer(int Hue,int Saturation,int Value,int Gloss)
{
    internal bool Valid=>Hue is >=0 and <360&&Saturation is >=0 and <=100&&
        Value is >=0 and <=100&&Gloss is >=0 and <=100;
    internal int Ink
    {
        get
        {
            double h=Hue/60d,v=Value*2.55,s=Saturation/100d;
            int k=(int)h;
            double low=v*(1-s),rise=v*(1-s*(1-(h-k))),fall=v*(1-s*(h-k));
            var (r,g,b)=k switch{0=>(v,rise,low),1=>(fall,v,low),2=>(low,v,rise),
                3=>(low,fall,v),4=>(rise,low,v),_=>(v,low,fall)};
            return ((int)Math.Round(r)<<16)|((int)Math.Round(g)<<8)|(int)Math.Round(b);
        }
    }
    internal static Lacquer From(int ink,int shine=24)
    {
        int r=(ink>>16)&255,g=(ink>>8)&255,b=ink&255;
        int max=Math.Max(r,Math.Max(g,b)),range=max-Math.Min(r,Math.Min(g,b));
        double h=range==0?0:max==r?(g-b)/(double)range:max==g?2+(b-r)/(double)range:4+(r-g)/(double)range;
        return new(((int)Math.Round(h*60)+360)%360,max==0?0:(int)Math.Round(100d*range/max),
            (int)Math.Round(max/2.55),shine);
    }
    internal int At(int i)=>i switch{0=>Hue,1=>Saturation,2=>Value,_=>Gloss};
    internal Lacquer Move(int i,int value)
    {
        value=Math.Clamp(value,0,i==0?359:100);
        return i switch{0=>this with{Hue=value},1=>this with{Saturation=value},
            2=>this with{Value=value},_=>this with{Gloss=value}};
    }
}

internal sealed record Uniform(Lacquer Plate,Lacquer Inlay,Lacquer Frame,Lacquer Fabric,int Mask=0)
{
    internal static Uniform Factory(bool east)=>east?
        new(Lacquer.From(0x149D99),Lacquer.From(0xBEDCE4),Lacquer.From(0x4C657C,42),Lacquer.From(0x162638,8)):
        new(Lacquer.From(0xE15E2D),Lacquer.From(0xEDE1C6),Lacquer.From(0x506178,42),Lacquer.From(0x344152,8));
    internal bool Valid=>Plate.Valid&&Inlay.Valid&&Frame.Valid&&Fabric.Valid&&Mask is >=0 and <16;
    internal Lacquer At(int index)=>index switch{0=>Plate,1=>Inlay,2=>Frame,_=>Fabric};
    internal Uniform Change(int index,Lacquer tone)
    {
        var next=this with { Mask=Mask|(1<<index) };
        return index switch{0=>next with{Plate=tone},1=>next with{Inlay=tone},
            2=>next with{Frame=tone},_=>next with{Fabric=tone}};
    }
}

// Save both drafts in a single replacement. Until Save, only the turntable
// sees edits. A client never supplies the other host's palette over the wire.
internal sealed record ArmyScheme(int Version,Uniform Dominion,Uniform Collective)
{
    internal static readonly ArmyScheme Default=new(1,Uniform.Factory(false),Uniform.Factory(true));
    internal Uniform For(bool east)=>east?Collective:Dominion;
    internal ArmyScheme Set(bool east,Uniform scheme)=>east?this with{Collective=scheme}:this with{Dominion=scheme};
    private static string FileName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Intercept","uniforms.json");
    internal static ArmyScheme Read(string? path=null)
    {
        try
        {
            var f=new FileInfo(path??FileName);
            if(!f.Exists||f.Length is <2 or >4096)return Default;
            if(JsonSerializer.Deserialize<ArmyScheme>(File.ReadAllText(f.FullName)) is
                {Version:1,Dominion.Valid:true,Collective.Valid:true} valid)return valid;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException){}
        return Default;
    }
    internal bool Save(string? path=null)
    {
        if(this is not {Version:1,Dominion.Valid:true,Collective.Valid:true})return false;
        string? staged=null;
        try
        {
            string target=Path.GetFullPath(path??FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            staged=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            File.WriteAllText(staged,JsonSerializer.Serialize(this));
            File.Move(staged,target,true);
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException){return false;}
        finally
        {
            if(staged!=null)
                try{File.Delete(staged);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}

internal sealed class ArmyPaint
{
    internal sealed class Rack
    {
        internal readonly ArmyScheme Book;
        private readonly ArmyPaint? west,east;
        internal Rack(ArmyScheme book)
        {
            Book=book;
            if(book.Dominion.Mask!=0)west=new ArmyPaint(book.Dominion,false);
            if(book.Collective.Mask!=0)east=new ArmyPaint(book.Collective,true);
        }
        internal ArmyPaint? For(bool collective)=>collective?east:west;
    }

    private static volatile Rack current=new(ArmyScheme.Default);
    internal static Rack Active=>current;
    internal static void Load(string? file=null)=>current=new(ArmyScheme.Read(file));
    internal static bool Apply(ArmyScheme choice,string? file=null)
    {
        if(!choice.Save(file))return false;
        current=new(choice);
        return true;
    }

    private readonly bool collective;
    private readonly int mask;
    private readonly int[] ink=new int[4];
    private readonly double[] shine=new double[4];
    private ArmyPaint(Uniform u,bool east)
    {
        mask=u.Mask;collective=east;
        for(int i=0;i<4;i++){ink[i]=u.At(i).Ink;shine[i]=u.At(i).Gloss*.01;}
    }
    // Match original paint codes *before* face lighting, never on a frame
    // of pixels. Medical markers and optics are intentionally not in the list.
    private int Slot(int raw)=>collective?raw switch
    {
        0x149D99 or 0x30435F or 0x277D85 or 0x197984 or 0x49BDB6 or 0x337F98 or 0x246072 or
        0x245664 or 0x247C82 or 0x28738C=>0,
        0xBEDCE4 or 0xBBD8E0 or 0xF5FFFF or 0x97D6D6 or 0xC5E5D9 or 0xC2D3D7 or 0xBAD7DC or 0xB9D2D1=>1,
        0x4C657C or 0x71899D or 0x51677C or 0x456789 or 0x527989 or 0x314D5E or 0x83ADB3=>2,
        0x122334 or 0x162638 or 0x172333 or 0x253448 or 0x203147 or 0x20344E or 0x29435A=>3,
        _=>-1
    }:raw switch
    {
        0xE15E2D or 0xCF532D or 0xBB4925 or 0xF57C32 or 0xF57C22 or 0xF78240 or 0xFF8642 or
        0xFF8A3E or 0xF77431 or 0xAC4924 or 0x793A29 or 0x743121 or 0x63302A or 0x562C21 or 0x88341D or
        0xFF763E or 0xDC7835 or 0xCC532D=>0,
        0xDDE3D8 or 0xEDE1C6 or 0xAEA89D or 0xC4BDAB or 0xCEC2AB or 0xD6CEBD or 0xA9A392 or 0xC2D3D7=>1,
        0x506178 or 0x304660 or 0x324760 or 0x3D5063 or 0x526576 or 0x839BB1 or 0x172638 or 0x51677C or 0x456789=>2,
        0x344152 or 0x514F4D or 0x444348 or 0x232B36 or 0x222731 or 0x394252 or 0x434A57 or
        0x172333 or 0x253448 or 0x243E58 or 0x224265 or 0x315778=>3,
        _=>-1
    };

    internal int Shade(int raw,int plain,V normal,V halfLight,int suggested=-1)
    {
        int slot=suggested<0?Slot(raw):suggested;
        if(slot<0||(mask&(1<<slot))==0)return plain;
        int Peak(int v)=>Math.Max((v>>16)&255,Math.Max(v>>8&255,v&255));
        double baseValue=collective?slot switch{0=>157,1=>228,2=>124,_=>56}:
            slot switch{0=>225,1=>237,2=>120,_=>82};
        double light=Math.Clamp(Peak(plain)/baseValue,.24,1.27);
        double spec=shine[slot],dot=Math.Max(0,halfLight.Dot(normal));
        double gloss=dot*dot;gloss*=gloss;gloss*=gloss;
        // Narrow bright reflections move with the viewer. Keep the dark end
        // above black so engraved panels and supports remain visible.
        double highlight=spec*(7+gloss*(28+gloss*118));
        int Channel(int v)=>Math.Clamp((int)(Math.Max(12,v&255)*light+highlight),0,255);
        int color=ink[slot];
        return Channel(color>>16)<<16|Channel(color>>8)<<8|Channel(color);
    }
}
