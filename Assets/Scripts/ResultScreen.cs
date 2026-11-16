// リザルト画面：時間切れになったら、だれが勝ったか・何点取ったかを見せる
// GameManager が Show() を呼ぶ。得点などの数字は GameManager が持っていて、ここは見せるだけ
// 流れ：「TIME UP!」→ 2人の得点がカウントアップ → 勝った人を発表 → 「もう一度遊ぶ」ボタン

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ResultScreen : MonoBehaviour
{
    [System.Serializable]
    public class PlayerCard
    {
        [Tooltip("カード全体（勝った人は少し大きくなる）")]
        public RectTransform root;
        [Tooltip("得点の数字")]
        public TextMeshProUGUI scoreText;
        [Tooltip("持ち帰った回数")]
        public TextMeshProUGUI depositText;
        [Tooltip("1回でいちばん多く持ち帰った点数")]
        public TextMeshProUGUI bestText;
        [Tooltip("勝ったときに出す「WIN!」")]
        public GameObject winLabel;
        [Tooltip("負けたときにカードを暗くする")]
        public GameObject dim;
    }

    [Header("画面の部品")]
    [Tooltip("リザルト全体（うすく出てくる）")]
    public CanvasGroup group;
    [Tooltip("「TIME UP!」")]
    public RectTransform header;
    [Tooltip("「1Pの勝ち！」など")]
    public TextMeshProUGUI winnerText;
    [Tooltip("配列の0番が1P、1番が2P")]
    public PlayerCard[] cards;
    [Tooltip("「もう一度遊ぶ」ボタン")]
    public GameObject retryButton;
    [Tooltip("リザルトを出すときにかくすもの（ゲーム中の得点パネル・タイマーなど）")]
    public GameObject[] hideOnShow;

    [Header("勝った人の文字の色（配列の0番が1P、1番が2P）")]
    public Color[] playerColors = { new Color(0.45f, 0.72f, 1f), new Color(1f, 0.45f, 0.4f) };
    public Color drawColor = new Color(1f, 0.85f, 0.3f);

    [Header("動きの速さ（秒）")]
    public float fadeTime = 0.35f;
    public float countUpTime = 1.2f;
    public float winnerScale = 1.08f;

    // GameManager から呼ぶ。winner = 勝った人の番号（-1 なら引き分け）
    public void Show(int[] scores, int[] deposits, int[] bests, int winner)
    {
        gameObject.SetActive(true);
        if (hideOnShow != null)
        {
            foreach (var go in hideOnShow) if (go != null) go.SetActive(false);
        }
        StopAllCoroutines();
        StartCoroutine(Play(scores, deposits, bests, winner));
    }

    private IEnumerator Play(int[] scores, int[] deposits, int[] bests, int winner)
    {
        // はじめは全部かくしておく
        if (group != null) group.alpha = 0f;
        if (header != null) header.localScale = Vector3.zero;
        if (winnerText != null) winnerText.transform.localScale = Vector3.zero;
        if (retryButton != null) retryButton.SetActive(false);
        for (int i = 0; i < cards.Length; i++)
        {
            PlayerCard c = cards[i];
            if (c.root != null) c.root.localScale = Vector3.zero;
            if (c.winLabel != null) c.winLabel.SetActive(false);
            if (c.dim != null) c.dim.SetActive(false);
            SetNumber(c.scoreText, "{0}", 0);
            SetNumber(c.depositText, "持ち帰り {0}回", Get(deposits, i));
            SetNumber(c.bestText, "最高 {0}点", Get(bests, i));
        }

        // ① 画面がうすく暗くなる
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            if (group != null) group.alpha = t / fadeTime;
            yield return null;
        }
        if (group != null) group.alpha = 1f;

        // ② 「TIME UP!」がぽよんと出る
        yield return Pop(header, 1f, 0.35f);

        // ③ 2人のカードが出てくる
        for (int i = 0; i < cards.Length; i++) StartCoroutine(Pop(cards[i].root, 1f, 0.3f));
        yield return Wait(0.4f);

        // ④ 得点を0から数え上げる
        for (float t = 0f; t < countUpTime; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / countUpTime, 3f); // だんだんゆっくり
            for (int i = 0; i < cards.Length; i++) SetNumber(cards[i].scoreText, "{0}", Mathf.RoundToInt(Get(scores, i) * k));
            yield return null;
        }
        for (int i = 0; i < cards.Length; i++) SetNumber(cards[i].scoreText, "{0}", Get(scores, i));
        yield return Wait(0.3f);

        // ⑤ 勝った人を発表
        if (winnerText != null)
        {
            bool draw = winner < 0;
            winnerText.text = draw ? "引き分け！" : (winner + 1) + "Pの勝ち！";
            winnerText.color = draw ? drawColor : (winner < playerColors.Length ? playerColors[winner] : Color.white);
        }
        for (int i = 0; i < cards.Length; i++)
        {
            bool win = winner < 0 || i == winner;
            if (cards[i].winLabel != null) cards[i].winLabel.SetActive(winner >= 0 && i == winner);
            if (cards[i].dim != null) cards[i].dim.SetActive(!win);
            if (winner >= 0 && i == winner) StartCoroutine(Pop(cards[i].root, winnerScale, 0.3f));
        }
        if (SoundManager.Instance != null) SoundManager.Instance.PlayScoreUp();
        yield return Pop(winnerText != null ? winnerText.rectTransform : null, 1f, 0.4f);

        // ⑥ ボタンを出す（すぐ押してしまわないように、少し待ってから）
        yield return Wait(0.6f);
        if (retryButton != null)
        {
            retryButton.SetActive(true);
            StartCoroutine(Pop(retryButton.transform as RectTransform, 1f, 0.25f));
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(retryButton);
        }
    }

    // 0 → 少し大きく → target の大きさ、とぽよんと出す
    private IEnumerator Pop(RectTransform rt, float target, float time)
    {
        if (rt == null) yield break;
        Vector3 from = rt.localScale;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = t / time;
            float over = Mathf.Sin(k * Mathf.PI) * 0.18f; // ちょっと行きすぎてから戻る
            rt.localScale = Vector3.LerpUnclamped(from, Vector3.one * target, k) + Vector3.one * over * target;
            yield return null;
        }
        rt.localScale = Vector3.one * target;
    }

    private static IEnumerator Wait(float sec)
    {
        for (float t = 0f; t < sec; t += Time.unscaledDeltaTime) yield return null;
    }

    private static int Get(int[] a, int i)
    {
        return (a != null && i < a.Length) ? a[i] : 0;
    }

    private static void SetNumber(TextMeshProUGUI text, string format, int value)
    {
        if (text != null) text.text = string.Format(format, value);
    }
}
