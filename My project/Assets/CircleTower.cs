using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using V = UnityEngine.Vector2;
using R = UnityEngine.Random;
using static UnityEngine.Mathf;

public partial class CircleTower : MonoBehaviour
{
    const int W=400,H=225;
    enum Mode { Title, Battle, Explore, Pause, Dead, King }
    Mode mode, resume;
    class Enemy {
        public MonsterSpec spec;
        public Pattern pattern;
        public HexShield shield;
        public bool Protected=>shield!=null&&shield.Active;
        public int levels;
        public V p;
        public int sides,hp,max;
        public bool boss,mutant;
        public float timer,flash,phase,chill;
    }
    class Shot {
        public V p,v;
        public float life;
        public int damage,type,enemyDamage;
        public Enemy pierced;
        public bool bounced;
    }
    struct Dust { public V p,v; public float life; public int color; }
    readonly List<Enemy> enemies=new();
    readonly MonsterSpec[] normals=new MonsterSpec[5], mutants=new MonsterSpec[5], bosses=new MonsterSpec[5];
    readonly List<Shot> shots=new();
    readonly List<Dust> dust=new();
    readonly List<V> blocks=new();
    readonly string[] weapons={"연필","자","컴퍼스"};
    readonly WeaponLoad[] loads={new(0),new(1),new(2)};
    WeaponLoad Equipped=>loads[weapon];
    readonly string[] floors={"삼각의 문","사각의 회랑","오각의 실험실","육각의 성채","무한의 왕좌"};
    readonly string[] lore={
        "각이 없는 원에게 허락된 곳은 탑의 바닥뿐이었다.",
        "각이 하나 늘 때마다 문지기는 더 깊이 고개를 숙였다.",
        "귀족들은 각을 늘리려다 곡선이 돋은 실험체를 버렸다.",
        "왕의 초상화에는 모서리가 거의 보이지 않았다.",
        "“네 이름도, 네가 지나온 길도 지워 주마.”"};
    V player,aim,roll,mouse,blast;
    int floor,weapon,hp,capacity,armor,gold,power,heal,bombs,boost;
    float inv,dodge,cool,fire,buff,time,explosion;
    TowerFloor layout;
    int visitedCount;
    TowerRoom room;
    readonly System.Random mapRandom = new();
    readonly V[] gates = {new(200,35),new(378,115),new(200,193),new(22,115)};
    bool bossRoom=>room.Kind==RoomKind.Boss;
    readonly InkCollection items=new();
    int pulse,drainKills;
    float pendingGold;
    int Damage=>items.Damage(power+(hp==1&&items.Has(Passive.Last)?4:0)+(buff>0?3:0));
    int PelletCount=>items.Count(weapon==2?3:1);
    bool ItemRoom=>room.Kind==RoomKind.Shop||room.Kind==RoomKind.Treasure;
    bool Final=>floor==4 && bossRoom;
    AudioSource speaker;
    AudioClip[] tones=new AudioClip[6];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch() { new GameObject("Dream of Circle").AddComponent<CircleTower>(); }
    void LoadMonsterSpecs(){
        for(int i=0;i<5;i++){
            normals[i]=MonsterSpec.Load("Normal",i+3);
            mutants[i]=MonsterSpec.Load("Mutant",i+3);
            bosses[i]=MonsterSpec.Load("Boss",i+1);
        }
    }
    void Awake(){
        LoadMonsterSpecs();
        Application.targetFrameRate=60;
        canvas=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Arial"},32);
        speaker=gameObject.AddComponent<AudioSource>();
        int i=0;
        foreach(int f in new[]{580,110,860,230,55,1100}){
            float[] data=new float[f<120?7200:2200];
            for(int j=0;j<data.Length;j++){
                float u=1f-j/(float)data.Length;
                data[j]=Sign(Sin(j*f*.000285f*(.6f+.4f*u)))*u*u*.065f;
            }
            tones[i]=AudioClip.Create("Ink",data.Length,1,22050,false);
            tones[i++].SetData(data,0);
        }
        ResetRun(); mode=Mode.Title;
    }
    void Sound(int i)=>speaker.PlayOneShot(tones[i]);
    void ResetRun(){
        items.Reset(mapRandom);
        drainKills=pulse=floor=gold=weapon=0;
        foreach(var load in loads)load.Reset();
        pendingGold=0;
        capacity=hp=TowerBalance.Hearts; armor=TowerBalance.Armor; power=TowerBalance.Power;
        heal=TowerBalance.HealingInk; bombs=TowerBalance.Bombs; boost=TowerBalance.PowerInk;
        aim=V.right; buff=0; NextFloor();
    }
    void NextFloor(){
        layout=new TowerFloor(mapRandom);
        visitedCount=0;
        foreach(var r in layout.Rooms)r.Deal(items);
        Enter(layout.Rooms[0],new V(200,164));
    }
    void Enter(TowerRoom destination,V spawn){
        room=destination;
        if(!room.Visited){room.Visited=true;visitedCount++;}
        player=spawn; inv=1; fire=dodge=cool=explosion=0;
        enemies.Clear(); shots.Clear(); blocks.Clear(); dust.Clear();
        if(!room.NeedsCombat){
            mode=Mode.Explore;
            if(room.Kind==RoomKind.Treasure && room.Offer<0)room.Offer=(weapon+R.Range(1,3))%3;
            return;
        }
        mode=Mode.Battle;
        bool boss=bossRoom;
        if(!boss){
            int offset=R.Range(68,106);
            blocks.Add(new V(200-offset,R.Range(90,142)));
            blocks.Add(new V(200+offset,R.Range(90,142)));
        }
        int count=boss?1:4+floor;
        for(int i=0;i<count;i++){
            int n=boss?(Final?24:floor+3):R.Range(3,4+floor);
            bool mutant=!boss && (floor==2 || R.value<.27f);
            var spec=boss?bosses[floor]:(mutant?mutants:normals)[n-3];
            int levels=boss?0:floor-(n-3);
            int life=spec.Health(levels);
            enemies.Add(new Enemy{pattern=boss?new Pattern():null,p=boss?new V(200,spawn.y<90?150:75):new V(43+314f*i/(count-1),spawn.y<90?R.Range(163,184):R.Range(49,73)),
                sides=n,hp=life,max=life,boss=boss,mutant=mutant,spec=spec,levels=levels,
                timer=spec.firstDelay+R.value*spec.firstDelayVariation,phase=R.value*6});
        }
    }
    bool Near(float x,float y)=>V.Distance(player,new V(x,y))<26;
    int inventoryPage;
    int PageSize=>Min(10,items.Owned.Count-inventoryPage*10);
    int Stand(int i)=>110+90*(i%3);
    int StandY(int i)=>room.Kind==RoomKind.Shop?(i<3?98:146):115;
    int Focused(){
        int count=room.Kind==RoomKind.Shop?6:room.Choices.Length;
        for(int i=0;i<count;i++)
            if(V.Distance(player,new V(Stand(i),StandY(i)))<21)return i;
        return -1;
    }
    void Interact(){
        for(int d=0;d<4;d++){
            if(room.Doors[d]==null||V.Distance(player,gates[d])>26)continue;
            V entry=gates[(d+2)%4];
            Enter(room.Doors[d],entry+(new V(200,115)-entry).normalized*18);
            return;
        }
        if(room.Kind==RoomKind.Treasure&&Near(110,168)){
            (weapon,room.Offer)=(room.Offer,weapon); Sound(2);
            return;
        }
        if(bossRoom && room.Cleared && Near(200,115)){
            if(Final){mode=Mode.King;Sound(5);return;}
            floor++; NextFloor();
        }else if(ItemRoom&&!room.Claimed){
            int index=Focused();
            if(index>=3){
                if(room.BuySupply(index-3,items,ref gold,ref heal,ref bombs,ref armor)){
                    Burst(player,cyan,14);Sound(2);
                }
                return;
            }
            if(!room.Choose(index,items,ref gold))return;
            switch(room.Choices[index]){
                case Passive.Book: capacity+=2;hp+=2;break;
                case Passive.Plate: armor++;break;
                case Passive.Blast: bombs+=2;break;
                case Passive.Flask: boost+=2;break;
            }
            Burst(player,RoomColor(room),24);
            Sound(2);
        }
    }
    V Limit(V p,float r){
        p.x=Clamp(p.x,20+r,380-r); p.y=Clamp(p.y,34+r,195-r);
        return p;
    }
    bool Blocked(V p,float r){
        foreach(var b in blocks)if(Abs(p.x-b.x)<10+r&&Abs(p.y-b.y)<10+r)return true;
        return false;
    }
    void Update(){
        var k=Keyboard.current; var m=Mouse.current;
        if(k==null||m==null)return;
        V pos=m.position.ReadValue();
        mouse=(new V(pos.x,Screen.height-pos.y)-Origin)/Scale;
        if(mode==Mode.Title||mode==Mode.King||mode==Mode.Dead){
            if(k.enterKey.wasPressedThisFrame||m.leftButton.wasPressedThisFrame){ResetRun();Sound(2);}
            return;
        }
        if(k.escapeKey.wasPressedThisFrame){
            if(mode==Mode.Pause)mode=resume;
            else {resume=mode;inventoryPage=0;mode=Mode.Pause;}
            return;
        }
        if(mode==Mode.Pause){
            if(items.Owned.Count>10&&(k.leftArrowKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame))
                inventoryPage=1-inventoryPage;
            return;
        }
        float dt=Min(.033f,Time.deltaTime);
        time+=dt; inv-=dt; cool-=dt; dodge-=dt; fire-=dt; explosion-=dt;
        foreach(var load in loads)
            if(load.Tick(dt)&&load==Equipped)Sound(5);
        if(k.rKey.wasPressedThisFrame)Equipped.Reload();
        V move=new V((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.sKey.isPressed?1:0)-(k.wKey.isPressed?1:0)).normalized;
        if((mouse-player).sqrMagnitude>1)aim=(mouse-player).normalized;
        if(m.rightButton.wasPressedThisFrame&&cool<=0){
            roll=move==V.zero?aim:move; dodge=.18f; cool=items.RollDelay; inv=Max(inv,.28f);Sound(3);
            if(items.Has(Passive.Clear)){
                shots.RemoveAll(s=>s.damage==0&&V.Distance(s.p,player)<64);
                Burst(player,cyan,14);
            }
            if(mode==Mode.Battle&&items.Has(Passive.Wheel)){
                int count=items.Count(8);
                for(int i=0;i<count;i++)Shoot(player,Unit(2*PI*i/count)*200*items.Speed,Damage,2);
            }
        }
        V step=(dodge>0?roll*242:move*items.Move)*dt;
        if(!Blocked(player+V.right*step.x,6))player.x+=step.x;
        if(!Blocked(player+V.up*step.y,6))player.y+=step.y;
        player=Limit(player,6);
        if(dodge>0)Burst(player,cyan,2);
        if(k.digit1Key.wasPressedThisFrame&&hp<capacity&&heal>0){heal--;hp=Min(capacity,hp+2);Sound(2);}
        if(mode==Mode.Explore){if(k.eKey.wasPressedThisFrame)Interact();}
        else {
            buff-=dt;
            if(k.digit3Key.wasPressedThisFrame&&boost>0){boost--;buff=items.Has(Passive.Flask)?16:8;Sound(5);}
            if(k.digit2Key.wasPressedThisFrame&&bombs>0){
                bombs--; blast=player; explosion=.32f; Sound(4);
                foreach(var e in enemies){
                    int damage=e.spec.bombDamageTaken*(items.Has(Passive.Blast)?2:1);
                    if(e.Protected)BombShield(e,damage);
                    else if(V.Distance(e.p,player)<85)DamageBody(e,damage);
                }
                shots.RemoveAll(s=>s.damage==0);
            }
            if(m.leftButton.isPressed&&fire<=0&&dodge<=0&&Equipped.Use())Attack();
            Battle(dt);
        }
        for(int i=dust.Count-1;i>=0;i--){
            Dust d=dust[i];d.p+=d.v*dt;d.life-=dt;
            if(d.life<=0)dust.RemoveAt(i);else dust[i]=d;
        }
    }
    static V Unit(float a)=>new V(Cos(a),Sin(a));
    void Shoot(V p,V v,int dmg=0,int type=3,float life=5,int enemyDamage=0){
        if(dmg==0&&items.Has(Passive.Slow))v*=.8f;
        shots.Add(new Shot{p=p,v=v,damage=dmg,type=type,life=life,enemyDamage=enemyDamage});
    }
    void Attack(){
        Sound(0);
        fire=(weapon==0?TowerBalance.PencilInterval:weapon==1?TowerBalance.RulerInterval:TowerBalance.CompassInterval)*items.Interval;
        float a=Atan2(aim.y,aim.x);
        int n=PelletCount;
        float spread=Min(weapon==2?.27f:.14f,1.05f/Max(1,n-1))*items.Spread;
        float speed=(weapon==0?280:weapon==1?340:205)*items.Speed;
        int damage=Damage*(weapon==1?3:1);
        if(items.Has(Passive.Pulse)&&++pulse==3){
            pulse=0;damage*=2;Burst(player,violet,8);
        }
        float life=weapon==1?.28f:5;
        if(items.Has(Passive.Rear))Shoot(player,-aim*speed,damage,weapon,life);
        if(items.Has(Passive.Cross)){
            V side=new V(-aim.y,aim.x)*speed;
            Shoot(player,side,damage,weapon,life);
            Shoot(player,-side,damage,weapon,life);
        }
        for(int i=0;i<n;i++){
            float offset=(i-(n-1)*.5f)*spread;
            Shoot(player,Unit(a+offset)*speed,damage,weapon,life);
        }
    }
    void Guide(Shot s,float dt){
        float best=125*125;
        V target=V.zero;
        foreach(var e in enemies){
            if(e==s.pierced||e.hp<=0)continue;
            V delta=(e.Protected?ShieldAim(e,s.p):e.p)-s.p;
            if(delta.sqrMagnitude>=best||V.Dot(delta,s.v)<=0)continue;
            best=delta.sqrMagnitude;
            target=delta;
        }
        if(target!=V.zero)s.v=V.Lerp(s.v.normalized,target.normalized,dt*9).normalized*s.v.magnitude;
    }
    void Hurt(int damage){
        if(inv>0||damage<=0)return;
        int absorbed=Min(armor,damage);
        armor-=absorbed;
        hp=Max(0,hp-(damage-absorbed));
        inv=items.Has(Passive.Guard)?1.6f:1;Sound(1);Burst(player,red,16);
    }
    void Hit(Enemy e,Shot s){
        int damage=s.damage;
        if(e.boss&&items.Has(Passive.Royal))damage+=2;
        if(e.hp==e.max&&items.Has(Passive.First))damage*=2;
        if(e.hp*4<=e.max&&items.Has(Passive.Finish))damage*=2;
        if(items.Has(Passive.Frost))e.chill=1;
        DamageBody(e,damage);e.flash=.08f;Burst(s.p,goldColor,5);
        if(!items.Has(Passive.Chain))return;
        Enemy target=null;
        float nearest=75;
        foreach(var other in enemies){
            if(other==e||other.hp<=0)continue;
            float distance=V.Distance(other.p,e.p);
            if(distance<nearest){nearest=distance;target=other;}
        }
        if(target==null)return;
        DamageBody(target,2);target.flash=.08f;
        for(int i=1;i<=6;i++)Burst(V.Lerp(e.p,target.p,i/6f),cyan,1);
    }
    void Battle(float dt){
        for(int i=shots.Count-1;i>=0;i--){
            Shot s=shots[i];
            V previous=s.p;
            if(s.damage>0&&items.Has(Passive.Magnet))Guide(s,dt);
            s.p+=s.v*dt;s.life-=dt;
            V bounded=Limit(s.p,0);
            if(s.p!=bounded&&s.damage>0&&!s.bounced&&items.Has(Passive.Mirror)){
                if(s.p.x!=bounded.x)s.v.x=-s.v.x;
                if(s.p.y!=bounded.y)s.v.y=-s.v.y;
                s.p=bounded;s.bounced=true;
            }
            bool gone=s.life<=0||bounded!=s.p||Blocked(s.p,0);
            if(gone){shots.RemoveAt(i);continue;}
            if(s.damage>0){
                foreach(var e in enemies){
                    if(e.Protected){
                        if(InterceptShield(e,s,previous)){gone=true;break;}
                        continue;
                    }
                    if(e==s.pierced||e.hp<=0||V.Distance(e.p,s.p)>(e.boss?19:9)+(s.type==1?6:0)+(items.Has(Passive.Broad)?4:0))continue;
                    Hit(e,s);
                    if(s.pierced==null&&items.Has(Passive.Needle)){s.pierced=e;continue;}
                    gone=true;break;
                }
            }else if(V.Distance(player,s.p)<8){Hurt(s.enemyDamage);gone=true;}
            if(gone)shots.RemoveAt(i);
        }
        for(int i=enemies.Count-1;i>=0;i--){
            var e=enemies[i];
            if(e.hp<=0){
                if(hp>0&&items.Has(Passive.Drain)&&++drainKills==8){
                    drainKills=0;hp=Min(capacity,hp+1);
                }
                pendingGold+=e.spec.goldReward;
                int payout=FloorToInt(pendingGold);
                gold+=payout;
                pendingGold-=payout;
                Burst(e.p,e.mutant?mint:red,24);enemies.RemoveAt(i);Sound(3);continue;
            }
            V dir=(player-e.p).normalized;
            float patternDt=e.boss?dt*e.spec.patternSpeed:dt;
            e.timer-=patternDt;e.flash-=dt;
            float speed=e.spec.Speed(e.levels);
            V v=dir*speed;
            v+=new V(-dir.y,dir.x)*Sin(time*5+e.phase)*e.spec.swaySpeed;
            foreach(var other in enemies)if(other!=e&&V.Distance(other.p,e.p)<18)v+=(e.p-other.p).normalized*30;
            e.chill-=dt;
            float step=e.chill>0?dt*.5f:dt;
            V next=e.p+v*step;
            if(e.boss){
                if(e.Protected){
                    ShieldStep(e,patternDt);
                    if(e.shield.Ready&&V.Distance(player,e.p)<22)Hurt(e.spec.contactDamage);
                    continue;
                }
                BossStep(e,patternDt,next);
                if(V.Distance(player,e.p)<22)Hurt(e.spec.contactDamage);
                continue;
            }
            if(Blocked(next,7))next=e.p+new V(-dir.y,dir.x)*speed*step;
            if(!Blocked(next,7))e.p=Limit(next,7);
            if(V.Distance(player,e.p)<12)Hurt(e.spec.contactDamage);
            if(e.timer<=0){
                e.timer=e.spec.Interval(e.levels,R.value);
                Shoot(e.p,dir*e.spec.ShotSpeed(e.levels),enemyDamage:e.spec.projectileDamage);
                int n=e.spec.ringCount;
                for(int j=0;j<n;j++)
                    Shoot(e.p,Unit(time+j*2*PI/n)*e.spec.ringSpeed,enemyDamage:e.spec.projectileDamage);
            }
        }
        if(hp<=0){mode=Mode.Dead;return;}
        if(enemies.Count==0){
            mode=Mode.Explore;shots.Clear();blocks.Clear();
            room.Cleared=true;
            if(bossRoom){heal++;bombs++;boost++;if(items.Has(Passive.Plate))armor++;}
            Sound(5);
        }
    }
    void Burst(V p,int c,int n){
        for(int i=0;i<n;i++)dust.Add(new Dust{p=p,v=Unit(R.value*6.28f)*R.Range(12,80),color=c,life=R.Range(.1f,.35f)});
    }
    const int ink=0x100e20,tile=0x27243e,edge=0x494261,cyan=0x79eaff,white=0xfff6db,
        goldColor=0xffc561,red=0xff526c,mint=0x7de5ab,violet=0xb297ff;
    Texture2D canvas;
    Font font;
    GUIStyle style;
    readonly Color32[] pixels=new Color32[W*H];
    float Scale=>Min(Screen.width/(float)W,Screen.height/(float)H);
    V Origin=>(new V(Screen.width,Screen.height)-new V(W,H)*Scale)/2;
    static Color32 ColorOf(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    void Box(int x,int y,int w,int h,int c){
        Color32 color=ColorOf(c);
        int end=Min(x+w,W);
        for(int j=Max(0,y);j<Min(H,y+h);j++){
            int row=(H-1-j)*W;
            for(int i=Max(0,x);i<end;i++)pixels[row+i]=color;
        }
    }
    void Disc(int x,int y,int r,int c){
        for(int i=-r;i<=r;i++){
            int a=(int)Sqrt(r*r-i*i);
            Box(x-a,y+i,2*a+1,1,c);
        }
    }
    void Line(V a,V b,int c,int size=1){
        int n=Max(1,CeilToInt(V.Distance(a,b)));
        for(int i=0;i<=n;i++){
            V p=V.Lerp(a,b,i/(float)n);Box(RoundToInt(p.x),RoundToInt(p.y),size,size,c);
        }
    }
    void Ring(V p,float r,int c,int n=32){
        for(int i=0;i<n;i++)Line(p+Unit(i*2*PI/n)*r,p+Unit((i+1)*2*PI/n)*r,c);
    }
    void Crown(int x,int y){
        for(int i=-7;i<=7;i++){
            int k=Abs(i)%7;int h=8-Min(k,7-k);
            Box(x+i,y-h,1,h,goldColor);
        }
        Box(x-7,y-2,15,1,0xb86242);Box(x-1,y-5,3,3,red);
    }
    void Face(int x,int y,int r,bool king=false){
        Disc(x,y,r+1,ink);Disc(x,y,r,cyan);Disc(x,y-1,r-1,white);
        int s=Max(1,r/5);
        Box(x-s*2,y-s,s,s*2+1,ink);Box(x+s,y-s,s,s*2+1,ink);
        if(king)Crown(x,y-r);
    }
    void Monster(Enemy e){
        int x=(int)e.p.x,y=(int)e.p.y,r=e.boss?18:9;
        int c=e.flash>0?white:e.chill>0?cyan:e.mutant?mint:e.boss?goldColor:red;
        Disc(x,y+r-3,r/2,ink);
        float angle=-PI/2+(e.sides==4?PI/4:0);
        for(int j=0;j<e.sides;j++){
            V a=Unit(angle+2*PI*j/e.sides),b=Unit(angle+2*PI*(j+1)/e.sides);
            if(!e.boss){if(j==1)a*=.72f;if(j==0)b*=.72f;}
            for(int k=r;k>0;k--)Line(e.p+a*k,e.p+b*k,k>=r-1?c:0x532e50,2);
        }
        if(e.mutant){Disc(x+5,y-3,5,mint);Disc(x+5,y-3,3,0x335062);}
        Box(x-4,y-1,9,4,ink);Box(x-1,y,3,2,c);
        if(e.boss)Crown(x,y-r+2);
        if(Final){
            Box(x+14,y-7,15,24,ink);Box(x+15,y-6,13,22,white);
            Box(x+15,y+3,13,13,red);Box(x+15,y+4,13,3,0x952f59);
        }
    }
    void Tool(V p,V dir,int id,bool held=false){
        V side=new V(-dir.y,dir.x);
        if(id==0){
            int length=held?loads[0].Left:loads[0].Capacity;
            if(held&&Equipped.Reloading&&Equipped.Progress>.8f)length=loads[0].Capacity;
            Line(p,p+dir*length,goldColor,2);
            Line(p+dir*(length+1),p+dir*(length+3),white);
            Box((int)p.x,(int)p.y,3,2,red);
            return;
        }
        if(id==2){
            Line(p,p+dir*12+side*5,cyan,2);Line(p,p+dir*12-side*5,white,2);Disc((int)p.x,(int)p.y,2,goldColor);
        }else{
            Line(p,p+dir*12,goldColor,4);
            for(int i=1;i<13;i+=3)Line(p+dir*i,p+dir*i+side*2,ink);
        }
    }
    void Hall(){
        Box(0,0,W,H,ink);
        for(int y=31;y<196;y+=16)for(int x=16;x<384;x+=16){
            Box(x,y,16,16,0x211e35);
            Box(x,y,15,15,(x*13+y*73)%11<3?0x2c2844:tile);
            if((x+y*3)%7==0)Box(x+3,y+3,3,1,0x383252);
        }
        for(int x=6;x<394;x+=16)foreach(int y in new[]{24,196}){
            Box(x,y,15,9,edge);Box(x,y+2,15,6,0x343049);
        }
        foreach(int x in new[]{6,380})for(int y=32;y<196;y+=15){
            Box(x,y,14,14,edge);Box(x+2,y+2,10,12,0x37314e);
        }
        foreach(int x in new[]{13,387,69,331})foreach(int y in new[]{31,193}){
            Disc(x,y,7,ink);Disc(x,y,5,0x684569);Disc(x,y-2,3,goldColor);Box(x-1,y-7,2,6,white);
        }
        foreach(var b in blocks){
            int x=(int)b.x,y=(int)b.y;
            Box(x-11,y-12,22,25,ink);Box(x-10,y-11,20,20,edge);Box(x-9,y-10,18,18,0x35304c);
            Ring(b,6,violet,4);
        }
    }
    int RoomColor(TowerRoom r)=>r.Kind switch {
        RoomKind.Boss=>red, RoomKind.Treasure=>violet, RoomKind.Shop=>goldColor,
        _=>r.Cleared?mint:white
    };
    void DrawRooms(){
        bool unlocked=!room.NeedsCombat;
        for(int d=0;d<4;d++){
            TowerRoom to=room.Doors[d];
            if(to==null)continue;
            int x=(int)gates[d].x,y=(int)gates[d].y;
            int w=d%2==0?14:6,h=d%2==0?6:14;
            Box(x-w,y-h,w*2,h*2,unlocked?RoomColor(to):edge);
            Box(x-w+2,y-h+2,w*2-4,h*2-4,ink);
            if(unlocked){
                V arrow=(gates[d]-new V(200,115)).normalized;
                V side=new V(-arrow.y,arrow.x);
                for(int i=-1;i<=1;i+=2)Line(gates[d]+arrow*2,gates[d]-arrow*2+side*4*i,RoomColor(to),2);
            }else Box(x-2,y-2,5,5,red);
        }
        if(!unlocked)return;
        // Reveal only visited rooms and their immediate exits.
        Box(27,41,49,49,ink);
        foreach(var r in layout.Rooms){
            if(!r.Visited)continue;
            int x=31+r.X*10,y=45+r.Y*10;
            foreach(var to in r.Doors){
                if(to==null)continue;
                int tx=31+to.X*10,ty=45+to.Y*10;
                Line(new V(x,y),new V(tx,ty),edge);
                if(!to.Visited)Box(tx-2,ty-2,5,5,RoomColor(to));
            }
        }
        foreach(var r in layout.Rooms){
            if(!r.Visited)continue;
            int x=31+r.X*10,y=45+r.Y*10;
            Box(x-3,y-3,7,7,r==room?cyan:RoomColor(r));
            Box(x-1,y-1,3,3,r==room?white:ink);
        }
        if(bossRoom){
            for(int i=0;i<5;i++)Box(190-i,106+i*4,20+i*2,3,i%2==0?cyan:edge);
            if(Final)Crown(200,108);
        }else if(ItemRoom){
            if(room.Kind==RoomKind.Treasure){
                Ring(new V(110,168),12,cyan,8);
                Tool(new V(104,173),new V(.7f,-.7f),room.Offer);
            }
            if(!room.Claimed){
                int focus=Focused();
                int count=room.Kind==RoomKind.Shop?6:3;
                for(int i=0;i<count;i++){
                    int x=Stand(i),y=StandY(i);
                    int color=room.Sold(i)?edge:i==focus?white:i<3?RoomColor(room):cyan;
                    Ring(new V(x,y),13,color,8);
                    if(room.Sold(i)){Box(x-5,y,11,2,edge);continue;}
                    if(i<3)Icon(room.Choices[i],x-5,y-6,color);
                    else if(i==5)Shield(x-4,y-5);
                    else{
                        Disc(x,y,6,i==3?white:edge);
                        Disc(x,y+1,5,i==3?red:ink);
                        Box(x-2,y-8,5,3,goldColor);Box(x-2,y-2,2,2,white);
                    }
                }
            }
        }
    }
    void Icon(Passive id,int x,int y,int color){
        string bits=InkCollection.Catalog[(int)id].Icon;
        for(int i=0;i<bits.Length;i++)
            if(bits[i]=='1')Box(x+i%6*2,y+i/6*2,2,2,color);
    }
    void Shield(int x,int y){
        Box(x,y,8,6,cyan);
        for(int j=0;j<4;j++)Box(x+j,y+5+j,8-j*2,1,cyan);
        Box(x+1,y+1,3,5,white);
    }
    void Paint(){
        Hall();
        if(mode==Mode.Title||mode==Mode.King){
            Box(20,33,360,163,0x19162d);
            for(int i=0;i<90;i++)Box(22+i*83%355,35+i*i*17%157,1,1,edge);
            for(int i=0;i<6;i++){
                Ring(new V(53+i*59,57),14,i==5?cyan:goldColor,3+i*i);
            }
            Face(200,120,14,mode==Mode.King);
            return;
        }
        DrawRooms();
        if(bossRoom&&enemies.Count>0)DrawPattern(enemies[0]);
        foreach(var e in enemies){
            Monster(e);
            if(e.Protected)DrawHexShield(e);
        }
        foreach(var s in shots){
            if(s.damage==0){Disc((int)s.p.x,(int)s.p.y,3,red);Disc((int)s.p.x,(int)s.p.y,1,white);}
            else if(items.Has(Passive.Broad))Disc((int)s.p.x,(int)s.p.y,s.type==1?8:5,goldColor);
            else Line(s.p,s.p-s.v.normalized*(s.type==1?14:5),s.type==2?cyan:goldColor,s.type==1?5:2);
        }
        foreach(var d in dust)Box((int)d.p.x,(int)d.p.y,2,2,d.color);
        if(explosion>0)Ring(blast,85*(1-explosion/.32f),goldColor);
        int px=(int)player.x,py=(int)player.y;
        Box(px-6,py+5,13,3,ink);
        if(inv<=0||((int)(time*14))%2==0)Face(px,py,6);
        if(dodge<=0){
            float reach=Equipped.Reloading?Clamp01((Abs(Equipped.Progress-.5f)-.3f)*5):1;
            if(reach>0)Tool(player+aim*6,aim*reach,weapon,true);
        }
        if(Equipped.Reloading){
            Box(px-10,py-13,20,4,ink);
            Box(px-9,py-12,RoundToInt(18*Equipped.Progress),2,goldColor);
        }
        for(int i=0;i<Equipped.Capacity;i++){
            int width=72/Equipped.Capacity;
            Box(319+i*width,18,width-1,3,i<Equipped.Left?goldColor:edge);
        }
        Box(px-6,py+10,(int)(12*Clamp01(1-cool/items.RollDelay)),1,cyan);
        if(buff>0)Ring(player,11,violet,8);
        for(int i=0;i<capacity;i++){
            int x=9+i*12,c=i<hp?red:edge;
            Disc(x+2,9,2,c);Disc(x+6,9,2,c);
            for(int j=0;j<5;j++)Box(x+j,10+j,9-j*2,1,c);
            Box(x+1,8,2,1,white);
        }
        for(int i=0;i<armor;i++){
            if(armor<=4)Shield(9+capacity*12+i*10,6);
            else if(armor<=12)Shield(9+i*10,15);
            else{
                int x=6+i%31*4,y=15+i/31*3;
                Box(x,y,3,2,cyan);Box(x+1,y+2,1,1,cyan);
            }
        }
        if(bossRoom&&enemies.Count>0){
            Enemy e=enemies[0];Box(133,18,134,3,edge);Box(133,18,134*e.hp/e.max,3,e.Protected?cyan:red);
        }
        for(int i=0;i<3;i++){
            int x=22+i*58;
            Disc(x,216,5,i==1?edge:white);Disc(x,217,4,i==1?tile:i==0?red:violet);
            Box(x-2,209,5,3,goldColor);Box(x-2,214,2,2,white);
        }
        if(mode==Mode.Dead)Box(86,79,228,70,ink);
        if(mode==Mode.Pause){
            Box(37,28,326,171,edge);
            Box(39,30,322,167,ink);
            for(int i=0;i<PageSize;i++)Icon(items.Owned[inventoryPage*10+i],53,62+12*i,goldColor);
        }
    }
    void Label(int x,int y,string t,int size=8,int c=white){
        style.fontSize=RoundToInt(size*Scale);
        var rect=new Rect(Origin.x+(x-200)*Scale,Origin.y+(y-10)*Scale,W*Scale,20*Scale);
        style.normal.textColor=ColorOf(ink);rect.y+=Scale;GUI.Label(rect,t,style);
        style.normal.textColor=ColorOf(c);rect.y-=Scale;GUI.Label(rect,t,style);
    }
    void ShopLabels(){
        int focus=Focused();
        string hint="상점    ·    위쪽은 각 1회 구매    아래쪽은 반복 구매";
        string detail="상품 가까이에서 E로 구매";
        for(int i=0;i<6;i++){
            bool passive=i<3;
            int cost=passive?items.Price:TowerRoom.SupplyPrice(i-3,items);
            string name=passive?InkCollection.Catalog[(int)room.Choices[i]].Name:TowerRoom.Supplies[i-3].Name;
            bool sold=room.Sold(i);
            string price=sold?"판매 완료":cost+"원";
            Label(Stand(i),StandY(i)+20,name+"  "+price,7,sold?violet:focus==i?white:passive?goldColor:cyan);
            if(focus!=i)continue;
            hint=name+"    "+(sold?price:(gold>=cost?"E  구매  ":"돈 부족  ")+price);
            detail=passive?InkCollection.Catalog[(int)room.Choices[i]].Effect:TowerRoom.Supplies[i-3].Effect;
        }
        Label(200,55,hint,8,goldColor);
        Label(200,70,detail,8);
    }
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint)return;
        style??=new GUIStyle{font=font,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        Paint();canvas.SetPixels32(pixels);canvas.Apply(false);
        GUI.DrawTexture(new Rect(Origin,new V(W,H)*Scale),canvas);
        if(mode==Mode.Title||mode==Mode.King){
            bool win=mode==Mode.King;
            Label(200,13,"D R E A M   O F   C I R C L E",9,goldColor);
            Label(200,87,win?"원의 대관식":"각의 탑",19);
            Label(200,147,win?"각을 끝없이 늘린 정다각형은 원에 가까워진다.":"각의 수가 신분인 탑에서, 원은 가장 낮은 곳에서 태어났다.");
            Label(200,161,win?"왕이 된 원은 각을 세던 신분표를 지웠다.":"계급의 수장을 넘어 탑의 꼭대기에 닿아라.",8,cyan);
            Label(200,183,win?"ENTER   다시 도전":"ENTER   탑에 오르기",10,goldColor);
            Label(200,215,"WASD 이동   좌클릭 공격   우클릭 회피   R 재장전   E 상호작용   1 회복   2 폭탄   3 강화   ESC 아이템",7);
            return;
        }
        if(bossRoom&&enemies.Count>0){
            var e=enemies[0];
            string status=e.Protected?$"무적   보호막 {e.shield.Left}/6":$"{e.hp} / {e.max}";
            Label(200,9,e.spec.displayName+"   "+status,8,e.Protected?cyan:red);
        }else Label(200,11,$"{floor+1}층   {floors[floor]}",8,goldColor);
        string ammo=Equipped.Reloading?"재장전":$"{Equipped.Left}/{Equipped.Capacity}";
        Label(332,10,$"돈 {gold}   공격력 {Damage}   {weapons[weapon]} {ammo}",8,cyan);
        Label(47,215,$"회복 {heal}");Label(105,215,$"폭탄 {bombs}");Label(163,215,$"강화 {boost}");
        Label(10,215,"1");Label(68,215,"2");Label(126,215,"3");
        if(bossRoom&&enemies.Count>0){
            var boss=enemies[0];
            string phase=boss.hp*2<=boss.max?"2단계":"1단계";
            string attack=boss.pattern.warning?"  ·  "+moveNames[(int)boss.pattern.move]:"";
            if(boss.Protected)attack=boss.shield.Ready?"  ·  보호막을 모두 파괴하세요":"  ·  육각 보호막 전개";
            if(boss.pattern.warning&&boss.pattern.move==Move.Oblivion)
                attack+=$"  (피해 {boss.spec.oblivionDamage})";
            Label(289,215,phase+attack+(buff>0?$"    강화 {CeilToInt(buff)}초":""),8,boss.pattern.warning?goldColor:cyan);
        }else Label(289,215,mode==Mode.Explore?"가까이서 E  ·  교환 / 구매 / 이동":buff>0?$"강화 잉크   {CeilToInt(buff)}초":"좌클릭 공격   우클릭 회피   R 재장전   ESC 아이템",7,cyan);
        if(mode==Mode.Explore){
            if(bossRoom){
                Label(200,89,Final?"E  왕관 쓰기":"E  다음 층",9,cyan);
                Label(200,150,lore[floor]);
            }else if(ItemRoom){
                if(room.Kind==RoomKind.Shop)ShopLabels();
                else{
                    int focus=Focused();
                    int index=room.Claimed?room.Selected:focus;
                    if(index>=0){
                        var item=InkCollection.Catalog[(int)room.Choices[index]];
                        Label(200,57,(room.Claimed?"획득 완료   ":"보상방   ")+item.Name,9,violet);
                        Label(200,72,item.Effect,8);
                    }else{
                        Label(200,57,"보상방    ·    세 가지 중 하나 선택",9,violet);
                        Label(200,72,"가까이 가서 효과 확인    E  획득",8);
                    }
                    if(!room.Claimed){
                        for(int i=0;i<room.Choices.Length;i++){
                            string name=InkCollection.Catalog[(int)room.Choices[i]].Name;
                            Label(Stand(i),91,name,8,i==focus?white:violet);
                        }
                        if(focus>=0)Label(Stand(focus),139,"E  선택",8,white);
                    }
                    Label(161,168,"E  "+weapons[room.Offer]+" 교환",8,cyan);
                }
            }
            else{
                Label(200,82,"문 가까이에서 E로 이동",9,cyan);
                Label(148,99,"상점",8,goldColor);
                Label(200,99,"보상방",8,violet);
                Label(252,99,"보스방",8,red);
            }
            Label(51,96,$"{visitedCount} / {layout.Rooms.Count}",7);
        }
        if(mode==Mode.Pause){
            Label(200,41,"보유 아이템   "+items.Owned.Count+" / 20",10,goldColor);
            Label(200,54,$"{weapons[weapon]}    전방 {PelletCount}발    발당 피해 {Damage*(weapon==1?3:1)}    이동 속도 {RoundToInt(items.Move/86*100)}%",8,cyan);
            if(items.Owned.Count==0)Label(200,115,"보상방과 상점에서 아이템을 모으세요.");
            for(int i=0;i<PageSize;i++){
                var item=InkCollection.Catalog[(int)items.Owned[inventoryPage*10+i]];
                Label(100,68+i*12,item.Name,8,goldColor);
                Label(241,68+i*12,item.Effect,8);
            }
            Label(200,188,items.Owned.Count>10?$"←  {inventoryPage+1} / 2  →       ESC   계속하기":"ESC   계속하기",8,cyan);
        }else if(mode==Mode.Dead){
            Label(200,102,"잉크가 말랐다",14,red);
            Label(200,129,"ENTER   처음부터 다시 도전");
        }
    }
}

