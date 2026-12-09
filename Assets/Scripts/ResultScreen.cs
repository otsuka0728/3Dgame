// リザルト画面：時間切れになったら、だれが勝ったか・何点取ったかを見せる
// GameManager が Show() を呼ぶ。得点などの数字は GameManager が持っていて、ここは見せるだけ
// 流れ：「TIME UP!」→ みんな（1〜4人）の得点がカウントアップ → 勝った人を発表 → 「もう一度遊ぶ」ボタン
// チーム戦：カードを 左チーム（1P・3P）｜右チーム（2P・4P）に分けて並べ、チームの合計も数え上げる。
//           「○○チームの勝ち！」と出して、勝ったチームでいちばんかせいだ人に「MVP」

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
    [Tooltip("配列の0番が1P、1番が2P、2番が3P、3番が4P（人数分だけ出す）")]
    public PlayerCard[] cards;
    [Tooltip("「もう一度遊ぶ」ボタン")]
    public GameObject retryButton;
    [Tooltip("リザルトを出すときにかくすもの（ゲーム中の得点パネル・タイマーなど）")]
    public GameObject[] hideOnShow;

    [Header("勝った人の文字の色（配列の0番が1P、1番が2P、2番が3P、3番が4P）")]
    public Color[] playerColors = { new Color(0.45f, 0.72f, 1f), new Color(1f, 0.45f, 0.4f), new Color(1f, 0.85f, 0.25f), new Color(0.45f, 0.9f, 0.5f) };
    public Color drawColor = new Color(1f, 0.85f, 0.3f);

    [Header("カードの並べ方（人数ごと。1人・2人・3人・4人）")]
    [Tooltip("カードの大きさ")]
    public float[] cardScales = { 1f, 1f, 0.8f, 0.66f };
    [Tooltip("となりのカードとの間（中心どうしの距離）")]
    public float[] cardSpacings = { 0f, 800f, 560f, 450f };
    [Tooltip("カードの高さ（上下の位置）")]
    public float cardY = -70f;

    private float cardScale = 1f;
    private int shownCount;

    [Header("チーム戦")]
    [Tooltip("チームの合計（0番が左チーム、1番が右チーム）。チーム戦のときだけ出す")]
    public TextMeshProUGUI[] teamTotalTexts;
    [Tooltip("チーム戦のときのカードの横の位置（1P・2P・3P・4P の順）")]
    public float[] teamCardX = { -690f, 240f, -240f, 690f };
    [Tooltip("チームの合計の文字の高さ")]
    public float teamTotalY = 180f;
    [Tooltip("勝ったチームでいちばんかせいだ人に出す文字（WIN! の所に出す）")]
    public string mvpText = "MVP";
    [Tooltip("MVP の文字の位置（カードの中。となりのカードに重ならないよう、上のまん中に出す）")]
    public Vector2 mvpPosition = new Vector2(0f, 228f);

    private bool teamMode;
    private int[] teamTotals;
    private int mvpIndex = -1;
    private string winText;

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
        LayoutCards(scores != null ? scores.Length : cards.Length);
        StartCoroutine(Play(scores, deposits, bests, winner));
    }

    // チーム戦のとき GameManager から呼ぶ。winnerTeam = 勝ったチーム（-1 なら引き分け）、mvp = MVP の人の番号
    public void ShowTeams(int[] scores, int[] deposits, int[] bests, int[] totals, int winnerTeam, int mvp)
    {
        teamMode = true;
        teamTotals = totals;
        mvpIndex = mvp;
        Show(scores, deposits, bests, winnerTeam);
    }

    // 人数に合わせて、カードを横に並べる（いない人のカードはかくす）
    private void LayoutCards(int count)
    {
        shownCount = Mathf.Clamp(count, 1, cards.Length);
        int k = Mathf.Clamp(shownCount - 1, 0, cardScales.Length - 1);
        cardScale = cardScales[k];
        float spacing = cardSpacings[Mathf.Min(k, cardSpacings.Length - 1)];
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i].root == null) continue;
            bool used = i < shownCount;
            cards[i].root.gameObject.SetActive(used);
            if (!used) continue;
            float x = (i - (shownCount - 1) * 0.5f) * spacing;
            if (teamMode && i < teamCardX.Length) x = teamCardX[i];
            cards[i].root.anchoredPosition = new Vector2(x, cardY);

            // カードの色（チーム戦なら 3P 水色・4P ピンク）
            SetColor(cards[i].root.Find("Panel"), MatchSetup.ColorOf(i, teamMode));
            SetColor(cards[i].root.Find("Badge"), MatchSetup.DarkColorOf(i, teamMode));
        }

        // チームの合計の文字（左右のチームの2枚のカードの上）
        if (teamTotalTexts != null)
        {
            for (int t = 0; t < teamTotalTexts.Length; t++)
            {
                if (teamTotalTexts[t] == null) continue;
                teamTotalTexts[t].gameObject.SetActive(teamMode);
                if (!teamMode) continue;
                float x = 0f;
                int n = 0;
                for (int i = 0; i < shownCount && i < teamCardX.Length; i++) if (MatchSetup.TeamOf(i) == t) { x += teamCardX[i]; n++; }
                teamTotalTexts[t].rectTransform.anchoredPosition = new Vector2(n > 0 ? x / n : 0f, teamTotalY);
                teamTotalTexts[t].color = t < MatchSetup.TeamColors.Length ? Color.Lerp(MatchSetup.TeamColors[t], Color.white, 0.25f) : Color.white;
            }
        }
    }

    private static void SetColor(Transform t, Color c)
    {
        Image img = t != null ? t.GetComponent<Image>() : null;
        if (img != null) img.color = c;
    }

    private void SetTeamTotals(float k)
    {
        if (!teamMode || teamTotalTexts == null) return;
        for (int t = 0; t < teamTotalTexts.Length; t++)
        {
            if (teamTotalTexts[t] == null) continue;
            int v = Mathf.RoundToInt(Get(teamTotals, t) * k);
            teamTotalTexts[t].text = MatchSetup.TeamNames[Mathf.Min(t, MatchSetup.TeamNames.Length - 1)] + "  " + v + "点";
        }
    }

    private IEnumerator Play(int[] scores, int[] deposits, int[] bests, int winner)
    {
        // はじめは全部かくしておく
        if (group != null) group.alpha = 0f;
        if (header != null) header.localScale = Vector3.zero;
        if (winnerText != null) winnerText.transform.localScale = Vector3.zero;
        if (retryButton != null) retryButton.SetActive(false);
        for (int i = 0; i < shownCount; i++)
        {
            PlayerCard c = cards[i];
            if (c.root != null) c.root.localScale = Vector3.zero;
            if (c.winLabel != null)
            {
                c.winLabel.SetActive(false);
                // WIN! と MVP を同じ文字で使い分ける（元の文字を覚えておく）
                TextMeshProUGUI label = c.winLabel.GetComponent<TextMeshProUGUI>();
                if (label != null)
                {
                    if (winText == null) winText = label.text;
                    label.text = teamMode ? mvpText : winText;
                    if (teamMode)
                    {
                        label.rectTransform.anchoredPosition = mvpPosition;
                        label.rectTransform.localRotation = Quaternion.identity;
                    }
                }
            }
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

        SetTeamTotals(0f);

        // ③ みんなのカードが出てくる
        for (int i = 0; i < shownCount; i++) StartCoroutine(Pop(cards[i].root, cardScale, 0.3f));
        yield return Wait(0.4f);

        // ④ 得点を0から数え上げる
        for (float t = 0f; t < countUpTime; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / countUpTime, 3f); // だんだんゆっくり
            for (int i = 0; i < shownCount; i++) SetNumber(cards[i].scoreText, "{0}", Mathf.RoundToInt(Get(scores, i) * k));
            SetTeamTotals(k);
            yield return null;
        }
        for (int i = 0; i < shownCount; i++) SetNumber(cards[i].scoreText, "{0}", Get(scores, i));
        SetTeamTotals(1f);
        yield return Wait(0.3f);

        // ⑤ 勝った人を発表
        if (winnerText != null)
        {
            bool draw = winner < 0;
            if (teamMode)
            {
                winnerText.text = draw ? "引き分け！" : MatchSetup.TeamNames[winner] + "の勝ち！";
                winnerText.color = draw ? drawColor : Color.Lerp(MatchSetup.TeamColors[winner], Color.white, 0.25f);
            }
            else
            {
                winnerText.text = draw ? "引き分け！" : (winner + 1) + "Pの勝ち！";
                winnerText.color = draw ? drawColor : (winner < playerColors.Length ? playerColors[winner] : Color.white);
            }
        }
        for (int i = 0; i < shownCount; i++)
        {
            // 個人戦：勝った人に WIN!、ほかは暗く。チーム戦：MVP の人に MVP、負けたチームは暗く
            bool win = winner < 0 || (teamMode ? MatchSetup.TeamOf(i) == winner : i == winner);
            bool star = teamMode ? (winner >= 0 && i == mvpIndex) : (winner >= 0 && i == winner);
            if (cards[i].winLabel != null) cards[i].winLabel.SetActive(star);
            if (cards[i].dim != null) cards[i].dim.SetActive(!win);
            // 勝った人のカードをいちばん手前に（WIN! がとなりのカードの下にかくれないように）
            if (star)
            {
                int top = cards[i].root.GetSiblingIndex();
                for (int j = 0; j < shownCount; j++) top = Mathf.Max(top, cards[j].root.GetSiblingIndex());
                cards[i].root.SetSiblingIndex(top);
            }
            if (star) StartCoroutine(Pop(cards[i].root, winnerScale * cardScale, 0.3f));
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
