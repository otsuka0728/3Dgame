// 設定（音量・振動・フルスクリーン・試合時間・ステージ）をまとめて持ち、保存する
// ・保存は PlayerPrefs（次に起動したときも残る）
// ・タイトルの設定画面（SettingsScreen）で変えて、ゲーム本編の各スクリプトがここを読む
//   BGM・効果音 → SoundManager・MenuSound・Bomb ／ 振動 → FeedbackManager
//   試合時間 → GameManager ／ ステージ → StageManager
//   あそぶ人数・CPUの数 → 参加確認画面（JoinScreen）が覚えておく
//   CPU のつよさ → CpuBrain
// ※ MonoBehaviour ではないので、シーンに置かなくてよい（どこからでも GameSettings.○○ で読める）

using UnityEngine;

public static class GameSettings
{
    // 選べる試合時間（秒）
    public static readonly int[] MatchTimes = { 60, 90, 120 };

    private const string KeyBgm = "Settings.BgmVolume";
    private const string KeySe = "Settings.SeVolume";
    private const string KeyRumble = "Settings.Rumble";
    private const string KeyFullscreen = "Settings.Fullscreen";
    private const string KeyMatchTime = "Settings.MatchTime";
    private const string KeyStageRandom = "Settings.StageRandom";
    private const string KeyStageIndex = "Settings.StageIndex";

    // BGM の音量（0〜1）
    public static float BgmVolume
    {
        get { return PlayerPrefs.GetFloat(KeyBgm, 1f); }
        set { PlayerPrefs.SetFloat(KeyBgm, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    // 効果音の音量（0〜1）
    public static float SeVolume
    {
        get { return PlayerPrefs.GetFloat(KeySe, 1f); }
        set { PlayerPrefs.SetFloat(KeySe, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    // コントローラーの振動
    public static bool Rumble
    {
        get { return PlayerPrefs.GetInt(KeyRumble, 1) == 1; }
        set { PlayerPrefs.SetInt(KeyRumble, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // フルスクリーン（変えたらすぐ画面にも反映する）
    public static bool Fullscreen
    {
        get { return PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1; }
        set { PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0); PlayerPrefs.Save(); Screen.fullScreen = value; }
    }

    // 試合時間（秒）。MatchTimes のどれか
    public static int MatchTime
    {
        get
        {
            int t = PlayerPrefs.GetInt(KeyMatchTime, 60);
            return System.Array.IndexOf(MatchTimes, t) >= 0 ? t : 60;
        }
        set { PlayerPrefs.SetInt(KeyMatchTime, value); PlayerPrefs.Save(); }
    }

    // ステージをランダムにするか（false なら StageIndex のステージ）
    public static bool StageRandom
    {
        get { return PlayerPrefs.GetInt(KeyStageRandom, 1) == 1; }
        set { PlayerPrefs.SetInt(KeyStageRandom, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // 選んだステージの番号（0=からくり部屋、1=迷路、2=広場、3=柱の森）
    public static int StageIndex
    {
        get { return Mathf.Max(0, PlayerPrefs.GetInt(KeyStageIndex, 0)); }
        set { PlayerPrefs.SetInt(KeyStageIndex, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // 参加確認画面で選んだ「あそぶ人数」（1・2・4人）と「CPU の数」。次に開いたときも同じ値から始める
    public static readonly int[] HumanCounts = { 1, 2, 4 };
    private const string KeyHumans = "Settings.Humans";
    private const string KeyCpus = "Settings.Cpus";

    public static int HumanCount
    {
        get
        {
            int n = PlayerPrefs.GetInt(KeyHumans, 2);
            return System.Array.IndexOf(HumanCounts, n) >= 0 ? n : 2;
        }
        set { PlayerPrefs.SetInt(KeyHumans, value); PlayerPrefs.Save(); }
    }

    public static int CpuCount
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(KeyCpus, 0), 0, MatchSetup.MaxPlayers - HumanCount); }
        set { PlayerPrefs.SetInt(KeyCpus, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // CPU のつよさ（0 = よわい、1 = ふつう、2 = つよい）
    public static readonly string[] CpuLevelNames = { "よわい", "ふつう", "つよい" };
    private const string KeyCpuLevel = "Settings.CpuLevel";
    public static int CpuLevel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(KeyCpuLevel, 1), 0, CpuLevelNames.Length - 1); }
        set { PlayerPrefs.SetInt(KeyCpuLevel, Mathf.Clamp(value, 0, CpuLevelNames.Length - 1)); PlayerPrefs.Save(); }
    }

    // 4人のときに、チーム戦（2対2）にするか
    private const string KeyTeam = "Settings.TeamBattle";
    public static bool TeamBattle
    {
        get { return PlayerPrefs.GetInt(KeyTeam, 0) == 1; }
        set { PlayerPrefs.SetInt(KeyTeam, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // ギミック「陣地のおひっこし」を使うか（はじめは ON）
    private const string KeyBaseMove = "Settings.BaseMove";
    public static bool BaseMove
    {
        get { return PlayerPrefs.GetInt(KeyBaseMove, 1) == 1; }
        set { PlayerPrefs.SetInt(KeyBaseMove, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // 試合時間が 60秒 のときを1として、何倍か（暴れるカメラ・巨大お宝の時間合わせに使う）
    public static float MatchScale { get { return MatchTime / 60f; } }

    // 起動したときに、保存してあるフルスクリーン設定を画面に反映する
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyOnStart()
    {
#if !UNITY_EDITOR
        if (PlayerPrefs.HasKey(KeyFullscreen)) Screen.fullScreen = Fullscreen;
#endif
    }
}
