/// <summary>
/// 저장 칸(PlayerPrefs 키) 이름 모음. 저장과 관련된 문자열은 여기에만 적는다.
/// 출시 후 이름을 바꾸면 기존 플레이어의 기록을 찾지 못하므로 주의한다.
/// </summary>
public static class SaveKeys
{
    public const string Gold      = "Gold";
    public const string HighScore = "HighScore";
    public const string MuteBgm   = "MuteBgm";
    public const string MuteSfx   = "MuteSfx";

    // 지금 선택한 것
    public const string CurrentCharacter = "CurrentCharacter";
    public const string CurrentPlatform  = "CurrentPlatform";

    // 샀으면 1. 0번은 기본 제공이라 저장하지 않는다
    public static string OwnedCharacter(int id) => "OwnedCharacter" + id;
    public static string OwnedPlatform(int id)  => "OwnedPlatform" + id;
}
