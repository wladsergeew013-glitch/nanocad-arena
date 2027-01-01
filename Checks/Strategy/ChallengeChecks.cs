namespace CadDustLab;
public sealed partial class Combat
{
    private static void CheckEnemyTuning(Scene scene,bool east)
    {
        void Verify(bool pass,string label)
        {
            if(!pass)throw new InvalidOperationException($"Enemy tuning / {scene.Arena.Snow} / {east} / {label}");
        }
        var preset=new CombatPreferences(9,1,4,10,east?Team.CT:Team.T,UiLanguage.English,false)
            {EnemyHealth=150,EnemyDamage=200,EnemyIncome=0};
        var g=new Combat(scene,true,preset,16044);
        var p=new Player(scene);
        g.RestartRound(p,true);g.Time=g.freezeEnds+1;
        var enemy=g.Bots.First(x=>x.Enemy);
        var friend=g.Bots.First(x=>!x.Enemy);
        Verify(g.Bots.All(x=>x.Health==(x.Enemy?150:100))&&g.OpponentBonus==0,"initial scaled HP");
        enemy.Health=60;
        g.TuneEnemy('6');Verify(enemy.Health==64&&friend.Health==100,"40% health retained");
        g.TuneEnemy('5');Verify(enemy.Health==60,"reversible");
        g.HealFoot(enemy,999,100,AidSource.Medic);
        Verify(enemy.Health==150&&!g.CanDress(enemy),"medic cap");
        enemy.Health=0;
        g.TuneEnemy('6');Verify(enemy.Health==0,"not a revive");
        g.ReturnBot(enemy,enemy.Home,true);Verify(enemy.Health==80,"revive at half strength");
        g.ReturnBot(enemy,enemy.Home,false);Verify(enemy.Health==160,"fresh wave");
        g.Armor=0;
        g.HurtPlayer(20,p,enemy.Eye,shooter:enemy);
        int hit=100-g.Health;
        g.Health=100;g.HurtPlayer(40,p);
        Verify(hit>0&&hit==100-g.Health,"incoming fire vs player");
        friend.Vest=0;
        g.Damage(friend,20,false,friend.Eye,enemy,item:"PULSE");
        double loss=100-friend.Health;
        friend.Health=100;g.Damage(friend,40,false,friend.Eye,item:"PULSE");
        Verify(loss>0&&loss==100-friend.Health,"incoming fire vs allied soldier");
        enemy.Vest=0;g.Damage(enemy,20,false,enemy.Eye,friend,item:"PULSE");
        double after=enemy.Health;
        enemy.Health=160;g.Damage(enemy,20,false,enemy.Eye,item:"PULSE");
        Verify(enemy.Health==after&&after<160,"friendly firepower stays standard");
        for(int i=0;i<22;i++){g.TuneEnemy('5');g.TuneEnemy('7');}
        Verify(g.HealthScale==50&&g.DamageScale==50,"minimum");
        g.TuneEnemy('R');
        Verify(g.HealthScale==100&&g.DamageScale==100&&g.OpponentBonus==10,"reset to default");
        g.TuneEnemy('X');Verify(g.OpponentBonus==0,"manual income");
        g.TuneEnemy('9');Verify(g.enemyIncome==null,"auto income");
    }
}
