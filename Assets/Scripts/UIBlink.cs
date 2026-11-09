// UI用：文字や画像をふわっと点滅させる（「ボタンを押してスタート」など）
// CanvasGroup があればそれを、なければ Graphic（文字・画像）の透明度を変える

using UnityEngine;
using UnityEngine.UI;

public class UIBlink : MonoBehaviour
{
    [Tooltip("1秒に何回点滅するか")]
    public float blinkPerSecond = 1.2f;
    [Tooltip("いちばん薄いときの濃さ（0 = 消える）")]
    [Range(0f, 1f)]
    public float minAlpha = 0.15f;

    private CanvasGroup group;
    private Graphic graphic;
    private float baseAlpha = 1f;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        graphic = GetComponent<Graphic>();
        if (graphic != null) baseAlpha = graphic.color.a;
    }

    void Update()
    {
        float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * blinkPerSecond * Mathf.PI * 2f);
        float a = Mathf.Lerp(minAlpha, 1f, wave);
        if (group != null)
        {
            group.alpha = a;
        }
        else if (graphic != null)
        {
            Color c = graphic.color;
            c.a = baseAlpha * a;
            graphic.color = c;
        }
    }
}
