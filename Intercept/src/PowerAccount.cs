namespace CadDustLab;
public sealed partial class Combat
{
    // One account for the whole faction, including replacement chassis and refunds.
    // The rolling 80-line ledger is only a view and may forget older transactions.
    private sealed class PowerAccount
    {
        public double Produced,Battery,Spent,Factory,Modules,Refunded;
        public int Built,ReserveBuilt,Destroyed;
        public void Record(Purchase kind,double energy)
        {
            if(kind==Purchase.Refund){Refunded-=energy;return;}
            Spent+=energy;
            if(kind==Purchase.Vehicle){Built++;Factory+=energy;}
            if(kind==Purchase.Module)Modules+=energy;
        }
    }
}
