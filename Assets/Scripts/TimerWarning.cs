// UI用：残り時間が少なくなったら、タイマーを赤くして点滅させる
// タイマーの枠（親）に付ける。数字は GameManager の timerText がそのまま更新する

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TimerWarning : MonoBehaviour
{
    [Tooltip("この秒数より少なくなったら警告")]
    public float warnTime = 10f;
    [Tooltip("1秒に何回点滅するか")]
    public float blinkPerSecond = 2f;

    [Header("色を変えるもの")]
    public TextMeshProUGUI timerText;
    public Image frame;

    [Header("色")]
    public Color warnTextColor = new Color(1f, 0.25f, 0.2f, 1f);
    public Color warnFrameColor = new Color(1f, 0.55f, 0.5f, 1f);

    private Color normalTextColor;
    private Color normalFrameColor;
    private Vector3 baseScale;

    void Awake()
    {
        if (timerText != null) normalTextColor = timerText.color;
        if (frame != null) normalFrameColor = frame.color;
        baseScale = transform.localScale;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        bool warn = gm != null && gm.timer <= warnTime && gm.timer > 0f;

        if (!warn)
        {
            if (timerText != null) timerText.color = normalTextColor;
            if (frame != null) frame.color = normalFrameColor;
            transform.localScale = baseScale;
            return;
        }

        // 0〜1 をくり返す（点滅）
        float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * blinkPerSecond * Mathf.PI * 2f);
        if (timerText != null)
        {
            Color c = Color.Lerp(warnTextColor, Color.white, wave * 0.6f);
            c.a = Mathf.Lerp(1f, 0.45f, wave);
            timerText.color = c;
        }
        if (frame != null) frame.color = Color.Lerp(normalFrameColor, warnFrameColor, 1f - wave);
        transform.localScale = baseScale * (1f + 0.08f * (1f - wave));
    }
}
