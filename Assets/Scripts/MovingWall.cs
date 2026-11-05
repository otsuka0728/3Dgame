// 動き続ける壁：スタート位置と「スタート位置＋moveOffset」の間を、なめらかに行ったり来たりする
// Rigidbody（isKinematic）で動かすので、プレイヤーを押しのけることができる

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

    private Rigidbody rb;
    private Vector3 startPos;

    // 動く範囲のはじめと終わり（お宝をこの通り道に湧かせないために使う）
    public Vector3 PathStart { get { return Application.isPlaying ? startPos : transform.position; } }
    public Vector3 PathEnd { get { return PathStart + moveOffset; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        startPos = transform.position;
    }

    void FixedUpdate()
    {
        // 0 → 1 → 0 をなめらかにくり返す（端でゆっくりになる）
        float t = Time.time / cycleTime + startPhase;
        float k = (1f - Mathf.Cos(t * Mathf.PI * 2f)) * 0.5f;
        rb.MovePosition(startPos + moveOffset * k);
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
