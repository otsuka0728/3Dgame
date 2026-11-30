// ラストの「お宝2倍」が始まったら、画面に「お宝2倍！」と大きく出す
// そのあとは、タイマーの下に小さく「お宝2倍中」を出しておく
// 2倍の時間かどうかは GameManager.IsDoubleTime を見るだけ（ここでは決めない）

using System.Collections;
using UnityEngine;
using TMPro;

public class DoubleTimeUI : MonoBehaviour
{
    [Tooltip("真ん中に大きく出す「お宝2倍！」")]
    public TextMeshProUGUI bannerText;
    [Tooltip("タイマーの下に出しておく小さい「お宝2倍中」")]
    public RectTransform badge;

    [Header("動き（秒）")]
    public float popTime = 0.35f;
    public float showTime = 1.4f;
    public float fadeTime = 0.4f;
    [Tooltip("小さい表示がふわふわ大きくなる速さ（1秒に何回）")]
    public float badgePulsePerSecond = 2f;

    private bool started;

    void Start()
    {
        if (bannerText != null) bannerText.gameObject.SetActive(false);
        if (badge != null) badge.gameObject.SetActive(false);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (!started && gm.IsDoubleTime)
        {
            started = true;
            if (bannerText != null) bannerText.text = "お宝" + gm.treasureMultiplier + "倍！";
            StartCoroutine(ShowBanner());
        }

        // 小さい表示：2倍の間だけ、ふわふわさせる。終わったらかくす
        if (badge != null && badge.gameObject.activeSelf)
        {
            if (!gm.IsDoubleTime)
            {
                badge.gameObject.SetActive(false);
            }
            else
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * badgePulsePerSecond * Mathf.PI * 2f);
                badge.localScale = Vector3.one * (1f + 0.08f * wave);
            }
        }
    }

    private IEnumerator ShowBanner()
    {
        if (bannerText != null)
        {
            Transform tr = bannerText.transform;
            Color baseColor = bannerText.color;
            bannerText.gameObject.SetActive(true);

            // ① ぽよんと大きく出る
            for (float t = 0f; t < popTime; t += Time.unscaledDeltaTime)
            {
                float k = t / popTime;
                tr.localScale = Vector3.one * (k * 1.0f + Mathf.Sin(k * Mathf.PI) * 0.35f);
                SetAlpha(baseColor, Mathf.Clamp01(k * 2f));
                yield return null;
            }
            tr.localScale = Vector3.one;
            SetAlpha(baseColor, 1f);

            // ② 少し出しておく（ちょっとだけ揺らす）
            for (float t = 0f; t < showTime; t += Time.unscaledDeltaTime)
            {
                tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 12f) * 3f);
                yield return null;
            }
            tr.localRotation = Quaternion.identity;

            // ③ 上に少し動きながら消える
            Vector3 startPos = tr.localPosition;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                float k = t / fadeTime;
                tr.localPosition = startPos + Vector3.up * 60f * k;
                tr.localScale = Vector3.one * (1f - 0.3f * k);
                SetAlpha(baseColor, 1f - k);
                yield return null;
            }
            bannerText.gameObject.SetActive(false);
            tr.localPosition = startPos;
            tr.localScale = Vector3.one;
            bannerText.color = baseColor;
        }

        // ④ タイマーの下に小さく出しておく
        GameManager gm = GameManager.Instance;
        if (badge != null && gm != null && gm.IsDoubleTime) badge.gameObject.SetActive(true);
    }

    private void SetAlpha(Color baseColor, float a)
    {
        Color c = baseColor;
        c.a = baseColor.a * a;
        bannerText.color = c;
    }
}
