namespace CadDustLab;

internal readonly record struct CareWork(int Current,int Maximum,double Progress,V Contact,V? HullTarget=null);

public sealed partial class Combat
{
    // One uninterrupted E action on one target. The heal lock belongs to
    // the patient and remains in force if the player releases E early.
    private sealed class HandsOn
    {
        public readonly Bot? Ally;
        public readonly Base? Hull;
        public readonly int Serial;
        public readonly V Origin;
        public V Contact;
        public double Work;
        public int Pulses;
        public HandsOn(Bot? ally,Base? hull)
        {
            Ally=ally;Hull=hull;Serial=hull?.Serial??0;Origin=hull?.Position??default;
        }
        public CareWork View(int gear)=>Ally is {} a?
            new((int)Math.Ceiling(a.Health),100+gear*10,Math.Min(1,Work/DressingDuration),Contact):
            new(Hull!.Hull,HullCapacity(Hull.Unit),Math.Min(1,Work/DressingDuration),Contact,
                Hull.Position+new V(0,0,Strongholds.HullOffset(Hull.Unit)+8));
    }
    private HandsOn? fieldCare;
    private bool workingNow;
    private double restoredByHand;
    private int weldedByHand;

    private void EndFieldCare()
    {
        if(fieldCare is {Ally:{} b,Pulses:>0}&&b.Alive)b.BandageAt=Math.Max(b.BandageAt,Time+6);
        fieldCare=null;
    }

    private bool OfferCare(Player player,bool use,double dt)
    {
        if(CareerBook==null||classId is not (1 or 2)||ChoosingKit||landingPlayer||InSupport||Infiltrator)return false;
        string L(string a,string b)=>Language.Pick(a,b);
        var eye=player.Eye;
        var axis=HeatDirection(player.Camera);
        Bot? ally=null;
        Base? hull=null;
        V contact=default;
        double score=-1;
        if(classId==1)
        {
            foreach(var b in Bots)
            {
                if(b.Enemy||!b.Alive||b.Health>=100+10*home.Gear)continue;
                var delta=b.Eye-eye;
                if(delta.Length>DressingRange||!CanDress(b))continue;
                // Aim can fall anywhere from the helmet to the waist.
                double aim=Math.Max(delta.Unit.Dot(axis),(delta-new V(0,0,27)).Unit.Dot(axis));
                if(aim<.78||aim<=score||FireTrace(eye,b.Eye)<.999||
                   AssignedMedic(b.Id) is {Treating:>0})continue;
                score=aim;ally=b;contact=b.Eye-new V(0,0,18);
            }
        }
        else
        {
            foreach(var v in home.Vehicles)
            {
                if(v.Service?.Point!=null||!RepairContact(eye,Side<0,v,out var point)||
                   (eye-point).Length>104)continue;
                double aim=Math.Max((point-eye).Unit.Dot(axis),(v.Position-eye).Unit.Dot(axis));
                if(aim<.66||aim<=score)continue;
                score=aim;hull=v;contact=point;
            }
        }
        if(ally==null&&hull==null)return false;
        hold=0;
        if(Time<damageUntil)
        {
            hint=L("Выйдите из-под огня","Break contact first");
            return true;
        }
        hint=ally!=null?L("E   Перевязать союзника","E   Dress wounds"):L("E   Ремонт техники","E   Repair vehicle");
        if(!use||dt<=0)return true;
        if(fieldCare is {} old&&(old.Ally!=ally||old.Hull!=hull||hull!=null&&
           (old.Serial!=hull.Serial||(hull.Position-old.Origin).Length>18)))
        {
            EndFieldCare();
            releaseTool=true;
            return true;
        }
        if(fieldCare==null)
        {
            if(ally!=null&&AssignedMedic(ally.Id) is {} enRoute)ReleaseCare(enRoute,1);
            if(hull!=null)hull.Service=null;
            fieldCare=new(ally,hull);
        }
        workingNow=true;Scoped=false;
        var op=fieldCare;
        op.Contact=contact;
        op.Work+=dt*RoleRate(ally!=null?CareerRole.Medic:CareerRole.Engineer,true);
        while(op.Pulses<8&&op.Work+1e-8>=(op.Pulses+1)*.5)
        {
            if(op.Pulses++==0)Cue(ally!=null?Sound.HelpCare:Sound.WeldArc);
            if(ally!=null)
            {
                double before=ally.Health;
                HealFoot(ally,3,100+10*home.Gear,AidSource.Medic);
                restoredByHand+=ally.Health-before;
                if(restoredByHand>=24)
                {
                    restoredByHand-=24;
                    CreditService(CareerRole.Medic,15);
                    Show("Лечение   +15 XP","Treatment   +15 XP");
                }
                if(ally.Health>=100+10*home.Gear)break;
            }
            else if(hull!=null)
            {
                int before=hull.Hull;
                RepairHull(hull,Side<0,5,AidSource.Service);
                weldedByHand+=hull.Hull-before;
                if(weldedByHand>=40)
                {
                    weldedByHand-=40;
                    CreditService(CareerRole.Engineer,15);
                    Show("Ремонт   +15 XP","Repair   +15 XP");
                }
                if(hull.Hull>=HullCapacity(hull.Unit))break;
            }
        }
        if(op.Pulses>=8||ally!=null&&ally.Health>=100+10*home.Gear||
           hull!=null&&hull.Hull>=HullCapacity(hull.Unit))
        {
            EndFieldCare();releaseTool=true;hint="";
        }
        return true;
    }
}
