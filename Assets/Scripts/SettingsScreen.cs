// 「設定」画面：BGM・効果音の音量、振動、フルスクリーン、試合時間、ステージ、CPU のつよさを選ぶ
// ・値を変えたら、すぐ GameSettings に保存する（次に起動したときも残る。ゲーム本編にも反映される）
// ・ステージを「えらぶ」にしたときだけ、どのステージかを選べる（ランダムのときはうすくなって選べない）
// ・効果音の音量を変えたら、その大きさで選択音が鳴る（聞いて確かめられる）
// ※ 戻るは TitleScreen が見ている

using UnityEngine;

public class SettingsScreen : MonoBehaviour
{
    [Header("行")]
    public ChoiceSelector bgmVolume;
    public ChoiceSelector seVolume;
    public ChoiceSelector rumble;
    public ChoiceSelector fullscreen;
    public ChoiceSelector matchTime;
    public ChoiceSelector stageMode;
    public ChoiceSelector stageSelect;
    public ChoiceSelector cpuLevel;
    public ChoiceSelector baseMove;

    [Tooltip("ステージの名前（StageManager のパターンと同じ順番：0=からくり部屋…）")]
    public string[] stageNames = { "からくり部屋", "迷路", "広場", "柱の森", "ぐるぐる部屋", "せり上がり迷路" };
    [Tooltip("音量を何段階で変えるか（10 = 10%ずつ）")]
    public int volumeSteps = 10;

    private bool loading;

    void Awake()
    {
        // 選べる値を用意する
        string[] volumes = new string[volumeSteps + 1];
        for (int i = 0; i <= volumeSteps; i++) volumes[i] = Mathf.RoundToInt(100f * i / volumeSteps) + "%";
        Setup(bgmVolume, volumes, false, true);
        Setup(seVolume, volumes, false, true);
        Setup(rumble, new[] { "OFF", "ON" }, true, false);
        Setup(fullscreen, new[] { "OFF", "ON" }, true, false);
        string[] times = new string[GameSettings.MatchTimes.Length];
        for (int i = 0; i < times.Length; i++) times[i] = GameSettings.MatchTimes[i] + "秒";
        Setup(matchTime, times, true, false);
        Setup(stageMode, new[] { "ランダム", "えらぶ" }, true, false);
        Setup(stageSelect, stageNames, true, false);
        Setup(cpuLevel, GameSettings.CpuLevelNames, true, false);
        Setup(baseMove, new[] { "OFF", "ON" }, true, false);

        // 値が変わったら保存する
        bgmVolume.onChanged.AddListener(i => { if (!loading) GameSettings.BgmVolume = i / (float)volumeSteps; });
        seVolume.onChanged.AddListener(i => { if (!loading) GameSettings.SeVolume = i / (float)volumeSteps; });
        rumble.onChanged.AddListener(i => { if (!loading) GameSettings.Rumble = i == 1; });
        fullscreen.onChanged.AddListener(i => { if (!loading) GameSettings.Fullscreen = i == 1; });
        matchTime.onChanged.AddListener(i => { if (!loading) GameSettings.MatchTime = GameSettings.MatchTimes[i]; });
        stageMode.onChanged.AddListener(i => { if (!loading) { GameSettings.StageRandom = i == 0; UpdateStageSelect(); } });
        stageSelect.onChanged.AddListener(i => { if (!loading) GameSettings.StageIndex = i; });
        if (cpuLevel != null) cpuLevel.onChanged.AddListener(i => { if (!loading) GameSettings.CpuLevel = i; });
        if (baseMove != null) baseMove.onChanged.AddListener(i => { if (!loading) GameSettings.BaseMove = i == 1; });
    }

    private static void Setup(ChoiceSelector c, string[] options, bool wrap, bool bar)
    {
        if (c == null) return;
        c.options = options;
        c.wrap = wrap;
        c.showBar = bar;
    }

    // 画面を開いたら、保存してある値を出す
    void OnEnable()
    {
        loading = true;
        Set(bgmVolume, Mathf.RoundToInt(GameSettings.BgmVolume * volumeSteps));
        Set(seVolume, Mathf.RoundToInt(GameSettings.SeVolume * volumeSteps));
        Set(rumble, GameSettings.Rumble ? 1 : 0);
        Set(fullscreen, GameSettings.Fullscreen ? 1 : 0);
        Set(matchTime, Mathf.Max(0, System.Array.IndexOf(GameSettings.MatchTimes, GameSettings.MatchTime)));
        Set(stageMode, GameSettings.StageRandom ? 0 : 1);
        Set(stageSelect, Mathf.Clamp(GameSettings.StageIndex, 0, stageNames.Length - 1));
        Set(cpuLevel, GameSettings.CpuLevel);
        Set(baseMove, GameSettings.BaseMove ? 1 : 0);
        UpdateStageSelect();
        loading = false;
    }

    private static void Set(ChoiceSelector c, int index)
    {
        if (c != null) c.SetIndex(index, false);
    }

    // 「ランダム」のときは、ステージを選ぶ行を使えなくする
    private void UpdateStageSelect()
    {
        if (stageSelect == null || stageMode == null) return;
        stageSelect.interactable = stageMode.index == 1;
    }
}
