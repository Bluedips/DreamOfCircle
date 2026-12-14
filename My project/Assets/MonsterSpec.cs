using UnityEngine;

public sealed class MonsterSpec : ScriptableObject
{
    [Header("기본 능력치 · 도형의 기준 층부터 적용")]
    public string displayName;
    [Min(1)] public int health;
    [Min(0)] public float moveSpeed;
    [Min(0)] public int contactDamage;
    [Tooltip("소수점 이하는 다음 처치 보상에 합산됩니다.")]
    [Min(0)] public float goldReward;
    [Min(0)] public int bombDamageTaken;
    [Min(0)] public float swaySpeed;

    [Header("공격 · 시간 단위는 초")]
    [Min(0)] public float firstDelay;
    [Min(0)] public float firstDelayVariation;
    [Min(.1f)] public float fireInterval;
    [Min(0)] public float intervalVariation;
    [Min(0)] public int projectileDamage;
    [Min(0)] public float projectileSpeed;
    [Range(0,64)] public int ringCount;
    [Min(0)] public float ringSpeed;

    [Header("등장 층 이후 한 층마다 더할 값")]
    public int healthGrowth;
    public float moveGrowth;
    public float intervalGrowth;
    public float projectileGrowth;

    [Header("보스 공격 예고 및 체력 절반 이하 공격 간격 배율")]
    [Tooltip("공격 간격, 예고, 연사 및 돌진의 진행 속도 배율")]
    [Range(.5f,2f)] public float patternSpeed=1f;
    [Min(.15f)] public float warningTime=.6f;
    [Range(.5f,1f)] public float enragedInterval=.88f;

    [Header("정육각형 수장 전용")]
    [Min(1)] public int shieldFaceHealth=18;
    [Min(.1f)] public float shieldVolleyInterval=.44f;

    [Header("말소왕 전용")]
    [Min(.1f)] public float eraseDelay;
    [Min(0)] public int eraseDamage;
    [Min(.1f)] public float oblivionDelay=1.2f;
    [Min(0)] public int oblivionDamage=2;

    public int Health(int levels)=>Mathf.Max(1,health+healthGrowth*levels);
    public float Speed(int levels)=>Mathf.Max(0,moveSpeed+moveGrowth*levels);
    public float ShotSpeed(int levels)=>Mathf.Max(0,projectileSpeed+projectileGrowth*levels);
    public float Interval(int levels,float variation)=>Mathf.Max(.1f,fireInterval+intervalGrowth*levels+intervalVariation*variation);

    public static MonsterSpec Load(string group,int index){
        string path=$"Monsters/{group}_{index}";
        var spec=Resources.Load<MonsterSpec>(path);
        if(!spec)throw new System.InvalidOperationException("몬스터 설정을 찾을 수 없습니다. "+path);
        return spec;
    }
}
