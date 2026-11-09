// UI用：文字の数字が増えたら、一瞬大きくなってから元に戻る（得点が増えたときの演出）
// TextMeshProUGUI と同じオブジェクトに付ける。文字の中の数字を読んで、前より大きければ動く

using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class UIPopOnIncrease : MonoBehaviour
{
    [Tooltip("いちばん大きくなるときの倍率")]
    public float popScale = 1.5f;
    [Tooltip("元に戻るまでの秒数")]
    public float duration = 0.35f;

    private TextMeshProUGUI text;
    private string lastText;
    private int lastValue;
    private float time = 999f;
    private Vector3 baseScale;

    void Awake()
    {
        text = GetComponent<TextMeshProUGUI>();
        baseScale = transform.localScale;
        lastText = text.text;
        lastValue = ReadNumber(lastText);
    }

    void LateUpdate()
    {
        if (text.text != lastText)
        {
            int value = ReadNumber(text.text);
            if (value > lastValue) time = 0f; // 増えたときだけ
            lastText = text.text;
            lastValue = value;
        }

        if (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / duration);
            // さっと大きくなって、ぽよんと戻る
            float s = 1f + (popScale - 1f) * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f);
            transform.localScale = baseScale * s;
        }
        else
        {
            transform.localScale = baseScale;
        }
    }

    // 文字の中の数字（いちばん後ろの数字のかたまり）を読む
    private static int ReadNumber(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int end = s.Length - 1;
        while (end >= 0 && !char.IsDigit(s[end])) end--;
        if (end < 0) return 0;
        int start = end;
        while (start > 0 && char.IsDigit(s[start - 1])) start--;
        int.TryParse(s.Substring(start, end - start + 1), out int v);
        return v;
    }
}
