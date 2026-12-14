// One use per attack, independent of the projectile count.
public sealed class WeaponLoad
{
    public int Capacity { get; }
    public int Left { get; private set; }
    readonly float duration;
    float remaining;
    public bool Reloading => remaining>0;
    public float Progress => 1-remaining/duration;

    public WeaponLoad(int id){
        var config=TowerBalance.Reload[id];
        Capacity=config.Uses;
        duration=config.Seconds;
        Reset();
    }

    public void Reset(){
        Left=Capacity;
        remaining=0;
    }

    public void Reload(){
        if(!Reloading && Left<Capacity)remaining=duration;
    }

    public bool Use(){
        if(Reloading || Left==0)return false;
        if(--Left==0)Reload();
        return true;
    }

    public bool Tick(float seconds){
        if(!Reloading)return false;
        remaining-=seconds;
        if(remaining>0)return false;
        Reset();
        return true;
    }
}
