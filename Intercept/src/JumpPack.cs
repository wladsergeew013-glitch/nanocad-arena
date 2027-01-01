namespace CadDustLab;
public readonly record struct JumpPack(bool Fitted,int Modules,double Charge,bool Burning,bool Grounded)
{
    internal double WaitForPulse {get;init;}=default;
    internal bool Armed {get;init;}=default;
    internal bool Release {get;init;}=default;
    internal static double Capacity(int parts)=>3.2-((parts&1)!=0?.44:0)-((parts&2)!=0?.36:0);
    internal static string Name(int parts,UiLanguage lang)=>parts switch
    {
        1=>lang.Pick("Регенератор","Regenerator"),
        2=>lang.Pick("Гироскоп","Gyroscope"),
        3=>lang.Pick("Оба модуля","Both modules"),
        _=>lang.Pick("Без модулей","Clean mount")
    };
    internal static string Ability(int parts,UiLanguage lang)=>parts switch
    {
        1=>lang.Pick("На земле возвращает 6 ед. щита в секунду.","On the ground, restores 6 shield per second."),
        2=>lang.Pick("Убирает штраф к точности при тяге.","Removes the spread penalty under thrust."),
        3=>lang.Pick("Восстановление щита и стабилизация оружия.","Shield recovery and weapon stabilization."),
        _=>lang.Pick("Самый долгий полёт на одном заряде.","Longest flight on a single charge.")
    };
}
public sealed partial record CombatSnapshot
{
    public JumpPack Turbines {get;init;}
}
public sealed partial class Combat
{
    private bool Interceptor=>Progression&&PlayerTeam==Team.CT&&suit==2;
    private double thrustCharge=1,holdLift,chargeAt,jetLaunch,boosterAt;
    private bool thrusting,jetFloor,spentLatch;
    private int jetModules;
    private bool Stabilized=>thrusting&&(jetModules&2)!=0;
    private JumpPack Turbines=>Interceptor?new JumpPack(true,jetModules,thrustCharge,thrusting,jetFloor)
    {
        WaitForPulse=Math.Max(0,waveReady-Time),Armed=paidBurn>=LandingWave.MinBoost&&highWater>=jetLaunch-64+LandingWave.MinDrop&&Time>=waveReady,Release=spentLatch
    }:default;

    private void ResetTurbines(bool full)
    {
        paidBurn=0;highWater=double.NegativeInfinity;
        thrusting=false;holdLift=0;chargeAt=Time+(full?0:.78);boosterAt=Time+5;jetFloor=true;
        if(full){thrustCharge=1;spentLatch=false;}
    }
    private double JetControl(Player p,GameInput input,double dt,bool canMove)
    {
        bool was=thrusting;
        thrusting=false;
        jetFloor=p.Grounded;
        if(!input.SpaceHeld)spentLatch=false;
        if(!Interceptor||!canMove||p.Crouched||Throwing||InSupport||DroppingTube||placingKit||fieldCare!=null)
        {
            holdLift=0;
            return 0;
        }
        if(p.Grounded)
        {
            jetLaunch=p.Eye.Z;
            if(Time>=chargeAt)thrustCharge=Math.Min(1,thrustCharge+dt/4.2);
            if((jetModules&1)!=0&&Time>=boosterAt&&Armor<SuitArmor(2))
            {
                Armor=Math.Min(SuitArmor(2),Armor+3);
                boosterAt=Time+.5;
            }
        }
        if(spentLatch||!input.SpaceHeld||input.Duck){holdLift=0;return 0;}
        if(holdLift==0&&(!p.Grounded&&p.Eye.Z>jetLaunch+468||thrustCharge<.08))return 0;
        holdLift+=dt;
        if(holdLift<.16||thrustCharge<=0)return 0;
        if(!was)Cue(Sound.ServoLoad);
        thrustCharge=Math.Max(0,thrustCharge-dt/JumpPack.Capacity(jetModules));
        chargeAt=Time+.78;thrusting=true;
        if(thrustCharge<=0)spentLatch=true;
        // Hold to rise, then cruise. Look upwards to extend the climb.
        var ceiling=jetLaunch+Math.Clamp(215+315*Math.Sin(p.Pitch),97,428);
        return Math.Clamp((ceiling-p.Eye.Z)*3,.001,218);
    }
    private string RangedKit()
    {
        if(primary.Length>0)return primary;
        if(secondary.Length>0)return secondary;
        if(stored.Count>0){ActivatePrimary(stored[0]);return primary;}
        // An empty platform still has its integral sidearm socket. No free ammunition.
        return secondary="usp";
    }
    private void DescribeJets()
    {
        Show("Перехватчик   /   Удерживайте пробел для полёта   /   Ранец в инвентаре",
            "Interceptor   /   Hold Space to fly   /   Fit pack in Inventory");
    }
}
