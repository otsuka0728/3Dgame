// 得点・（あとで）タイマー・勝敗をまとめて管理する
// あとで2人対戦・オンラインにするとき、ここを見れば全員の得点が分かるようにする

using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    // どこからでも GameManager.Instance で呼べるようにする
    public static GameManager Instance { get; private set; }

    [Header("UI設定")]
    public TextMeshProUGUI carryText; // 「所持：○」
    public TextMeshProUGUI scoreText; // 「得点：○」

    [Header("得点")]
    public int score = 0; // 陣地に持ち帰って確定した得点

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        UpdateCarryUI(0);
        UpdateScoreUI();
    }

    // 陣地に持ち帰ったお宝を得点にする
    public void AddScore(int amount)
    {
        score += amount;
        Debug.Log($"持ち帰り成功！ +{amount} 得点:{score}");
        UpdateScoreUI();
    }

    // プレイヤーが今持っているお宝の数を表示する
    public void UpdateCarryUI(int carried)
    {
        if (carryText != null)
        {
            carryText.text = "所持：" + carried;
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "得点：" + score;
        }
    }
}
