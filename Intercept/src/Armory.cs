namespace CadDustLab;

// The role key is a stable inventory, research and network identifier. The visible
// name, frame, firing pattern and timbre belong to the faction holding that role.
internal readonly record struct Emitter(string Name,int Light,string Ru,string En);

internal static class Armory
{
    internal static Emitter Collective(string key)=>key switch
    {
        "glock"=>new("FLUX 20",0x5EFFE6,"Короткий луч   /   Самозащита","Short beam   /   Personal defense"),
        "usp"=>new("VEIL 12",0x98BFFF,"Тихий луч   /   Узкая кромка","Quiet ray   /   Fine edge"),
        "deagle"=>new("ION 7",0xC891FF,"Ионный пробой   /   Сильный импульс","Ion bolt   /   Heavy pulse"),
        "arc"=>new("NIMBUS 16",0x92F2FF,"Дуга   /   Двойной разряд","Arc   /   Twin discharge"),
        "m3"=>new("IRIS 8",0x65FFB3,"Семь лучей   /   Ближний бой","Seven rays   /   Point blank"),
        "xm1014"=>new("FAN 7",0xFE9EDD,"Веер   /   Шесть лучей","Fan   /   Six rays"),
        "mp5"=>new("SPARK 30",0x6BFFE7,"Очередь фотонных игл","Photon needles   /   Rapid fire"),
        "ump45"=>new("CHORD 25",0xA9A1FF,"Связка тяжёлых импульсов","Linked heavy pulses"),
        "tmp"=>new("LUMEN 24",0x91E6FF,"Тихие вспышки   /   Ближний бой","Quiet flashes   /   Close range"),
        "vesper"=>new("WISP 42",0xACFF76,"Частые разряды   /   По пехоте","Fast discharge   /   Infantry"),
        "galil"=>new("TRACE 35",0x70FFF2,"Тонкий луч   /   Средняя дистанция","Thin beam   /   Medium range"),
        "ak47"=>new("SPLIT 30",0xFF91AA,"Тяжёлый луч с раздвоенным следом","Heavy beam   /   Split trail"),
        "m4a1"=>new("VECTOR 30",0x7BC3FF,"Направленные разряды","Focused discharges"),
        "aug"=>new("LENS 30",0x91FFB8,"Дальняя оптика   /   Точный луч","Long optics   /   Precision beam"),
        "scout"=>new("GLINT 10",0x9EFFFD,"Мгновенный лазерный импульс","Laser flash   /   Long range"),
        "awp"=>new("ZENITH 8",0xD5A1FF,"Дальний луч   /   Мощный разряд","Heavy ray   /   Long range"),
        "kite"=>new("HELIOS 24",0xFFE56D,"Солнечный импульс по броне","Solar pulse   /   Armor"),
        "orion"=>new("PULSAR 6",0xE9A5FF,"Сжатая вспышка   /   Дальняя","Condensed flash   /   Long range"),
        "m249"=>new("LATTICE 60",0x68EEFF,"Частая решётка разрядов","Rapid lattice bursts"),
        "cyclone"=>new("CORONA 120",0xA07DFF,"Бегущая дуга   /   Подавление","Cycling arc   /   Suppression"),
        "comet"=>new("NOVA X3",0xDD95FF,"Плазменное ядро   /   По броне","Plasma core   /   Armor"),
        "aurora"=>new("FLARE",0xFFB36B,"Поток раскалённого газа","Superheated gas stream"),
        "moss"=>new("LYSIS IX",0xBBFF3D,"Кислотный сгусток   /   По дуге","Corrosive glob   /   Arcing shot"),
        "phase"=>new("NULL",0x59D6FF,"Луч распада   /   Тяжёлая цель","Decay beam   /   Heavy target"),
        "knife"=>new("SHARD",0x91FFEB,"Парные энергоклинки","Twin energy blades"),
        "salvo"=>new("TRIAD",0x98B7FF,"Три пуска   /   180 по технике","Three charges   /   180 vs vehicle"),
        "arc-shell"=>new("ION",0x5FFEE3,"Подствольный заряд","Launcher grenade"),
        "icebreaker"=>new("RIFT",0xAA8CFF,"Разовый заряд по технике","Disposable anti-vehicle charge"),
        _=>throw new ArgumentOutOfRangeException(nameof(key),key,null)
    };
    public static Sound Report(WeaponSpec model,bool machine)=>model.Id switch
    {
        "glock"=>machine?Sound.Flux:Sound.Lark,
        "usp"=>machine?Sound.VeilRay:Sound.Mica,
        "deagle"=>machine?Sound.Ion:Sound.Anvil,
        "arc"=>machine?Sound.Nimbus:Sound.Arc16,
        "m3"=>machine?Sound.Iris:Sound.Ram,
        "xm1014"=>machine?Sound.Fan:Sound.Gate,
        "mp5"=>machine?Sound.Spark:Sound.Swift,
        "ump45"=>machine?Sound.Chord:Sound.Swift25,
        "tmp"=>machine?Sound.Lumen:Sound.Wren,
        "vesper"=>machine?Sound.Wisp:Sound.Vesper,
        "galil"=>machine?Sound.Trace:Sound.Strut,
        "ak47"=>machine?Sound.Split:Sound.Ember,
        "m4a1"=>machine?Sound.Vector:Sound.Delta,
        "aug"=>machine?Sound.Lens:Sound.Ilos,
        "scout"=>machine?Sound.Glint:Sound.Span,
        "awp"=>machine?Sound.Zenith:Sound.SpanHeavy,
        "kite"=>machine?Sound.Helios:Sound.Kite,
        "orion"=>machine?Sound.Pulsar:Sound.Orion,
        "m249"=>machine?Sound.Lattice:Sound.Weld,
        "cyclone"=>machine?Sound.Corona:Sound.Cyclone,
        "comet"=>machine?Sound.Nova:Sound.Comet,
        "aurora"=>machine?Sound.Flare:Sound.Torch,
        "moss"=>machine?Sound.Lysis:Sound.Moss,
        "phase"=>machine?Sound.NullRay:Sound.Phase,
        "knife"=>machine?Sound.Shard:Sound.Blade,
        "salvo"=>machine?Sound.Triad:Sound.Salvo,
        "icebreaker"=>machine?Sound.Rift:Sound.Ignition,
        _=>throw new ArgumentOutOfRangeException(nameof(model),model.Id,null)
    };

    internal static string Family(int family,UiLanguage lang)=>family switch
    {
        0=>lang.Pick("Излучатели","Emitters"),1=>lang.Pick("Веерные","Fan emitters"),
        2=>lang.Pick("Импульсные","Pulse arrays"),3=>lang.Pick("Лучевые","Beam arrays"),
        4=>lang.Pick("Дальнобойные","Long range"),_=>lang.Pick("Тяжёлые","Heavy arrays")
    };
    public static string Name(WeaponSpec model,bool machine)=>machine?Collective(model.Id).Name:model.Name;
    public static bool Machine(CombatSnapshot game)=>!game.Bomb.Enabled&&game.PlayerTeam==Team.CT;
}
