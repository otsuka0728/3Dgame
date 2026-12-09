// 得点・タイマー・勝敗をまとめて管理する
// プレイヤーは playerIndex（0=1P, 1=2P …）で区別する
// あとでオンライン対戦にするとき、ここを見れば全員の得点が分かるようにしておく
// チーム戦（4人のとき）：得点は1人ずつ持っておき、チームの合計で勝負する（左チーム＝1P・3P、右チーム＝2P・4P）

using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    // どこからでも GameManager.Instance で呼べるようにする
    public static GameManager Instance { get; private set; }

    [Header("UI設定（配列の0番が1P、1番が2P、2番が3P、3番が4P）")]
    public TextMeshProUGUI[] carryTexts; // 「1P 所持：○」
    public TextMeshProUGUI[] scoreTexts; // 「1P 得点：○」
    public TextMeshProUGUI timerText;
    public GameObject resultPanel;
    public TextMeshProUGUI resultText;
    public GameObject retryButton;
    [Tooltip("リザルト画面（あれば、勝った人・得点などをこちらで見せる）")]
    public ResultScreen resultScreen;

    [Header("チーム戦の表示（配列の0番が左チーム、1番が右チーム）")]
    [Tooltip("チームの合計得点（大きい数字）")]
    public TextMeshProUGUI[] teamTotalTexts;
    [Tooltip("チームの1人ずつの得点（小さい文字）")]
    public TextMeshProUGUI[] teamMemberTexts;

    [Header("表示の書き方（{0}=何P、{1}=数）")]
    [Tooltip("得点の書き方。例：「{0}P 得点：{1}」→「1P 得点：12」、「{1}」→「12」")]
    public string scoreFormat = "{0}P 得点：{1}";
    [Tooltip("所持の書き方。例：「{0}P 所持：{1}」→「1P 所持：3」、「×{1}」→「×3」")]
    public string carryFormat = "{0}P 所持：{1}";
    [Tooltip("タイマーの書き方（{0}=残り秒・小数あり、{1}=残り秒・切り上げの整数）。例：「Time{0:F1}」「{1}」")]
    public string timerFormat = "Time{0:F1}";

    [Header("ゲーム設定")]
    [Tooltip("この試合の人数（useMatchSetup が ON なら、参加確認画面で決めた人数になる）")]
    public int playerCount = 2;
    [Tooltip("ON なら、人数を参加確認画面の結果（MatchSetup）から決める")]
    public bool useMatchSetup = true;
    public float timer = 60.0f;
    [Tooltip("ON なら、試合時間をタイトルの設定（GameSettings.MatchTime）から決める")]
    public bool useSettingsMatchTime = true;

    // この試合の長さ（秒）。暴れるカメラ・巨大お宝が「真ん中あたり」を決めるのに使う
    public float MatchLength { get; private set; }

    // この試合がチーム戦か（4人で、参加確認画面でチーム戦を選んだとき）
    public bool TeamMode { get; private set; }
    public bool isGameActive = true;

    [Header("盛り上げ")]
    [Tooltip("残りこの秒数になったら、拾ったお宝の価値が倍になる")]
    public float doubleTime = 10f;
    [Tooltip("ラストの間、お宝の価値を何倍にするか")]
    public int treasureMultiplier = 2;

    // 今がラストの「お宝○倍」の時間か
    public bool IsDoubleTime
    {
        get { return isGameActive && timer <= doubleTime; }
    }

    // 今拾ったお宝の価値に掛ける数（ふだんは1、ラストは treasureMultiplier）
    public int TreasureMultiplier
    {
        get { return IsDoubleTime ? treasureMultiplier : 1; }
    }

    [Header("得点（陣地に持ち帰って確定した得点）")]
    public int[] scores;
    [Tooltip("陣地に持ち帰った回数")]
    public int[] depositCounts;
    [Tooltip("1回でいちばん多く持ち帰った点数")]
    public int[] bestDeposits;

    void Awake()
    {
        Instance = this;
        if (useMatchSetup) playerCount = Mathf.Clamp(MatchSetup.PlayerCount, 1, MatchSetup.MaxPlayers);
        if (useSettingsMatchTime) timer = GameSettings.MatchTime;
        MatchLength = timer;
        scores = new int[playerCount];
        depositCounts = new int[playerCount];
        bestDeposits = new int[playerCount];
        TeamMode = useMatchSetup && MatchSetup.TeamMode && playerCount == MatchSetup.MaxPlayers;
    }

    void Start()
    {
        for (int i = 0; i < playerCount; i++)
        {
            UpdateCarryUI(i, 0);
            UpdateScoreUI(i);
        }
        UpdateTimerUI();
    }

    void Update()
    {
        if (isGameActive == false) return;

        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            timer = 0;
            EndGame();
        }
        UpdateTimerUI();
    }

    // タイムアップ：勝った人を出して、リザルト画面を表示する
    private void EndGame()
    {
        isGameActive = false;
        Debug.Log("タイムアップ！");

        // リザルト画面があれば、そちらで勝った人・得点などを順番に見せる
        if (resultScreen != null && TeamMode)
        {
            int win = GetWinnerTeam();
            resultScreen.ShowTeams(scores, depositCounts, bestDeposits, new[] { GetTeamScore(0), GetTeamScore(1) }, win, win >= 0 ? GetTeamMvp(win) : -1);
            return;
        }
        if (resultScreen != null)
        {
            resultScreen.Show(scores, depositCounts, bestDeposits, GetWinnerIndex());
            return;
        }

        if (resultText != null)
        {
            resultText.text = "TIME UP!\n" + GetWinnerMessage();
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
            EventSystem.current.SetSelectedGameObject(retryButton);
        }
    }

    // いちばん得点が多い人の番号（0=1P）。同点なら -1（引き分け）
    public int GetWinnerIndex()
    {
        int best = 0;
        bool draw = false;
        for (int i = 1; i < playerCount; i++)
        {
            if (scores[i] > scores[best])
            {
                best = i;
                draw = false;
            }
            else if (scores[i] == scores[best])
            {
                draw = true;
            }
        }
        return (playerCount >= 2 && draw) ? -1 : best;
    }

    // ---------------------------------------------------------------- チーム戦

    // どちらのチームか（0 = 左チーム、1 = 右チーム）
    public int TeamOf(int playerIndex) { return MatchSetup.TeamOf(playerIndex); }

    // 同じ人か、チーム戦で味方どうしか（陣地に持ち帰れるか・ぶつかって落とすかに使う）
    public bool IsSameTeam(int a, int b)
    {
        if (a == b) return true;
        return TeamMode && TeamOf(a) == TeamOf(b);
    }

    // チームの合計得点
    public int GetTeamScore(int team)
    {
        int sum = 0;
        for (int i = 0; i < playerCount; i++) if (TeamOf(i) == team) sum += scores[i];
        return sum;
    }

    // 勝っているチーム（0 = 左、1 = 右）。同点なら -1
    public int GetWinnerTeam()
    {
        int a = GetTeamScore(0), b = GetTeamScore(1);
        if (a == b) return -1;
        return a > b ? 0 : 1;
    }

    // チームでいちばん得点を取った人（MVP）。同点なら持ち帰り1回の最高点、それも同じなら番号の小さい人
    public int GetTeamMvp(int team)
    {
        int best = -1;
        for (int i = 0; i < playerCount; i++)
        {
            if (TeamOf(i) != team) continue;
            if (best < 0 || scores[i] > scores[best] || (scores[i] == scores[best] && bestDeposits[i] > bestDeposits[best])) best = i;
        }
        return best;
    }

    // チームでいちばん得点を取った人。味方と同点なら -1
    private int GetTeamTopScorer(int team)
    {
        int best = -1;
        bool tie = false;
        for (int i = 0; i < playerCount; i++)
        {
            if (TeamOf(i) != team) continue;
            if (best < 0 || scores[i] > scores[best]) { best = i; tie = false; }
            else if (scores[i] == scores[best]) tie = true;
        }
        return tie ? -1 : best;
    }

    // 今1位の人の番号（0=1P）。同点（0点どうしも）なら -1
    // チーム戦では、勝っているチームの中でいちばん得点を取った人（チームが同点・味方どうしが同点なら -1）
    public int GetLeaderIndex()
    {
        if (TeamMode)
        {
            int team = GetWinnerTeam();
            if (team < 0) return -1;
            return GetTeamTopScorer(team);
        }

        int leader = GetWinnerIndex();
        // 1人で遊んでいて、まだ0点のときも出さない
        if (leader >= 0 && scores[leader] <= 0) return -1;
        return leader;
    }

    // いちばん得点が多い人を探す（同点なら引き分け）
    private string GetWinnerMessage()
    {
        int best = 0;
        bool draw = false;
        for (int i = 1; i < playerCount; i++)
        {
            if (scores[i] > scores[best])
            {
                best = i;
                draw = false;
            }
            else if (scores[i] == scores[best])
            {
                draw = true;
            }
        }

        if (TeamMode)
        {
            int team = GetWinnerTeam();
            return team < 0 ? "引き分け！" : MatchSetup.TeamNames[team] + "の勝ち！";
        }
        if (playerCount >= 2 && draw) return "引き分け！";
        return (best + 1) + "Pの勝ち！";
    }

    // 陣地に持ち帰ったお宝を得点にする
    public void AddScore(int playerIndex, int amount)
    {
        if (isGameActive == false) return;
        if (playerIndex < 0 || playerIndex >= playerCount) return;

        scores[playerIndex] += amount;
        depositCounts[playerIndex]++;
        if (amount > bestDeposits[playerIndex]) bestDeposits[playerIndex] = amount;
        Debug.Log($"{playerIndex + 1}P 持ち帰り成功！ +{amount} 得点:{scores[playerIndex]}");
        UpdateScoreUI(playerIndex);

        // 得点が増えた音
        if (amount > 0 && SoundManager.Instance != null) SoundManager.Instance.PlayScoreUp();
    }

    // プレイヤーが今持っているお宝の数を表示する
    public void UpdateCarryUI(int playerIndex, int carried)
    {
        if (carryTexts != null && playerIndex < carryTexts.Length && carryTexts[playerIndex] != null)
        {
            carryTexts[playerIndex].text = string.Format(carryFormat, playerIndex + 1, carried);
        }
    }

    private void UpdateScoreUI(int playerIndex)
    {
        if (scoreTexts != null && playerIndex < scoreTexts.Length && scoreTexts[playerIndex] != null)
        {
            scoreTexts[playerIndex].text = string.Format(scoreFormat, playerIndex + 1, scores[playerIndex]);
        }
        if (TeamMode) UpdateTeamUI();
    }

    // チームの合計（大きく）と、1人ずつの得点（小さく）
    private void UpdateTeamUI()
    {
        for (int t = 0; t < MatchSetup.TeamCount; t++)
        {
            if (teamTotalTexts != null && t < teamTotalTexts.Length && teamTotalTexts[t] != null)
                teamTotalTexts[t].text = GetTeamScore(t).ToString();
            if (teamMemberTexts != null && t < teamMemberTexts.Length && teamMemberTexts[t] != null)
            {
                string text = "";
                for (int i = 0; i < playerCount; i++)
                {
                    if (TeamOf(i) != t) continue;
                    if (text != "") text += "　";
                    text += "<color=#" + ColorUtility.ToHtmlStringRGB(MatchSetup.ColorOf(i)) + ">" + (i + 1) + "P</color> " + scores[i];
                }
                teamMemberTexts[t].text = text;
            }
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            // "F1"と書くと[29.5]のように小数点第一位まできれいに表示してくれる
            timerText.text = string.Format(timerFormat, timer, Mathf.CeilToInt(timer));
        }
    }

    // リトライボタンから呼ぶ
    public void RetryGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
