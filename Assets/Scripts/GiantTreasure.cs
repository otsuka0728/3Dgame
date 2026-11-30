// 巨大お宝：試合中に2回だけ出てくる、大きくて重いお宝（GiantTreasureSpawner が出す）
// ・点数は scoreValue（10点）。ラストのお宝2倍の間に拾うと、ほかのお宝と同じく2倍
// ・重さは普通のお宝5個分（PlayerMove が carriedGiant を見て、weightPoints の分だけ遅くする）
// ・見た目は POLYBOX の金貨の大袋（普通のお宝の約2.5倍）。金貨の部分が光る
// ・拾うと、持っている人の頭の上に乗って見える（当たり判定は切る）
// ・ぶつかられたり爆弾に当たったりしたら、1個の巨大お宝のまま、その場に落ちる
// ・陣地に持ち帰ったら、ほかのお宝といっしょに得点になって消える
// ※ ふつうのお宝（Treasure）とは別のスクリプト。お宝の湧き数（Treasure.ActiveCount）には数えない

using UnityEngine;

public class GiantTreasure : MonoBehaviour
{
    [Header("お宝の設定")]
    [Tooltip("点数（ラストのお宝2倍の間は2倍になる）")]
    public int scoreValue = 10;
    [Tooltip("重さ（普通のお宝の点数で数える。宝石3点×5個分 = 15）")]
    public int weightPoints = 15;

    [Header("見た目")]
    [Tooltip("回したり浮かせたりする見た目")]
    public Transform model;
    [Tooltip("足元の光る輪など、持たれている間はかくす物")]
    public GameObject[] hideWhenCarried;
    public float spinSpeed = 60f;
    public float bobHeight = 0.12f;
    public float bobSpeed = 2f;

    [Header("頭の上に乗せるとき")]
    [Tooltip("プレイヤーの足元から、巨大お宝の底までの高さ")]
    public float carryHeight = 1.25f;
    [Tooltip("持たれている間の大きさ（1 = そのまま）")]
    public float carryScale = 0.7f;

    [Header("落としたとき")]
    [Tooltip("落とした人は、この秒数のあいだ拾い直せない")]
    public float regrabDelay = 1.0f;
    [Tooltip("ステージの中に収める範囲")]
    public Vector2 areaMin = new Vector2(-7.6f, -4.6f);
    public Vector2 areaMax = new Vector2(7.6f, 4.6f);

    // 今持っている人（だれも持っていなければ null）
    public PlayerMove Carrier { get; private set; }
    public bool IsCarried { get { return Carrier != null; } }

    private Collider trigger;
    private Vector3 modelStartPos;
    private Vector3 modelStartScale;
    private PlayerMove lastDropper;
    private float dropTime = -999f;
    private float popTimer = 999f;
    private readonly Collider[] hits = new Collider[16];

    void Awake()
    {
        trigger = GetComponent<Collider>();
        if (model != null)
        {
            modelStartPos = model.localPosition;
            modelStartScale = model.localScale;
        }
    }

    void Update()
    {
        if (model == null) return;
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (!IsCarried)
        {
            model.localPosition = modelStartPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }

        // 出てきたとき・落ちたときに、ぽよんと大きくなる
        if (popTimer < 0.4f)
        {
            popTimer += Time.deltaTime;
            float k = Mathf.Clamp01(popTimer / 0.4f);
            float s = (k + Mathf.Sin(k * Mathf.PI) * 0.4f) * (IsCarried ? carryScale : 1f);
            model.localScale = modelStartScale * s;
        }
    }

    void LateUpdate()
    {
        if (!IsCarried) return;
        if (Carrier == null) { Carrier = null; return; }
        // 頭の上について行く（少しだけゆらす）
        float bob = Mathf.Sin(Time.time * 4f) * 0.04f;
        transform.position = Carrier.transform.position + Vector3.up * (carryHeight + bob);
    }

    // 出てきたときに呼ぶ（ぽよんと出す）
    public void PlayAppear()
    {
        popTimer = 0f;
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsCarried) return;
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance != null && !GameManager.Instance.isGameActive) return;

        PlayerMove player = other.GetComponent<PlayerMove>();
        if (player == null) return;
        if (player == lastDropper && Time.time - dropTime < regrabDelay) return; // 落とした直後は拾い直せない
        if (player.CarriedGiant != null) return; // 巨大お宝は1人1個まで

        // ラストのお宝2倍の間は、価値が倍になる（倍率は GameManager が決める）
        int multiplier = GameManager.Instance != null ? GameManager.Instance.TreasureMultiplier : 1;
        int value = scoreValue * multiplier;

        Debug.Log($"{player.playerIndex + 1}P が巨大お宝をゲット！（{value}点・とても重い）");
        Carrier = player;
        SetCarriedLook(true);
        player.PickUpGiant(this, value);

        if (SoundManager.Instance != null) SoundManager.Instance.PlayPickup(Treasure.TreasureType.Chest);
    }

    // 持っている人がぶつかられた・爆弾に当たった：その場の近くに落ちる（PlayerMove から呼ばれる）
    // away = 落とす向き（ぶつかった相手と反対など）
    public void Drop(Vector3 away)
    {
        if (!IsCarried) return;
        PlayerMove from = Carrier;
        Carrier = null;
        lastDropper = from;
        dropTime = Time.time;

        transform.position = FindDropSpot(from.transform.position, away);
        SetCarriedLook(false);
        popTimer = 0f;
        Debug.Log($"{from.playerIndex + 1}P が巨大お宝を落とした！");
    }

    // 陣地に持ち帰った：得点は PlayerMove が GameManager に渡すので、ここでは消えるだけ
    public void Deliver()
    {
        Carrier = null;
        Destroy(gameObject);
    }

    private void SetCarriedLook(bool carried)
    {
        if (trigger != null) trigger.enabled = !carried;
        if (hideWhenCarried != null) foreach (var go in hideWhenCarried) if (go != null) go.SetActive(!carried);
        if (model != null)
        {
            model.localPosition = carried ? Vector3.zero : modelStartPos;
            model.localScale = modelStartScale * (carried ? carryScale : 1f);
        }
    }

    // 落とす場所を探す：まず落とした人の少し外側、だめなら少しずつ角度を変える。壁の中には落とさない
    private Vector3 FindDropSpot(Vector3 center, Vector3 away)
    {
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Vector3.back;
        away.Normalize();

        float[] distances = { 1.3f, 1.0f, 1.8f, 0.7f };
        foreach (float d in distances)
        {
            for (int i = 0; i < 12; i++)
            {
                float angle = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 30f;
                Vector3 p = center + Quaternion.Euler(0f, angle, 0f) * away * d;
                p.x = Mathf.Clamp(p.x, areaMin.x, areaMax.x);
                p.z = Mathf.Clamp(p.z, areaMin.y, areaMax.y);
                p.y = 0f;
                if (IsFree(p)) return p;
            }
        }
        // どこも空いていなければ、その人の足元に落とす
        return new Vector3(center.x, 0f, center.z);
    }

    private bool IsFree(Vector3 p)
    {
        int count = Physics.OverlapSphereNonAlloc(p + Vector3.up * 0.6f, 0.5f, hits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            if (hits[i].GetComponentInParent<PlayerMove>() != null) continue; // プレイヤーは動くのでよい
            return false; // 壁・障害物
        }
        return true;
    }
}
