// 爆弾：ステージを歩き回って、プレイヤーのジャマをする
// ・ランダムな場所へ歩いて行き、着いたら次の場所を選ぶ
// ・壁や障害物の前では向きを変える。陣地のまわりには入らない
// ・近くにお宝を持ったプレイヤーがいると、追いかける
// ・プレイヤーに触れると、そのプレイヤーの所持が減って、爆弾は消える

using UnityEngine;

public class Bomb : MonoBehaviour
{
    //Inspecterから「減らすスコアの量」が自由に変更できる
    public int damageAmount = 5;

    [Tooltip("プレイヤーに当たったときに出す爆発エフェクト")]
    public GameObject explosionEffect;
    [Tooltip("プレイヤーに当たったときに鳴らす爆発の音")]
    public AudioClip explosionSound;
    [Tooltip("爆発の音の大きさ")]
    [Range(0f, 1f)]
    public float explosionVolume = 0.8f;

    [Header("歩き回る設定")]
    [Tooltip("歩く速さ")]
    public float walkSpeed = 1.5f;
    [Tooltip("プレイヤーを追いかけるときの速さ（プレイヤーより少し遅く）")]
    public float chaseSpeed = 2.5f;
    [Tooltip("お宝を持ったプレイヤーがこの距離まで近づくと追いかける")]
    public float chaseRange = 3.5f;
    [Tooltip("振り向く速さ（1秒あたりの角度）")]
    public float turnSpeed = 360f;

    [Header("歩ける範囲")]
    public Vector2 areaMin = new Vector2(-7.6f, -4.6f);
    public Vector2 areaMax = new Vector2(7.6f, 4.6f);
    [Tooltip("陣地のまわりで入らない範囲（陣地の中心からの x・z の距離）")]
    public Vector2 baseExcludeSize = new Vector2(2.6f, 3.6f);
    [Tooltip("前にこの距離まで物があったら向きを変える")]
    public float lookAhead = 0.6f;

    private Rigidbody rb;
    private Collider myCollider;
    private Animator anim;
    private Base[] bases;
    private Vector3 target;
    private float targetTimer;

    void Awake()
    {
        // 当たり判定（Trigger）を動かすので、動く用の Rigidbody を付ける
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        anim = GetComponentInChildren<Animator>();
        myCollider = GetComponent<Collider>();
    }

    void Start()
    {
        bases = FindObjectsByType<Base>(FindObjectsSortMode.None);
        PickNewTarget();
    }

    void FixedUpdate()
    {
        // ゲームが終わったら止まる
        if (GameManager.Instance != null && GameManager.Instance.isGameActive == false)
        {
            SetWalking(false);
            return;
        }

        // 動く壁に重ねられていたら、押し出される
        PushOutOfMovingWalls();

        Vector3 pos = rb.position;
        float speed = walkSpeed;

        // 近くにお宝を持ったプレイヤーがいたら追いかける
        PlayerMove prey = FindPrey(pos);
        Vector3 goal;
        if (prey != null)
        {
            goal = prey.transform.position;
            speed = chaseSpeed;
        }
        else
        {
            goal = target;
            targetTimer -= Time.fixedDeltaTime;
            // 着いた、または時間がかかりすぎたら、次の場所へ
            if (FlatDistance(pos, target) < 0.3f || targetTimer <= 0f) PickNewTarget();
        }

        Vector3 dir = goal - pos;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
        {
            SetWalking(false);
            return;
        }
        dir.Normalize();

        // 進みたい方向へ向きを変える
        Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, look, turnSpeed * Time.fixedDeltaTime));

        // 前に壁や障害物がある、または陣地のまわりに入りそうなら、歩くのをやめて別の場所を選ぶ
        Vector3 next = pos + dir * speed * Time.fixedDeltaTime;
        if (IsBlocked(pos, dir) || IsInsideBase(next) || IsOutsideArea(next))
        {
            PickNewTarget();
            SetWalking(false);
            return;
        }

        rb.MovePosition(next);
        SetWalking(true);
    }

    // 動く壁と重なっていたら、重なった分だけ外へずらす
    private void PushOutOfMovingWalls()
    {
        if (myCollider == null) return;

        Vector3 pos = rb.position;
        Collider[] near = Physics.OverlapSphere(pos + Vector3.up * 0.4f, 0.8f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var c in near)
        {
            if (c.GetComponentInParent<MovingWall>() == null) continue;

            if (Physics.ComputePenetration(myCollider, pos, rb.rotation,
                                           c, c.transform.position, c.transform.rotation,
                                           out Vector3 dir, out float dist))
            {
                dir.y = 0f;
                pos += dir.normalized * (dist + 0.02f);
            }
        }
        if (pos != rb.position) rb.position = pos;
    }

    // お宝を持っていて、近くにいるプレイヤーを探す（いちばん近い人）
    private PlayerMove FindPrey(Vector3 pos)
    {
        PlayerMove best = null;
        float bestDist = chaseRange;
        foreach (var p in FindObjectsByType<PlayerMove>(FindObjectsSortMode.None))
        {
            if (p.carriedTreasure <= 0) continue;
            if (IsInsideBase(p.transform.position)) continue; // 陣地の中までは追わない
            float d = FlatDistance(pos, p.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }

    // 次に向かう場所を選ぶ（陣地のまわりと、物がある場所はさける）
    private void PickNewTarget()
    {
        targetTimer = 6f;
        for (int i = 0; i < 20; i++)
        {
            Vector3 p = new Vector3(Random.Range(areaMin.x, areaMax.x), 0f, Random.Range(areaMin.y, areaMax.y));
            if (IsInsideBase(p)) continue;
            if (Physics.CheckSphere(p + Vector3.up * 0.5f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
            target = p;
            return;
        }
        target = rb != null ? rb.position : transform.position;
    }

    // 前に壁や障害物があるか（プレイヤーはジャマ物あつかいしない）
    private bool IsBlocked(Vector3 pos, Vector3 dir)
    {
        RaycastHit[] hits = Physics.SphereCastAll(pos + Vector3.up * 0.4f, 0.25f, dir, lookAhead, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponent<PlayerMove>() != null) continue;
            return true;
        }
        return false;
    }

    private bool IsInsideBase(Vector3 p)
    {
        if (bases == null) return false;
        foreach (var b in bases)
        {
            Vector3 d = p - b.transform.position;
            if (Mathf.Abs(d.x) < baseExcludeSize.x && Mathf.Abs(d.z) < baseExcludeSize.y) return true;
        }
        return false;
    }

    private bool IsOutsideArea(Vector3 p)
    {
        return p.x < areaMin.x || p.x > areaMax.x || p.z < areaMin.y || p.z > areaMax.y;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void SetWalking(bool walking)
    {
        if (anim != null) anim.SetBool("walk", walking);
    }

    private void OnTriggerEnter(Collider other)
    {
        //ぶつかった相手がPlayerだったら
        if (other.CompareTag("Player"))
        {
            PlayerMove playerScript = other.GetComponent<PlayerMove>();
            if (playerScript != null)
            {
                //PlayerMoveのDecreaseScore(スコアを減らす)を呼ぶ
                //減らす量を(damageAmount)をカッコに入れて渡す
                playerScript.DereaseScore(damageAmount);
            }

            //爆発エフェクトを出す（エフェクトは自分で消える）
            if (explosionEffect != null)
            {
                Instantiate(explosionEffect, transform.position, Quaternion.identity);
            }

            //爆発の音を鳴らす（爆弾はすぐ消えるので、音は別の物から鳴らす）
            PlayExplosionSound();

            //爆発して消える
            Destroy(gameObject);
        }
    }

    // 爆発の音：音だけの物を作って鳴らし、鳴り終わったら消す
    // 見下ろしカメラから遠くても同じ大きさで聞こえるように、2Dの音で鳴らす
    private void PlayExplosionSound()
    {
        if (explosionSound == null) return;
        GameObject go = new GameObject("BombExplosionSound");
        go.transform.position = transform.position;
        AudioSource source = go.AddComponent<AudioSource>();
        source.clip = explosionSound;
        source.volume = explosionVolume * GameSettings.SeVolume;
        source.spatialBlend = 0f;
        source.playOnAwake = false;
        source.Play();
        Destroy(go, explosionSound.length + 0.1f);
    }
}
