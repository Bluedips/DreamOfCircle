using UnityEngine;
using V = UnityEngine.Vector2;
using static UnityEngine.Mathf;

public partial class CircleTower
{
    enum Move {
        Charge, Fan, Corners,
        Columns, Rows, Cross,
        Star, Seeds, Spiral,
        Wheel, Reverse, Gate,
        EraseX, EraseY, EraseCross, Crown, Oblivion
    }

    static readonly Move[][] rotations = {
        new[]{Move.Fan,Move.Charge,Move.Corners},
        new[]{Move.Columns,Move.Cross,Move.Rows},
        new[]{Move.Star,Move.Seeds,Move.Spiral},
        new[]{Move.Wheel,Move.Gate,Move.Reverse},
        new[]{Move.EraseX,Move.Crown,Move.EraseY,Move.EraseCross,Move.Oblivion}
    };
    static readonly string[] moveNames = {
        "직선 돌진","부채꼴 사격","삼각 연사",
        "수직 장벽","수평 장벽","십자 교차",
        "별꽃","오각 포위","별의 소용돌이",
        "회전 바퀴","역회전","육각 관문",
        "세로 말소","가로 말소","십자 말소","왕관 탄막","존재 말소"
    };

    sealed class Pattern {
        public Move move;
        public int turn, pulse, remaining;
        public bool warning, hard;
        public float delay,angle,dash,flash;
        public V origin,target,end;
    }

    static bool Erases(Move move)=>move==Move.EraseX||move==Move.EraseY||move==Move.EraseCross;
    static bool VerticalBand(Move move)=>move==Move.EraseX||move==Move.EraseCross;
    static bool HorizontalBand(Move move)=>move==Move.EraseY||move==Move.EraseCross;
    static int OblivionRadius(Pattern p)=>p.hard?48:40;
    static bool InsideOblivion(Pattern p,V position)=>
        V.Distance(position,p.target)<OblivionRadius(p);

    void BossStep(Enemy e,float dt,V next){
        var p=e.pattern;
        var spec=e.spec;
        p.flash-=dt;
        if(p.dash>0){
            p.dash=Max(0,p.dash-dt);
            e.p=V.Lerp(p.origin,p.end,1-p.dash/.32f);
            if(p.dash==0)Burst(e.p,goldColor,12);
            return;
        }
        if(!p.warning)e.p=Limit(next,17);
        if(p.remaining>0){
            p.delay-=dt;
            if(p.delay<=0)Volley(e);
            return;
        }
        var sequence=rotations[floor];
        Move upcoming=sequence[p.turn%sequence.Length];
        float warning=upcoming==Move.Oblivion?spec.oblivionDelay:
            Erases(upcoming)?spec.eraseDelay:spec.warningTime;
        if(!p.warning&&e.timer<=warning){
            p.move=upcoming;
            p.hard=e.hp*2<=e.max;
            p.warning=true;
            p.origin=e.p;
            p.target=player;
            V dir=(player-e.p).normalized;
            p.angle=Atan2(dir.y,dir.x);
            // Clip the dash along its actual ray, even near a corner.
            float distance=Min(165,V.Distance(player,e.p)+35);
            if(Abs(dir.x)>.001f)distance=Min(distance,((dir.x>0?363:37)-e.p.x)/dir.x);
            if(Abs(dir.y)>.001f)distance=Min(distance,((dir.y>0?178:51)-e.p.y)/dir.y);
            p.end=e.p+dir*distance;
            e.timer=warning;
            Sound(p.move==Move.Oblivion?4:Erases(p.move)?1:3);
        }
        if(!p.warning||e.timer>0)return;
        p.warning=false;
        p.turn++;
        p.pulse=0;
        e.timer=Max(warning+.25f,spec.Interval(0,Random.value)*(p.hard?spec.enragedInterval:1));
        if(p.move==Move.Charge){
            p.dash=.32f;
            if(p.hard)Radial(e,e.p,3,p.angle+PI);
            return;
        }
        if(p.move==Move.Oblivion){
            if(InsideOblivion(p,player))Hurt(spec.oblivionDamage);
            p.flash=.2f;
            Sound(4);
            return;
        }
        if(Erases(p.move)){
            if((VerticalBand(p.move)&&Abs(player.x-p.target.x)<24)||
               (HorizontalBand(p.move)&&Abs(player.y-p.target.y)<24))Hurt(spec.eraseDamage);
            p.flash=.16f;
            Sound(4);
            if(p.hard)Radial(e,e.p,6,p.angle+PI/6);
            return;
        }
        p.remaining=p.move switch {
            Move.Corners or Move.Cross=>p.hard?3:2,
            Move.Wheel or Move.Reverse=>p.hard?5:4,
            Move.Spiral=>p.hard?4:3,
            Move.Star or Move.Crown=>2,
            Move.Fan or Move.Gate=>p.hard?2:1,
            _=>1
        };
        Volley(e);
    }

    void Radial(Enemy e,V pos,int count,float angle){
        for(int i=0;i<count;i++)
            Shoot(pos,Unit(angle+2*PI*i/count)*e.spec.ringSpeed,enemyDamage:e.spec.projectileDamage);
    }

    V Seed(Pattern p,int i)=>Limit(p.target+Unit(2*PI*i/5-PI/2)*68,5);
    V WallStart(Pattern p,int i){
        bool columns=p.move==Move.Columns;
        bool opposite=((p.turn-(p.warning?0:1))/3)%2!=0;
        return columns?new V(30+20*i,opposite?193:36):new V(opposite?378:22,45+20*i);
    }
    bool Gap(Pattern p,V point){
        float offset=p.move==Move.Columns?point.x-(p.target.x<200?145:255):point.y-(p.target.y<115?85:145);
        return Abs(offset)<(p.hard?19:29);
    }
    void Volley(Enemy e){
        Pattern p=e.pattern;
        int k=p.pulse++;
        p.remaining--;
        p.delay=.17f;
        float a=p.angle;
        void Fire(V from,float angle)=>Shoot(from,Unit(angle)*e.spec.projectileSpeed,enemyDamage:e.spec.projectileDamage);
        switch(p.move){
            case Move.Fan:
                for(int j=-2;j<=2;j++)Fire(e.p,a+j*.23f+k*.115f);
                p.delay=.3f;
                break;
            case Move.Corners:
                for(int j=0;j<3;j++)Fire(e.p,a+j*2*PI/3+k*.32f);
                break;
            case Move.Columns:
            case Move.Rows:
                bool columns=p.move==Move.Columns;
                for(int i=0;i<(columns?18:8);i++){
                    V start=WallStart(p,i);
                    if(Gap(p,start))continue;
                    V dir=columns?new V(0,start.y<115?1:-1):new V(start.x<200?1:-1,0);
                    Shoot(start,dir*e.spec.ringSpeed,enemyDamage:e.spec.projectileDamage);
                }
                break;
            case Move.Cross:
                Radial(e,e.p,4,k*PI/4);
                p.delay=.31f;
                break;
            case Move.Star:
                for(int i=0;i<5;i++)Fire(e.p,a+2*PI*i/5+(k==0?-.13f:.13f));
                p.delay=.24f;
                break;
            case Move.Seeds:
                for(int i=0;i<5;i++){
                    V pos=Seed(p,i);
                    V dir=p.target-pos;
                    float aim=Atan2(dir.y,dir.x);
                    Fire(pos,aim);
                    if(p.hard)Fire(pos,aim+.35f);
                }
                break;
            case Move.Spiral:
                Radial(e,e.p,5,a+.29f*k);
                break;
            case Move.Wheel:
            case Move.Reverse:
                Radial(e,e.p,6,a+(p.move==Move.Wheel?1:-1)*.20f*k);
                p.delay=.14f;
                break;
            case Move.Gate:
                for(int i=0;i<e.spec.ringCount;i++){
                    if(i==0||i==e.spec.ringCount/2)continue;
                    Fire(e.p,a+2*PI*i/e.spec.ringCount+k*.36f);
                }
                p.delay=.34f;
                break;
            case Move.Crown:
                Radial(e,e.p,e.spec.ringCount,a+(k==0?0:PI/Max(1,e.spec.ringCount)));
                p.delay=.36f;
                break;
        }
    }

    void DrawPattern(Enemy e){
        Pattern p=e.pattern;
        if(!p.warning&&p.flash<=0)return;
        int c=p.flash>0?white:Sin(time*24)>0?red:goldColor;
        if(p.move==Move.Oblivion){
            int radius=OblivionRadius(p);
            int x=RoundToInt(p.target.x),y=RoundToInt(p.target.y);
            for(int dy=-radius;dy<=radius;dy++){
                if(y+dy<34||y+dy>195)continue;
                int span=FloorToInt(Sqrt(radius*radius-dy*dy));
                int left=Max(20,x-span),right=Min(380,x+span);
                Box(left,y+dy,right-left+1,1,p.flash>0?white:dy%4==0?0x80204b:0x431933);
                if(x-span>=20)Box(x-span,y+dy,2,1,c);
                if(x+span<=380)Box(x+span-1,y+dy,2,1,c);
            }
            if(p.warning){
                float countdown=radius*Clamp01(e.timer/e.spec.oblivionDelay);
                Ring(p.target,countdown,violet);
                Box(x-5,y,11,1,white);
                Box(x,y-5,1,11,white);
            }
        }else if(Erases(p.move)){
            int x=(int)p.target.x,y=(int)p.target.y;
            int fill=p.flash>0?white:0x63283f;
            if(VerticalBand(p.move)){
                Box(x-19,34,38,162,fill);
                for(int j=34;j<195;j+=8)Box(x-19,j,38,2,c);
            }
            if(HorizontalBand(p.move)){
                Box(20,y-19,360,38,fill);
                for(int j=20;j<380;j+=12)Box(j,y-19,5,38,c);
            }
        }else if(p.move==Move.Charge){
            V normal=Unit(p.angle+PI/2)*22;
            Line(e.p,p.end,c,2);
            Line(e.p+normal,p.end+normal,c);
            Line(e.p-normal,p.end-normal,c);
            Ring(p.end,22,c);
        }else if(p.move==Move.Seeds){
            for(int i=0;i<5;i++){
                V seed=Seed(p,i);
                Ring(seed,5,c,5);
                Line(seed,p.target,edge);
            }
        }else if(p.move==Move.Columns||p.move==Move.Rows){
            for(int i=0;i<(p.move==Move.Columns?18:8);i++){
                V pos=WallStart(p,i);
                bool gap=Gap(p,pos);
                Disc((int)pos.x,(int)pos.y,3,gap?mint:c);
                if(!gap)Line(pos,pos+(p.move==Move.Columns?new V(0,pos.y<115?13:-13):new V(pos.x<200?13:-13,0)),c);
            }
        }else{
            Ring(e.p,24,c,e.sides);
            if(p.move==Move.Fan){
                for(int j=-2;j<=2;j++)Line(e.p,e.p+Unit(p.angle+j*.23f)*52,c);
            }
        }
    }
}
