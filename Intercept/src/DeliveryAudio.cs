namespace CadDustLab;
public sealed partial class Combat
{
    // One timestamp per event. A late frame or repeated network packet
    // must not restart a brake or repeat the landing impact.
    private void ApproachAudio(double dt)
    {
        if(!SoundOn||planning||Stepped==null&&Played==null)return;
        bool Crossing(double at)=>Time+1e-8>=at&&Time+1e-8-dt<at;
        foreach(var c in crates)if(c.Airlift&&Crossing(c.Ready-.79))
            WorldSound(Sound.Descent,c.Ground+new V(0,0,146),false,.8f);
        foreach(var p in postsInPlay)if(Crossing(p.Ready-.79))
            WorldSound(Sound.Descent,p.Eye+new V(0,0,70));
        foreach(var p in pods)if(p.Id!=0&&Crossing(p.Arrival-1.56))
            WorldSound(Sound.Approach,p.Position);
        foreach(var p in pods)if(Crossing(p.Arrival-1.08))
        {
            if(p.Id==0)Cue(Sound.Retro);
            else WorldSound(Sound.Retro,p.Position+new V(0,0,p.Height(Time)));
        }
    }

    private void GuestDrops(CombatSnapshot now,CombatSnapshot previous)
    {
        bool Fresh(double at)=>at>previous.Time&&at<=now.Time&&now.Time-at<=.24;
        void At(Sound sound,V pos,bool loud=false)=>WorldSound(sound,pos,loud,1,now.PlayerEye,now.PlayerYaw);
        foreach(var c in now.Front.Crates??Array.Empty<CacheBox>())
        {
            if(!c.Airlift)continue;
            if(Fresh(c.Ready-.79))At(Sound.Descent,c.Ground+new V(0,0,146));
            if(Fresh(c.Ready))At(Sound.Pallet,c.Ground+new V(0,0,15));
        }
        foreach(var p in now.Calls.Pads??Array.Empty<Emplacement>())
        {
            if(Fresh(p.Ready-.79))At(Sound.Descent,p.Eye+new V(0,0,70));
            if(Fresh(p.Ready))At(Sound.Plant,p.Eye);
            if(p.East&&p.Turned>=0&&Fresh(p.Turned))
                WorldSound(Sound.Slew,p.Eye,false,.66f,now.PlayerEye,now.PlayerYaw);
            if(p.Fold>0&&Fresh(p.Fold))At(p.Hull<=0?Sound.Pulse:Sound.Fold,p.Eye,p.Hull<=0);
        }
        foreach(var p in now.Pods)if(Fresh(p.Arrival-1.56))At(Sound.Approach,p.Position);
        foreach(var p in now.Pods)if(Fresh(p.Arrival-1.08))
            At(Sound.Retro,p.Position+new V(0,0,p.Height(now.Time)));
        foreach(var p in now.Posts)if(Fresh(p.Landed))At(Sound.Footing,p.Position,true);
    }
    private void EmplacedTrace(V a,V b,bool ion,bool personal=false,int portSlot=0,bool contact=true)
    {
        if(trails.Count>=32)trails.RemoveAt(0);
        trails.Add(new(a,b,Time,ion?0x68FFE0:0xFFCC6C)
            {Kind=ion?TrailKind.Plasma:TrailKind.Bullet,MountedGun=true,Machine=ion,Size=ion?4:1.55,PortSlot=portSlot,Miss=!contact,Life=portSlot>0?.179:ion?.16:.106});
        if(personal)Cue(ion?Sound.Sentry:Sound.Rotary);
        else
        {
            WorldSound(ion?Sound.Sentry:Sound.Rotary,a);
            FlyBy(a,b);
        }
    }
}
