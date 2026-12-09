// 動き続ける壁：スタート位置と「スタート位置＋moveOffset」の間を、なめらかに行ったり来たりする
// Rigidbody（isKinematic）で動かすので、プレイヤーを押しのけることができる
// ・pauseTime を入れると、端で止まってから動く。動き出す前の warnTime 秒は、見た目が揺れる（予告）
// ・knockPower を入れると、動いている壁の前にいる人を押し飛ばす（PlayerMove.Knockback。お宝は落とさない）
// ・どちらも 0 なら今までどおり（止まらずに動き続ける）

using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovingWall : MonoBehaviour
{
    [Tooltip("スタート位置から、どれだけ動くか")]
    public Vector3 moveOffset = new Vector3(0f, 0f, 5f);
    [Tooltip("1往復にかかる秒数（小さいほど速い）")]
    public float cycleTime = 6f;
    [Tooltip("動き始めのずれ（0〜1）。0.5にすると反対側から動き始める")]
    [Range(0f, 1f)]
    public float startPhase = 0f;

    [Header("端で止まる・予告（0 なら止まらない）")]
    [Tooltip("端で止まっている秒数（cycleTime の半分より短く）")]
    public float pauseTime = 0f;
    [Tooltip("動き出す何秒前から揺れるか")]
    public float warnTime = 0.7f;
    [Tooltip("揺れる大きさ")]
    public float shakeAmount = 0.05f;
    [Tooltip("揺らす見た目（空なら1つ目の子）")]
    public Transform shakeTarget;

    [Header("押し飛ばし（0 なら押すだけ）")]
    public float knockPower = 0f;
    [Tooltip("同じ人を続けて押し飛ばさない秒数")]
    public float knockCooldown = 0.5f;

    private Rigidbody rb;
    private Vector3 startPos;
    private Vector3 shakeBase;
    private Vector3 lastPos;
    private Vector3 velocity;
    private readonly System.Collections.Generic.Dictionary<PlayerMove, float> lastKnock = new System.Collections.Generic.Dictionary<PlayerMove, float>();

    // 動く範囲のはじめと終わり（お宝をこの通り道に湧かせないために使う）
    public Vector3 PathStart { get { return Application.isPlaying ? startPos : transform.position; } }
    public Vector3 PathEnd { get { return PathStart + moveOffset; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        startPos = transform.position;
        lastPos = startPos;
        if (shakeTarget == null && transform.childCount > 0) shakeTarget = transform.GetChild(0);
        if (shakeTarget != null) shakeBase = shakeTarget.localPosition;
    }

    void FixedUpdate()
    {
        float k;
        float warn = -1f;
        if (pauseTime <= 0f)
        {
            // 0 → 1 → 0 をなめらかにくり返す（端でゆっくりになる）
            float t = Time.time / cycleTime + startPhase;
            k = (1f - Mathf.Cos(t * Mathf.PI * 2f)) * 0.5f;
        }
        else
        {
            // 止まる → 動く（片道）→ 止まる → 動く（帰り）
            float leg = cycleTime * 0.5f;
            float pause = Mathf.Min(pauseTime, leg * 0.9f);
            float tc = Mathf.Repeat(Time.timeSinceLevelLoad + startPhase * cycleTime, cycleTime);
            bool back = tc >= leg;
            float inLeg = back ? tc - leg : tc;
            float move = inLeg < pause ? 0f : Mathf.SmoothStep(0f, 1f, (inLeg - pause) / (leg - pause));
            k = back ? 1f - move : move;
            if (inLeg < pause && pause - inLeg < warnTime) warn = warnTime - (pause - inLeg);
        }
        Vector3 pos = startPos + moveOffset * k;
        rb.MovePosition(pos);
        velocity = (pos - lastPos) / Time.fixedDeltaTime;
        lastPos = pos;

        // 予告：動き出す前に、見た目をカタカタ揺らす
        if (shakeTarget != null)
        {
            if (warn >= 0f)
            {
                Vector3 side = Vector3.Cross(Vector3.up, moveOffset.normalized);
                shakeTarget.localPosition = shakeBase + transform.InverseTransformDirection(side) * Mathf.Sin(warn * 55f) * shakeAmount;
            }
            else shakeTarget.localPosition = shakeBase;
        }
    }

    void OnCollisionStay(Collision collision)
    {
        if (knockPower <= 0f || velocity.sqrMagnitude < 0.04f) return;
        PlayerMove p = collision.gameObject.GetComponent<PlayerMove>();
        if (p == null) return;
        // 壁が進んでいる側にいる人だけ
        Vector3 toPlayer = p.transform.position - transform.position;
        if (Vector3.Dot(toPlayer, velocity) <= 0f) return;
        float last;
        if (lastKnock.TryGetValue(p, out last) && Time.time - last < knockCooldown) return;
        lastKnock[p] = Time.time;
        p.Knockback(velocity, knockPower);
    }

    // シーン画面で、動く範囲を線で表示する
    void OnDrawGizmosSelected()
    {
        Vector3 from = Application.isPlaying ? startPos : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(from, from + moveOffset);
        Gizmos.DrawWireSphere(from + moveOffset, 0.2f);
    }
}
