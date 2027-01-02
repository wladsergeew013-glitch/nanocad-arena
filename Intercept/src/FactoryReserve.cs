namespace CadDustLab;
public sealed partial class Combat
{
    internal const int ReserveSeconds=90;

    // Each factory remembers a particular hull, even after the player changes
    // seats or selects a different design for the next production cycle.
    private sealed class FactoryLine
    {
        public int Unit,Serial;
        public Rig Spec;
        public Base? Issued;
        public double ReadyAt,RetryAt;
        public bool Manual;
        public Base? Active=>Issued is {Unit:>0} v&&v.Serial==Serial?v:null;
        public void Start(double now)
        {
            Issued=null;Serial=0;RetryAt=0;ReadyAt=now+ReserveSeconds;
        }
    }

    private bool manageFleet;
    private void FactoryClick(int action)
    {
        int row=(action-Hangar.FirstLine)/5;
        int choice=(action-Hangar.FirstLine)%5;
        if(row is <0 or >1)return;
        var line=home.HQ.Factories[row];
        if(choice==4&&line.Active is {} current)
        {
            ViewVehicle(current.Unit,current);
            // Free entry can only claim the sampled vehicle. Do not let a
            // stale click on a destroyed chassis turn into a paid order.
            if(current.FactoryWaiting&&EditedVehicle(bench)==current&&
                WorkshopOffer().Action is WorkshopAction.Claim or WorkshopAction.Blocked)ConfirmChassis();
            return;
        }
        if(row>=home.HQ.Works){Show("Нужен завод II   /   M → J → 2","Factory II required   /   M → J → 2");return;}
        if(!Tech.Has(home.Mask,Tech.FactoryReserve))
        {Show("Изучите «Заводской резерв» через M → 5 → R","Research Factory Reserve via M → 5 → R");return;}
        if(choice==4)
        {
            if(line.Unit!=0)ViewVehicle(line.Unit,fresh:true);
            return;
        }
        int unit=Hangar.Model(choice,Side<0);
        if(unit==3&&home.HQ.Works<2){Show("Нужен завод II   /   M → J → 2","Factory II required   /   M → J → 2");return;}
        if(home.Research<MinimumTech(unit))
        {Show("Нужно исследование шасси   /   M → 5","Research chassis via M → 5 → R");return;}
        if(line.Unit==unit){ViewVehicle(unit,fresh:true);return;}
        SetFactory(index:row,unit,home.HQ.Equipment[unit].Spec.WithTech(unit,Side<0,home.Mask));
    }

    private void SelectFactory(int index)
    {
        var line=home.HQ.Factories[index];
        if(!Tech.Has(home.Mask,Tech.FactoryReserve))
        {Show("M → 5   Заводской резерв   /   узел 25","M → 5   Factory reserve   /   node 25");return;}
        if(line.Active is {} current&&current.Unit==bench&&EditedVehicle(bench)!=current)
        {
            ViewVehicle(bench,current);
            if(current.FactoryWaiting)Show("B   Сесть бесплатно    /    R   Отправить в бой","B   Board free    /    R   Dispatch");
            return;
        }
        if(index>=home.HQ.Works)
        {Show("Постройте завод "+(index+1)+"   /   M → J","Build factory "+(index+1)+"   /   M → J");return;}
        if(bench==3&&home.HQ.Works<2)
        {Show("Для авиации нужен завод II","Aircraft require Factory II");return;}
        if(home.Research<MinimumTech(bench))
        {Show("Сначала откройте модель в M → 5","Unlock the model in M → 5 first");return;}
        SetFactory(index,bench,WorkshopState()?.Shown??CurrentRig(bench));
    }
    private void SetFactory(int index,int unit,Rig spec)
    {
        var line=home.HQ.Factories[index];
        if(line.Unit==0)line.Start(Math.Max(Time,freezeEnds));
        line.Unit=unit;line.Spec=spec;line.Manual=true;
        line.RetryAt=0;
        string name=ChassisName(unit,Side<0,Language);
        int no=index+1;
        string status=line.Active!=null?Language.Pick("После потери","After loss"):FactoryView(index).State;
        JournalEvent("Завод "+no+" · Резерв · "+name);
        Show($"Завод {no}   /   {name}   /   {status}",$"Factory {no}   /   {name}   /   {status}");
        Cue(Sound.Order);
    }

    private FactoryLineView FactoryView(int index)
    {
        string L(string ru,string en)=>Language.Pick(ru,en);
        var line=home.HQ.Factories[index];
        var current=line.Active;
        int left=current!=null||line.Unit==0?0:(int)Math.Ceiling(Math.Max(0,line.ReadyAt-Math.Max(Time,freezeEnds)-1e-6));
        string state=!Tech.Has(home.Mask,Tech.FactoryReserve)?L("M → 5   узел 25","M → 5   node 25"):
            current!=null?current.FactoryWaiting?L("Готова","Ready"):L("На поле","Deployed"):
            home.HQ.Works<=index||line.Unit==3&&home.HQ.Works<2?L("Нужен завод","Build factory"):
            line.Unit==0?L("Выбор","Select"):
            left>0?left+L(" с"," s"):L("Выезд","Exit");
        return new(line.Unit,current?.Unit??0,current?.VehicleId??0,left,state,current?.FactoryWaiting==true);
    }

    private void FactoryLoss(Base victim)
    {
        victim.FactoryWaiting=false;
        foreach(var line in victim.HQ.Factories)
        {
            if(line.Active!=victim)continue;
            line.Start(Time);
            if(Allied(victim))JournalEvent("Завод · Замена через "+ReserveSeconds+" с · "+ChassisName(line.Unit,Side<0,Language));
            return;
        }
    }

    private int ReserveChoice(Base team,bool east,int index)
    {
        var field=SurveyProduction(team,east);
        if(team.Research>=3&&team.HQ.Works>=2&&!field.PadThreat&&
            (field.Interceptors<field.AirThreats||index==1&&field.Planes==0))return 3;
        if(team.Research<2||index==0&&field.AirDefence<field.AirThreats)return 1;
        return field.NeedsGun||field.Tracks<field.Walkers?(east?4:2):(east?2:4);
    }

    private void FactoryTick(Base team,double active)
    {
        if(!Tech.Has(team.Mask,Tech.FactoryReserve))return;
        bool local=Allied(team),east=local?Side<0:Side>0;
        for(int i=0;i<team.HQ.Factories.Length;i++)
        {
            var line=team.HQ.Factories[i];
            if(line.Active!=null)continue;
            // Loss is usually recorded in HitUnit. Unusual removals must not
            // transfer this factory's entitlement to a paid replacement.
            if(line.Issued!=null)line.Start(Time);
            if(i>=team.HQ.Works||line.Unit==3&&team.HQ.Works<2)
            {
                if(line.Unit!=0)line.ReadyAt+=active;
                continue;
            }
            if(line.Unit==0)
            {
                if(local)continue;
                line.Unit=ReserveChoice(team,east,i);line.Start(Time);
            }
            if(Time+1e-6<line.ReadyAt||Time<line.RetryAt)continue;
            line.RetryAt=Time+.5;
            if(!local&&!line.Manual)line.Unit=ReserveChoice(team,east,i);
            if(team.Research<MinimumTech(line.Unit)||!FindPad(line.Unit,east,out var pad))continue;
            var vehicle=RollOut(team,line.Unit,east,pad,false,line.Manual?line.Spec:null,false,!line.Manual,i+1);
            team.HQ.GridAccount.ReserveBuilt++;
            line.Issued=vehicle;line.Serial=vehicle.Serial;line.ReadyAt=0;
            vehicle.FactoryWaiting=local;
            vehicle.CallCrew=!local;
            if(!local)continue;
            string name=ChassisName(vehicle.Unit,east,Language);
            string key=i==0?"U":"O";
            JournalEvent("Завод "+(i+1)+" · Бесплатная машина · "+name+" #"+vehicle.VehicleId);
            Show($"{name} #{vehicle.VehicleId}   /   Готово   E у завода → {key} → B",
                $"{name} #{vehicle.VehicleId}   /   Ready   E at factory → {key} → B");
            Cue(Sound.Order);
        }
    }
}
