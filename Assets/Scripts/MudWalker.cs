// プレイヤーが泥沼（MudPatch）に乗っているときの動き（プレイヤーに付ける）
// ・乗っている間だけ遅くなる。持っているお宝が重い人ほど、もっと遅くなる
//   → PlayerMove のスピードの計算はそのままで、最後に SpeedMultiplier（倍率）を掛けるだけ
//   → 重さは PlayerMove.HeavyPoints（回復アイテムで軽くなった分は入らない）を使う
// ・泥沼から出たら、すぐ元の速さに戻る
// ・足元から泥のしぶきを出す。重い人ほど、キャラが少し沈んで見える（見た目だけ）

using UnityEngine;

[RequireComponent(typeof(PlayerMove))]
public class MudWalker : MonoBehaviour
{
    [Header("遅くなり方（掛け算の倍率）")]
    [Tooltip("何も持っていないときの倍率（0.6 = 6割の速さ）")]
    [Range(0.1f, 1f)] public float baseMultiplier = 0.6f;
    [Tooltip("重さ1点につき、倍率がこれだけ下がる")]
    public float multiplierPerPoint = 0.01f;
    [Tooltip("いちばん遅いときの倍率")]
    [Range(0.1f, 1f)] public float minMultiplier = 0.45f;

    [Header("沈む見た目")]
    [Tooltip("沈ませる見た目（空なら Animator の付いた子を使う）")]
    public Transform model;
    [Tooltip("何も持っていないときの沈む深さ")]
    public float sinkBase = 0.06f;
    [Tooltip("重さ1点につき、さらに沈む深さ")]
    public float sinkPerPoint = 0.008f;
    [Tooltip("いちばん深く沈むとき")]
    public float sinkMax = 0.26f;
    [Tooltip("沈む・浮かぶ速さ（1秒あたり）")]
    public float sinkSpeed = 1.2f;

    [Header("泥のしぶき")]
    public ParticleSystem splashPrefab;
    [Tooltip("歩いているときの、1秒あたりのしぶきの数")]
    public float splashPerSecond = 26f;
    [Tooltip("止まっているときの、1秒あたりのしぶきの数")]
    public float splashIdlePerSecond = 3f;

    public bool InMud { get; private set; }

    private PlayerMove player;
    private Rigidbody rb;
    private ParticleSystem splash;
    private Vector3 modelStartPos;
    private float sink;

    void Awake()
    {
        player = GetComponent<PlayerMove>();
        rb = GetComponent<Rigidbody>();
        if (model == null)
        {
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) model = anim.transform;
        }
        if (model != null) modelStartPos = model.localPosition;

        if (splashPrefab != null)
        {
            splash = Instantiate(splashPrefab, transform);
            splash.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            var em = splash.emission;
            em.rateOverTime = 0f;
            splash.Play();
        }
    }

    void Update()
    {
        bool active = GameManager.Instance == null || GameManager.Instance.isGameActive;
        InMud = active && MudPatch.IsInAnyMud(transform.position);
        int heavy = player.HeavyPoints;

        // ① 速さの倍率（出たらすぐ 1 に戻す）
        player.SpeedMultiplier = InMud
            ? Mathf.Max(minMultiplier, baseMultiplier - heavy * multiplierPerPoint)
            : 1f;

        // ② 沈む見た目（重いほど深い）
        float target = InMud ? Mathf.Min(sinkMax, sinkBase + heavy * sinkPerPoint) : 0f;
        sink = Mathf.MoveTowards(sink, target, sinkSpeed * Time.deltaTime);

        // ③ しぶき（歩いているときに多め）
        if (splash != null)
        {
            float speed = 0f;
            if (rb != null) { Vector3 v = rb.linearVelocity; v.y = 0f; speed = v.magnitude; }
            var em = splash.emission;
            em.rateOverTime = InMud ? (speed > 0.2f ? splashPerSecond : splashIdlePerSecond) : 0f;
        }
    }

    void LateUpdate()
    {
        // アニメーションのあとで、見た目だけ下げる
        if (model != null) model.localPosition = modelStartPos + Vector3.down * sink;
    }

    void OnDisable()
    {
        if (player != null) player.SpeedMultiplier = 1f;
        if (model != null) model.localPosition = modelStartPos;
    }
}
