// お宝やアイテムを、時間ごとにステージのランダムな場所へ湧かせる
// ・陣地のまわり（壁で囲んだエリア）には湧かない
// ・壁・障害物・プレイヤー・ほかのお宝・動く壁の通り道とも重ならない場所を探す
// ・このスポナーが出す物が、合わせて maxCount 個あるときは湧かない（増えすぎて重くならないように）
// ・種類ごとにも上限（maxOnStage）を付けられる（宝箱は1個まで、など）
// ※ お宝用と、アイテム（爆弾・回復）用で、このスクリプトを2つ使っている

using UnityEngine;

public class TreasureSpawner : MonoBehaviour
{
    [System.Serializable]
    public class SpawnEntry
    {
        public GameObject prefab;
        [Tooltip("出やすさ（大きいほどよく出る）")]
        public float chance = 1f;
        [Tooltip("ステージ上にこの数あるときは、この種類は出さない（0 = 上限なし）")]
        public int maxOnStage = 0;
    }

    [Header("湧く物と出やすさ")]
    public SpawnEntry[] entries;

    [Header("湧き方")]
    [Tooltip("何秒ごとに1つ湧くか")]
    public float spawnInterval = 1.5f;
    [Tooltip("このスポナーが出す物が、合わせてこの数あるときは湧かない")]
    public int maxCount = 15;

    [Header("湧く範囲（床の中）")]
    public Vector2 areaMin = new Vector2(-7.6f, -4.6f);
    public Vector2 areaMax = new Vector2(7.6f, 4.6f);

    [Header("湧かない場所")]
    [Tooltip("陣地のまわりで湧かない範囲（陣地の中心からの x・z の距離）")]
    public Vector2 baseExcludeSize = new Vector2(2.6f, 3.6f);
    [Tooltip("ほかの物からこれだけ離す")]
    public float clearRadius = 0.6f;
    [Tooltip("動く壁の通り道からこれだけ離す")]
    public float movingWallMargin = 0.9f;
    [Tooltip("1回で場所を探す回数")]
    public int maxTries = 30;

    private float timer;
    private Base[] bases;
    private MovingWall[] movingWalls;
    private Collider[] overlapResults = new Collider[16];

    void Start()
    {
        bases = FindObjectsByType<Base>(FindObjectsSortMode.None);
        movingWalls = FindObjectsByType<MovingWall>(FindObjectsSortMode.None);
        timer = spawnInterval;
    }

    void Update()
    {
        // ゲームが終わったら湧かない
        if (GameManager.Instance != null && GameManager.Instance.isGameActive == false) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = spawnInterval;

        TrySpawn();
    }

    // このスポナーが出す物が、今ステージにいくつあるか
    public int CountAll()
    {
        int total = 0;
        foreach (var e in entries) if (e.prefab != null) total += CountOnStage(e.prefab);
        return total;
    }

    // ある種類が、今ステージにいくつあるか
    private int CountOnStage(GameObject prefab)
    {
        Treasure t = prefab.GetComponent<Treasure>();
        if (t != null)
        {
            int n = 0;
            foreach (var x in FindObjectsByType<Treasure>(FindObjectsSortMode.None)) if (x.type == t.type) n++;
            return n;
        }
        if (prefab.GetComponent<Bomb>() != null) return FindObjectsByType<Bomb>(FindObjectsSortMode.None).Length;
        if (prefab.GetComponent<SppedItem>() != null) return FindObjectsByType<SppedItem>(FindObjectsSortMode.None).Length;
        return 0;
    }

    // 1つ湧かせる。上限まであるときや、置ける場所が見つからなければ、今回はあきらめる
    public bool TrySpawn()
    {
        if (CountAll() >= maxCount) return false;

        GameObject prefab = PickPrefab();
        if (prefab == null) return false;

        for (int i = 0; i < maxTries; i++)
        {
            Vector3 pos = new Vector3(
                Random.Range(areaMin.x, areaMax.x),
                0f,
                Random.Range(areaMin.y, areaMax.y));

            if (IsFreeSpot(pos))
            {
                Instantiate(prefab, pos, Quaternion.identity, transform);
                return true;
            }
        }
        return false;
    }

    // 出やすさに合わせて、どれを出すか決める（上限まである種類は出さない）
    private GameObject PickPrefab()
    {
        if (entries == null || entries.Length == 0) return null;

        float total = 0f;
        GameObject last = null;
        bool[] canUse = new bool[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            var e = entries[i];
            canUse[i] = e.prefab != null && (e.maxOnStage <= 0 || CountOnStage(e.prefab) < e.maxOnStage);
            if (canUse[i]) { total += e.chance; last = e.prefab; }
        }
        if (total <= 0f) return null;

        float r = Random.Range(0f, total);
        for (int i = 0; i < entries.Length; i++)
        {
            if (!canUse[i]) continue;
            r -= entries[i].chance;
            if (r <= 0f) return entries[i].prefab;
        }
        return last;
    }

    // その場所に置けるか調べる
    private bool IsFreeSpot(Vector3 pos)
    {
        // ① 陣地のまわりはだめ
        foreach (var b in bases)
        {
            Vector3 d = pos - b.transform.position;
            if (Mathf.Abs(d.x) < baseExcludeSize.x && Mathf.Abs(d.z) < baseExcludeSize.y) return false;
        }

        // ② 動く壁の通り道はだめ（壁の長さのぶん、通り道を前後にのばして考える）
        foreach (var w in movingWalls)
        {
            Vector3 dir = w.moveOffset.sqrMagnitude > 0f ? w.moveOffset.normalized : Vector3.forward;
            float halfLength = 0f;
            Collider col = w.GetComponent<Collider>();
            if (col != null)
            {
                Vector3 e = col.bounds.extents;
                halfLength = Mathf.Abs(dir.x) * e.x + Mathf.Abs(dir.z) * e.z;
            }
            Vector3 a = w.PathStart - dir * halfLength;
            Vector3 b = w.PathEnd + dir * halfLength;
            if (DistanceToSegmentXZ(pos, a, b) < movingWallMargin) return false;
        }

        // ③ 壁・障害物・プレイヤー・アイテムなどと重なるのはだめ（床は高さで避ける）
        Vector3 center = pos + Vector3.up * (clearRadius + 0.1f);
        int count = Physics.OverlapSphereNonAlloc(center, clearRadius, overlapResults, ~0, QueryTriggerInteraction.Collide);
        return count == 0;
    }

    private static float DistanceToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 P = new Vector2(p.x, p.z), A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z);
        Vector2 ab = B - A;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(P - A, ab) / ab.sqrMagnitude) : 0f;
        return Vector2.Distance(P, A + ab * t);
    }

    // シーン画面で、湧く範囲（緑）と湧かない陣地まわり（赤）を表示する
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 c = new Vector3((areaMin.x + areaMax.x) * 0.5f, 0.1f, (areaMin.y + areaMax.y) * 0.5f);
        Gizmos.DrawWireCube(c, new Vector3(areaMax.x - areaMin.x, 0.2f, areaMax.y - areaMin.y));

        Gizmos.color = Color.red;
        foreach (var b in FindObjectsByType<Base>(FindObjectsSortMode.None))
        {
            Gizmos.DrawWireCube(b.transform.position + Vector3.up * 0.1f, new Vector3(baseExcludeSize.x * 2f, 0.2f, baseExcludeSize.y * 2f));
        }
    }
}
