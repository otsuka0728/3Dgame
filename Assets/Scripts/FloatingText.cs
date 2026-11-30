// 画面に出す「+1」などの文字：3Dの場所（プレイヤーの頭の上）について行き、ポンと出て、上がりながら消える
// FeedbackManager が作って出す。終わったら自分で消える

using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class FloatingText : MonoBehaviour
{
    [Tooltip("全部で何秒出しておくか")]
    public float lifeTime = 0.9f;
    [Tooltip("ポンと大きくなる秒数")]
    public float popTime = 0.15f;
    [Tooltip("消えるまでに上がる高さ（画面の点の数）")]
    public float risePixels = 70f;

    private TextMeshProUGUI text;
    private Transform target;     // ついて行く物（プレイヤー）
    private Vector3 worldOffset;  // その物からのずれ（頭の上）
    private Vector3 lastWorldPos;
    private float time;
    private Color baseColor;
    private RectTransform rect;
    private RectTransform canvasRect;
    private Canvas canvas;

    public void Setup(string message, Color color, Transform follow, Vector3 offset)
    {
        text = GetComponent<TextMeshProUGUI>();
        rect = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
        text.text = message;
        text.color = color;
        baseColor = color;
        target = follow;
        worldOffset = offset;
        lastWorldPos = follow != null ? follow.position + offset : offset;
        time = 0f;
        UpdatePosition(0f);
        transform.localScale = Vector3.zero;
    }

    void LateUpdate()
    {
        time += Time.deltaTime;
        float k = Mathf.Clamp01(time / lifeTime);

        // ① ポンと出る（少し大きくなってから戻る）
        float scale;
        if (time < popTime)
        {
            float p = time / popTime;
            scale = p * 1.35f;
        }
        else
        {
            float p = Mathf.Clamp01((time - popTime) / 0.12f);
            scale = Mathf.Lerp(1.35f, 1f, p);
        }
        transform.localScale = Vector3.one * scale;

        // ② 上がっていく
        UpdatePosition(risePixels * (1f - (1f - k) * (1f - k)));

        // ③ 最後の3割で消える
        Color c = baseColor;
        c.a = baseColor.a * (k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
        text.color = c;

        if (time >= lifeTime) Destroy(gameObject);
    }

    private void UpdatePosition(float rise)
    {
        Camera cam = Camera.main;
        if (cam == null || canvasRect == null) return;
        if (target != null) lastWorldPos = target.position + worldOffset;
        Vector3 screen = cam.WorldToScreenPoint(lastWorldPos);
        screen.y += rise * (canvasRect.lossyScale.y > 0f ? canvasRect.lossyScale.y : 1f);

        // 画面の点から、キャンバスの中の位置に直す
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCam, out local))
        {
            rect.anchoredPosition = local;
        }
    }
}
