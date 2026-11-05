// 得点・タイマー・勝敗をまとめて管理する
// プレイヤーは playerIndex（0=1P, 1=2P …）で区別する
// あとでオンライン対戦にするとき、ここを見れば全員の得点が分かるようにしておく

using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    // どこからでも GameManager.Instance で呼べるようにする
    public static GameManager Instance { get; private set; }

    [Header("UI設定（配列の0番が1P、1番が2P）")]
    public TextMeshProUGUI[] carryTexts; // 「1P 所持：○」
    public TextMeshProUGUI[] scoreTexts; // 「1P 得点：○」
    public TextMeshProUGUI timerText;
    public GameObject resultPanel;
    public TextMeshProUGUI resultText;
    public GameObject retryButton;

    [Header("ゲーム設定")]
    public int playerCount = 2;
    public float timer = 60.0f;
    public bool isGameActive = true;

    [Header("得点（陣地に持ち帰って確定した得点）")]
    public int[] scores;

    void Awake()
    {
        Instance = this;
        scores = new int[playerCount];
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

        if (playerCount >= 2 && draw) return "引き分け！";
        return (best + 1) + "Pの勝ち！";
    }

    // 陣地に持ち帰ったお宝を得点にする
    public void AddScore(int playerIndex, int amount)
    {
        if (isGameActive == false) return;
        if (playerIndex < 0 || playerIndex >= playerCount) return;

        scores[playerIndex] += amount;
        Debug.Log($"{playerIndex + 1}P 持ち帰り成功！ +{amount} 得点:{scores[playerIndex]}");
        UpdateScoreUI(playerIndex);
    }

    // プレイヤーが今持っているお宝の数を表示する
    public void UpdateCarryUI(int playerIndex, int carried)
    {
        if (carryTexts != null && playerIndex < carryTexts.Length && carryTexts[playerIndex] != null)
        {
            carryTexts[playerIndex].text = (playerIndex + 1) + "P 所持：" + carried;
        }
    }

    private void UpdateScoreUI(int playerIndex)
    {
        if (scoreTexts != null && playerIndex < scoreTexts.Length && scoreTexts[playerIndex] != null)
        {
            scoreTexts[playerIndex].text = (playerIndex + 1) + "P 得点：" + scores[playerIndex];
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            // "F1"と書くと[29.5]のように小数点第一位まできれいに表示してくれる
            timerText.text = "Time" + timer.ToString("F1");
        }
    }

    // リトライボタンから呼ぶ
    public void RetryGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
