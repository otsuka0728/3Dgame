// 動く障害物「せり上がる壁」：床から壁が出たり引っ込んだりして、通れる道が数秒ごとに変わる
// ・group 0 と group 1 の壁が、switchTime 秒ごとに入れかわる（0 が出ている間は 1 が引っ込んでいる）
// ・出てくる warnTime 秒前から、床が光って、壁の頭が少しだけ出てカタカタ揺れる（予告）
// ・出てくるとき、その場所にいるプレイヤー・お宝・爆弾は、壁の横へそっとどかす（はさまって動けなくならないように）
//   プレイヤーは少し押し飛ばされる（PlayerMove.Knockback。お宝は落とさない）
// ・CPU 用：NavMesh には焼かず、出ている間（と予告中）だけ穴をあける（NavMeshObstacle の Carve）
// ※ 時間は試合が始まってからの秒数で決まる。配置は左右・上下に鏡写しなので、どこかだけ有利にならない

using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(BoxCollider))]
public class PopUpWall : MonoBehaviour
{
    [Header("出る・引っ込む")]
    [Tooltip("0 か 1。同じ番号の壁は、いっしょに出る")]
    public int group = 0;
    [Tooltip("何秒ごとに入れかわるか")]
    public float switchTime = 6f;
    [Tooltip("出る・引っ込むのにかかる秒数")]
    public float moveTime = 0.35f;
    [Tooltip("引っ込んだときに、見た目をどれだけ下げるか（壁の高さより少し大きく）")]
    public float downDepth = 1.08f;
    [Tooltip("見た目（空なら1つ目の子）")]
    public Transform visual;

    [Header("予告")]
    public float warnTime = 1.5f;
    [Tooltip("予告のとき、壁の頭をどれだけ出すか")]
    public float peekHeight = 0.12f;
    public Material glowMaterial;
    public Color glowColor = new Color(1f, 0.35f, 0.15f);

    [Header("どかす")]
    [Tooltip("壁の横へ、どれだけはなすか")]
    public float pushMargin = 0.55f;
    [Tooltip("どかすときに押し飛ばす強さ")]
    public float knockPower = 4f;

    public bool IsUp { get; private set; }

    private BoxCollider box;
    private NavMeshObstacle obstacle;
    private Renderer glow;
    private Vector3 visualUp;
    private float height;          // 今の見た目の高さ（0 = 引っ込んでいる、1 = 出ている）
    private Coroutine moving;
    private readonly Collider[] hits = new Collider[16];

    void Awake()
    {
        box = GetComponent<BoxCollider>();
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) visualUp = visual.localPosition;

        // CPU 用：NavMesh には焼かず、出ている間だけ穴をあける
        NavMeshModifier mod = GetComponent<NavMeshModifier>();
        if (mod == null) mod = gameObject.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        obstacle = GetComponent<NavMeshObstacle>();
        if (obstacle == null)
        {
            obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = box.center;
            obstacle.size = box.size + new Vector3(0.2f, 0f, 0.2f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
        }

        glow = ObstacleGlow.MakeQuad(glowMaterial, transform, new Vector3(box.center.x, 0.03f, box.center.z), new Vector2(box.size.x + 0.3f, box.size.z + 0.3f));

        // はじめの形（group 0 が出ている）
        SetUp(ShouldBeUp(0f), true);
    }

    private bool ShouldBeUp(float t)
    {
        int phase = Mathf.FloorToInt(t / switchTime);
        return (phase % 2) == group;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.isGameActive) { ObstacleGlow.Hide(glow); return; }

        float t = Time.timeSinceLevelLoad;
        bool up = ShouldBeUp(t);
        if (up != IsUp) SetUp(up, false);

        // 予告：次に出てくる壁だけ
        float untilSwitch = switchTime - (t % switchTime);
        bool warn = !IsUp && untilSwitch < warnTime && moving == null;
        if (warn)
        {
            float wt = warnTime - untilSwitch;
            ObstacleGlow.Pulse(glow, glowColor, wt);
            if (visual != null)
            {
                float shake = Mathf.Sin(wt * 60f) * 0.03f;
                visual.localPosition = visualUp + new Vector3(shake, -downDepth + peekHeight, 0f);
            }
        }
        else
        {
            ObstacleGlow.Hide(glow);
        }
        // 予告中も CPU は通らない
        if (obstacle != null) obstacle.enabled = IsUp || warn;
    }

    private void SetUp(bool up, bool instant)
    {
        IsUp = up;
        if (up)
        {
            ClearSpot();
            box.enabled = true;
        }
        else
        {
            // 引っ込むときは、すぐ通れるようにする
            box.enabled = false;
        }
        if (moving != null) StopCoroutine(moving);
        moving = null;
        if (instant || !isActiveAndEnabled) { SetHeight(up ? 1f : 0f); return; }
        moving = StartCoroutine(Move(up ? 1f : 0f));
    }

    private IEnumerator Move(float to)
    {
        float from = height;
        for (float t = 0f; t < moveTime; t += Time.deltaTime)
        {
            SetHeight(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / moveTime)));
            yield return null;
        }
        SetHeight(to);
        moving = null;
    }

    private void SetHeight(float h)
    {
        height = h;
        if (visual != null) visual.localPosition = visualUp + Vector3.down * (downDepth * (1f - h));
    }

    // 壁が出る場所にいるプレイヤー・お宝・爆弾を、壁の横へどかす
    private void ClearSpot()
    {
        Vector3 center = transform.TransformPoint(box.center);
        Vector3 half = Vector3.Scale(box.size * 0.5f, transform.lossyScale);
        half = new Vector3(Mathf.Abs(half.x) + 0.45f, Mathf.Abs(half.y), Mathf.Abs(half.z) + 0.45f);
        int count = Physics.OverlapBoxNonAlloc(center, half, hits, transform.rotation, ~0, QueryTriggerInteraction.Collide);

        // 壁のうすい方向（こちらへどかす）
        bool thinX = Mathf.Abs(box.size.x * transform.lossyScale.x) < Mathf.Abs(box.size.z * transform.lossyScale.z);
        Vector3 normal = thinX ? transform.right : transform.forward;
        float halfThin = (thinX ? Mathf.Abs(box.size.x * transform.lossyScale.x) : Mathf.Abs(box.size.z * transform.lossyScale.z)) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            Transform target = Movable(hits[i]);
            if (target == null) continue;
            Vector3 p = target.position;
            float side = Mathf.Sign(Vector3.Dot(p - center, normal));
            if (side == 0f) side = 1f;
            Vector3 along = Vector3.ProjectOnPlane(p - center, normal);
            along.y = 0f;
            Vector3 to = center + along + normal * side * (halfThin + pushMargin);
            to = CpuNavMesh.Snap(to, 0.8f);
            to.y = p.y;
            PlayerMove pm = target.GetComponent<PlayerMove>();
            if (pm != null) pm.Knockback(normal * side, knockPower);
            StartCoroutine(Slide(target, to));
        }
    }

    // どかす物（プレイヤー・だれも持っていないお宝・爆弾）なら、その Transform を返す
    private static Transform Movable(Collider c)
    {
        PlayerMove pm = c.GetComponentInParent<PlayerMove>();
        if (pm != null) return pm.transform;
        Treasure tr = c.GetComponentInParent<Treasure>();
        if (tr != null) return tr.transform;
        GiantTreasure g = c.GetComponentInParent<GiantTreasure>();
        if (g != null) return g.IsCarried ? null : g.transform;
        Bomb b = c.GetComponentInParent<Bomb>();
        if (b != null) return b.transform;
        SppedItem s = c.GetComponentInParent<SppedItem>();
        if (s != null) return s.transform;
        return null;
    }

    private static IEnumerator Slide(Transform tr, Vector3 to)
    {
        Rigidbody rb = tr.GetComponent<Rigidbody>();
        Vector3 from = tr.position;
        const float time = 0.18f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (tr == null) yield break;
            Vector3 p = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            if (rb != null && !rb.isKinematic) rb.position = p; else tr.position = p;
            yield return null;
        }
        if (tr == null) yield break;
        if (rb != null && !rb.isKinematic) rb.position = to; else tr.position = to;
    }
}
