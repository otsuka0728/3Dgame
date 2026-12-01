// 巨大お宝を、試合中に2回だけ、ステージのランダムな場所に出す
// ・いつ出すかは「残り時間」で決める（spawnTimes のそれぞれの範囲のどこか）
// ・陣地のすぐ近く・壁や障害物の中・動く壁の通り道には出さない
// ・出たら、画面に「巨大お宝出現！」と大きく出して、効果音を鳴らす
// ・テスト用に、Inspector のボタン（GiantTreasureSpawnerEditor）からすぐ出せる
// ※ 時間は GameManager の timer を見るだけ（ここでは変えない）

using System.Collections;
using UnityEngine;
using TMPro;

public class GiantTreasureSpawner : MonoBehaviour
{
    [Header("出す物")]
    public GiantTreasure prefab;

    [Header("いつ出すか（残り時間・秒）")]
    [Tooltip("1回目と2回目。それぞれ x〜y 秒のどこかで出す（暴れるカメラやラスト10秒と重ならないように）")]
    public Vector2[] spawnTimes = { new Vector2(44f, 50f), new Vector2(12f, 16f) };

    [Header("出す範囲（床の中）")]
    public Vector2 areaMin = new Vector2(-6.8f, -4.0f);
    public Vector2 areaMax = new Vector2(6.8f, 4.0f);
    [Tooltip("陣地のまわりで出さない範囲（陣地の中心からの x・z の距離）")]
    public Vector2 baseExcludeSize = new Vector2(3.6f, 4.4f);
    [Tooltip("壁や障害物からこれだけ離す（大きいので広め）")]
    public float clearRadius = 0.9f;
    [Tooltip("動く壁の通り道からこれだけ離す")]
    public float movingWallMargin = 1.2f;
    public int maxTries = 60;

    [Header("「巨大お宝出現！」")]
    public TextMeshProUGUI announceText;
    public float popTime = 0.35f;
    public float showTime = 1.3f;
    public float fadeTime = 0.4f;

    // 試合の決まりで出した回数（テスト用のボタンで出した分は数えない）
    public int SpawnedCount { get; private set; }

    private float[] spawnAt;
    private Base[] bases;
    private MovingWall[] movingWalls;
    private readonly Collider[] hits = new Collider[16];
    private Coroutine announcing;

    void Start()
    {
        bases = FindObjectsByType<Base>(FindObjectsSortMode.None);
        movingWalls = FindObjectsByType<MovingWall>(FindObjectsSortMode.None);
        spawnAt = new float[spawnTimes.Length];
        // 出す時間は 60秒の試合のときの値。試合時間が長いときは、その分だけずらす
        float scale = GameManager.Instance != null ? GameManager.Instance.MatchLength / 60f : 1f;
        for (int i = 0; i < spawnTimes.Length; i++) spawnAt[i] = Random.Range(spawnTimes[i].x, spawnTimes[i].y) * scale;
        if (announceText != null) announceText.gameObject.SetActive(false);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.isGameActive) return;
        if (SpawnedCount >= spawnAt.Length) return;

        // 次に出す時間になったら出す（置ける場所がなければ、次のフレームでもう一度さがす）
        if (gm.timer <= spawnAt[SpawnedCount] && Spawn()) SpawnedCount++;
    }

    // テスト用：今すぐ1個出す（回数の上限は気にしない）
    [ContextMenu("今すぐ巨大お宝を出す（テスト用）")]
    public void SpawnNow()
    {
        if (!Application.isPlaying) { Debug.LogWarning("巨大お宝は、プレイ中だけ出せます"); return; }
        Spawn();
    }

    private bool Spawn()
    {
        if (prefab == null) return false;
        for (int i = 0; i < maxTries; i++)
        {
            Vector3 pos = new Vector3(Random.Range(areaMin.x, areaMax.x), 0f, Random.Range(areaMin.y, areaMax.y));
            if (!IsFreeSpot(pos)) continue;

            GiantTreasure g = Instantiate(prefab, pos, Quaternion.identity, transform);
            g.PlayAppear();
            Debug.Log($"巨大お宝出現！ 場所:{pos}（残り{(GameManager.Instance != null ? GameManager.Instance.timer : 0f):0.0}秒）");

            if (SoundManager.Instance != null) SoundManager.Instance.PlayGiantAppear();
            if (announceText != null)
            {
                if (announcing != null) StopCoroutine(announcing);
                announcing = StartCoroutine(Announce());
            }
            return true;
        }
        return false;
    }

    private bool IsFreeSpot(Vector3 pos)
    {
        // ① 陣地のすぐ近くはだめ
        foreach (var b in bases)
        {
            Vector3 d = pos - b.transform.position;
            if (Mathf.Abs(d.x) < baseExcludeSize.x && Mathf.Abs(d.z) < baseExcludeSize.y) return false;
        }

        // ② 動く壁の通り道はだめ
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
            if (DistanceToSegmentXZ(pos, w.PathStart - dir * halfLength, w.PathEnd + dir * halfLength) < movingWallMargin) return false;
        }

        // ③ 壁・障害物・プレイヤー・ほかのお宝と重なるのはだめ
        int count = Physics.OverlapSphereNonAlloc(pos + Vector3.up * (clearRadius + 0.1f), clearRadius, hits, ~0, QueryTriggerInteraction.Collide);
        return count == 0;
    }

    private static float DistanceToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 P = new Vector2(p.x, p.z), A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z);
        Vector2 ab = B - A;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(P - A, ab) / ab.sqrMagnitude) : 0f;
        return Vector2.Distance(P, A + ab * t);
    }

    // 「巨大お宝出現！」を、ぽよんと大きく出して、少しゆらしてから消す
    private IEnumerator Announce()
    {
        Transform tr = announceText.transform;
        Color baseColor = announceText.color;
        baseColor.a = 1f;
        announceText.gameObject.SetActive(true);

        for (float t = 0f; t < popTime; t += Time.unscaledDeltaTime)
        {
            float k = t / popTime;
            tr.localScale = Vector3.one * (k + Mathf.Sin(k * Mathf.PI) * 0.45f);
            SetAlpha(baseColor, Mathf.Clamp01(k * 2f));
            yield return null;
        }
        tr.localScale = Vector3.one;
        SetAlpha(baseColor, 1f);

        for (float t = 0f; t < showTime; t += Time.unscaledDeltaTime)
        {
            tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 14f) * 3f);
            tr.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 10f));
            yield return null;
        }
        tr.localRotation = Quaternion.identity;

        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeTime;
            tr.localScale = Vector3.one * (1f + 0.25f * k);
            SetAlpha(baseColor, 1f - k);
            yield return null;
        }
        announceText.gameObject.SetActive(false);
        tr.localScale = Vector3.one;
        announceText.color = baseColor;
        announcing = null;
    }

    private void SetAlpha(Color baseColor, float a)
    {
        Color c = baseColor;
        c.a = a;
        announceText.color = c;
    }

    // シーン画面で、出す範囲（黄）と出さない陣地まわり（赤）を表示する
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = new Vector3((areaMin.x + areaMax.x) * 0.5f, 0.1f, (areaMin.y + areaMax.y) * 0.5f);
        Gizmos.DrawWireCube(c, new Vector3(areaMax.x - areaMin.x, 0.2f, areaMax.y - areaMin.y));
        Gizmos.color = Color.red;
        foreach (var b in FindObjectsByType<Base>(FindObjectsSortMode.None))
        {
            Gizmos.DrawWireCube(b.transform.position + Vector3.up * 0.1f, new Vector3(baseExcludeSize.x * 2f, 0.2f, baseExcludeSize.y * 2f));
        }
    }
}
