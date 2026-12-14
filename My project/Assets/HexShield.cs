using V = UnityEngine.Vector2;
using static UnityEngine.Mathf;

public partial class CircleTower
{
    sealed class HexShield
    {
        public static readonly V Center=new V(200,115);
        public readonly V start;
        public readonly V[] corners=new V[6];
        public readonly int[] hp=new int[6];
        public readonly float[] flash=new float[6];
        public readonly int max;
        public int Left {get; private set;}=6;
        public float travel,delay,angle;
        public bool Active=>Left>0;
        public bool Ready=>travel>=1;

        public HexShield(V from,int health){
            start=from;
            max=Max(1,health);
            for(int i=0;i<6;i++){
                corners[i]=Center+Unit(-PI/2+i*PI/3)*42;
                hp[i]=max;
            }
        }

        public V Mid(int i)=>(corners[i]+corners[(i+1)%6])*.5f;

        // Use exactly the same six line segments for drawing and collision.
        public int Closest(V point,float range){
            int result=-1;
            float best=range*range;
            for(int i=0;i<6;i++){
                if(hp[i]<=0)continue;
                V a=corners[i],side=corners[(i+1)%6]-a;
                V nearest=a+side*Clamp01(V.Dot(point-a,side)/side.sqrMagnitude);
                float distance=(nearest-point).sqrMagnitude;
                if(distance>best)continue;
                best=distance;
                result=i;
            }
            return result;
        }

        public void Strike(int i,int amount){
            if(!Ready||hp[i]<=0)return;
            hp[i]=Max(0,hp[i]-amount);
            flash[i]=.09f;
            if(hp[i]==0)Left--;
        }
    }

    void DamageBody(Enemy e,int damage){
        if(e.Protected)return;
        e.hp-=damage;
        if(!e.boss||floor!=3||e.shield!=null||e.hp>e.max/2)return;
        e.hp=Max(1,e.max/2);
        e.shield=new HexShield(e.p,e.spec.shieldFaceHealth);
        e.pattern=new Pattern();
        Sound(4);
    }

    void ShieldStep(Enemy e,float dt){
        var shield=e.shield;
        if(!shield.Ready){
            shield.travel=Min(1,shield.travel+dt/.85f);
            e.p=V.Lerp(shield.start,HexShield.Center,SmoothStep(0,1,shield.travel));
            if(!shield.Ready)return;
            Burst(e.p,cyan,18);
        }
        for(int i=0;i<6;i++)shield.flash[i]-=dt;
        shield.delay-=dt;
        if(shield.delay<=0){
            int count=Max(6,e.spec.ringCount);
            Radial(e,e.p,count,shield.angle);
            shield.angle+=2*PI/count*.38f;
            shield.delay+=Max(.1f,e.spec.shieldVolleyInterval);
        }
    }

    V ShieldAim(Enemy e,V from){
        int i=e.shield.Closest(from,500);
        return e.shield.Ready&&i>=0?e.shield.Mid(i):e.p;
    }

    void BombShield(Enemy e,int damage){
        if(!e.shield.Ready)return;
        int i=e.shield.Closest(player,85);
        if(i>=0)DamageFace(e,i,damage);
    }

    bool InterceptShield(Enemy e,Shot shot,V from){
        var shield=e.shield;
        if(!shield.Ready)return V.Distance(shot.p,e.p)<19;
        float radius=(shot.type==1?8:4)+(items.Has(Passive.Broad)?4:0);
        int steps=Max(1,CeilToInt(V.Distance(shot.p,from)/3));
        for(int j=0;j<=steps;j++){
            int face=shield.Closest(V.Lerp(from,shot.p,j/(float)steps),radius);
            if(face<0)continue;
            DamageFace(e,face,shot.damage+(items.Has(Passive.Royal)?2:0));
            return true;
        }
        return V.Distance(shot.p,e.p)<19;
    }

    void DamageFace(Enemy e,int face,int damage){
        var shield=e.shield;
        shield.Strike(face,damage);
        bool broken=shield.hp[face]==0;
        Burst(shield.Mid(face),cyan,broken?22:4);
        if(broken)Sound(3);
        if(shield.Active)return;
        e.timer=e.spec.Interval(0,0)*e.spec.enragedInterval;
        e.pattern.hard=true;
        Sound(5);
    }

    void DrawHexShield(Enemy e){
        var s=e.shield;
        if(!s.Ready){
            for(int i=0;i<6;i++)Line(s.corners[i],s.corners[(i+1)%6],edge);
            Ring(e.p,22,cyan);
            return;
        }
        for(int i=0;i<6;i++){
            if(s.hp[i]<=0)continue;
            V a=s.corners[i],b=s.corners[(i+1)%6];
            V shift=new V(1,1);
            int color=s.flash[i]>0?white:cyan;
            Line(a-2*shift,b-2*shift,ink,5);
            Line(a-shift,b-shift,color,3);
            V mid=s.Mid(i);
            Disc((int)mid.x,(int)mid.y,4,ink);
            Disc((int)mid.x,(int)mid.y,2,color);
            V bar=V.Lerp(e.p,mid,1.28f);
            Box((int)bar.x-8,(int)bar.y-2,16,4,ink);
            Box((int)bar.x-7,(int)bar.y-1,CeilToInt(14f*s.hp[i]/s.max),2,color);
        }
    }
}
