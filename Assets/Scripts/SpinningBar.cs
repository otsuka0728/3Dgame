// 動く障害物「回る棒」：ステージの真ん中で、長い棒がぐるぐる回る
// ・回る（spinTime 秒）→ 止まる（restTime 秒）をくり返す。止まるたびに、回る向きが反対になる
// ・回り出す前の warnTime 秒は、棒が小さく揺れて、回る範囲の床が光る（予告）
// ・当たると押し飛ばされる（PlayerMove.Knockback。重い人ほど飛ばされにくい）。お宝は落とさない
// ・Rigidbody（isKinematic）で回すので、プレイヤーを押しのけられる
// ・CPU 用に、NavMesh には焼かず、動く穴（NavMeshObstacle の Carve）にする
// ※ 時間は試合が始まってからの秒数で決まる（どの試合でも同じ動き。左右・上下どちらにも有利にならない）

using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Rigidbody))]
public class SpinningBar : MonoBehaviour
{
    [Header("回り方")]
    [Tooltip("回る速さ（1秒あたりの角度）")]
    public float speed = 55f;
    [Tooltip("回っている秒数")]
    public float spinTime = 8f;
    [Tooltip("止まっている秒数（予告をふくむ）")]
    public float restTime = 3f;
    [Tooltip("回り始め・止まりぎわに、ゆっくりになる秒数")]
    public float easeTime = 0.6f;
    [Tooltip("止まるたびに回る向きを反対にする")]
    public bool reverseEachTime = true;
    [Tooltip("試合が始まってから、はじめに回り出すまでの秒数（予告をふくむ）")]
    public float firstDelay = 3f;

    [Header("予告")]
    [Tooltip("回り出す何秒前から予告するか")]
    public float warnTime = 1.3f;
    [Tooltip("予告で揺らす見た目（空なら1つ目の子）")]
    public Transform shakeTarget;
    public float shakeAngle = 3f;
    public Material glowMaterial;
    public Color glowColor = new Color(1f, 0.45f, 0.1f);

    [Header("押し飛ばし")]
    [Tooltip("棒の長さの半分（回る範囲の半径）")]
    public float radius = 3f;
    [Tooltip("押し飛ばす強さ（棒の先ほど強い）")]
    public float knockPower = 8f;
    [Tooltip("同じ人を続けて押し飛ばさない秒数")]
    public float knockCooldown = 0.45f;

    private Rigidbody rb;
    private float angle;
    private float currentSpeed;    // 今の回る速さ（向きつき）
    private Renderer glow;
    private Quaternion shakeBase;
    private readonly System.Collections.Generic.Dictionary<PlayerMove, float> lastKnock = new System.Collections.Generic.Dictionary<PlayerMove, float>();

    public bool IsSpinning { get { return Mathf.Abs(currentSpeed) > 1f; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        angle = transform.eulerAngles.y;
        if (shakeTarget == null && transform.childCount > 0) shakeTarget = transform.GetChild(0);
        if (shakeTarget != null) shakeBase = shakeTarget.localRotation;

        // CPU 用：NavMesh には焼かず、今いる所だけ穴をあける
        NavMeshModifier mod = GetComponent<NavMeshModifier>();
        if (mod == null) mod = gameObject.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null && GetComponent<NavMeshObstacle>() == null)
        {
            NavMeshObstacle ob = gameObject.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Box;
            ob.center = box.center;
            ob.size = box.size + new Vector3(0.3f, 0f, 0.3f);
            ob.carving = true;
            ob.carveOnlyStationary = false;
            ob.carvingMoveThreshold = 0.05f;
        }

        // 回る範囲の床（予告で光らせる）
        glow = ObstacleGlow.MakeDisc(glowMaterial, null, Vector3.zero, radius + 0.3f);
        glow.transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
    }

    void FixedUpdate()
    {
        GameManager gm = GameManager.Instance;
        bool active = gm == null || gm.isGameActive;

        float target = 0f;
        float warnT = -1f;
        if (active)
        {
            float t = Time.timeSinceLevelLoad - firstDelay;
            float cycle = spinTime + restTime;
            if (t < 0f)
            {
                // はじめに回り出すまで（最後の warnTime 秒は予告）
                if (-t < warnTime) warnT = warnTime + t;
            }
            else
            {
                int index = Mathf.FloorToInt(t / cycle);
                float inCycle = t - index * cycle;
                float dir = reverseEachTime && index % 2 == 1 ? -1f : 1f;
                if (inCycle < spinTime)
                {
                    // ゆっくり回り出して、ゆっくり止まる
                    float k = Mathf.Min(1f, Mathf.Min(inCycle, spinTime - inCycle) / Mathf.Max(0.01f, easeTime));
                    target = speed * dir * Mathf.SmoothStep(0f, 1f, k);
                }
                else if (cycle - inCycle < warnTime)
                {
                    warnT = warnTime - (cycle - inCycle);
                }
            }
        }

        currentSpeed = target;
        angle += currentSpeed * Time.fixedDeltaTime;
        rb.MoveRotation(Quaternion.Euler(0f, angle, 0f));

        // 予告：棒を小さく揺らして、床を光らせる
        if (warnT >= 0f)
        {
            if (shakeTarget != null) shakeTarget.localRotation = shakeBase * Quaternion.Euler(0f, Mathf.Sin(warnT * 50f) * shakeAngle, 0f);
            ObstacleGlow.Pulse(glow, glowColor, warnT);
        }
        else
        {
            if (shakeTarget != null) shakeTarget.localRotation = shakeBase;
            ObstacleGlow.Hide(glow);
        }
    }

    void OnCollisionStay(Collision collision)
    {
        if (!IsSpinning) return;
        PlayerMove p = collision.gameObject.GetComponent<PlayerMove>();
        if (p == null) return;
        float last;
        if (lastKnock.TryGetValue(p, out last) && Time.time - last < knockCooldown) return;
        lastKnock[p] = Time.time;

        // 棒が動いている向き（回る向きの横）＋少し外向き
        Vector3 r = p.transform.position - transform.position;
        r.y = 0f;
        float dist = r.magnitude;
        if (dist < 0.01f) return;
        Vector3 tangent = Vector3.Cross(Vector3.up * Mathf.Sign(currentSpeed), r).normalized;
        Vector3 dir = tangent + r / dist * 0.45f;
        float power = knockPower * Mathf.Clamp(dist / radius, 0.45f, 1f);
        p.Knockback(dir, power);
    }

    void OnDestroy()
    {
        if (glow != null) Destroy(glow.gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        const int n = 32;
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
            Gizmos.DrawLine(transform.position + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius,
                            transform.position + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius);
        }
    }
}
