public static class TowerBalance
{
    public const int Hearts = 4, Armor = 0, HealingInk = 1, Bombs = 1, PowerInk = 1;
    public const int Power = 3;
    public const float PencilInterval = .30f, RulerInterval = .49f, CompassInterval = .40f;
    public static readonly (int Uses,float Seconds)[] Reload = {
        (12,.90f), // 연필
        (6,1.05f), // 자
        (8,1.10f)  // 컴퍼스
    };
}
