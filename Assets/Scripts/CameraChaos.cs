// ギミック「暴れるカメラ」
// ・試合の真ん中あたりで1回だけ発動する（残り時間が activateTimeMin〜Max 秒のどこか）
// ・発動の2秒前に「カメラが暴れるぞ！」と予告を出す
// ・発動中の10秒間、ギミック用のカメラがステージの上をゆっくりランダムに動き回る（ズームも少し）
//   → 映っていないプレイヤーは、自分の場所が分からないまま動くことになる（ヒントは出さない）
// ・10秒たったら、いつものカメラに戻る
// ※ カメラの切りかえは Cinemachine の Priority で行う（なめらかな切りかえは CinemachineBrain がやる）
// ※ 時間は GameManager の timer を見るだけ（ここでは変えない）

using System.Collections;
using UnityEngine;
using Unity.Cinemachine;
using TMPro;

public class CameraChaos : MonoBehaviour
{
    [Header("カメラ")]
    [Tooltip("ギミック用のカメラ（ふだんは Priority が低くて使われない）")]
    public CinemachineCamera chaosCamera;
    [Tooltip("発動中の Priority（いつものカメラより大きくする）")]
    public int activePriority = 30;
    [Tooltip("ふだんの Priority（いつものカメラより小さくする）")]
    public int idlePriority = 0;

    [Header("いつ発動するか（残り時間・秒）")]
    [Tooltip("この範囲のどこかで1回だけ発動する")]
    public float activateTimeMin = 28f;
    public float activateTimeMax = 33f;
    [Tooltip("何秒前に予告を出すか")]
    public float warningTime = 2f;
    [Tooltip("暴れている秒数")]
    public float chaosDuration = 10f;

    [Header("予告の文字")]
    public TextMeshProUGUI warningText;

    [Header("動き方（速すぎると酔うので、ゆっくりめ）")]
    [Tooltip("カメラが見る場所の範囲（ステージの中）")]
    public Vector2 lookAreaMin = new Vector2(-7f, -4.5f);
    public Vector2 lookAreaMax = new Vector2(7f, 4.5f);
    [Tooltip("次の場所を選ぶまでの秒数")]
    public float retargetMin = 2.2f;
    public float retargetMax = 3.2f;
    [Tooltip("見る場所が動く、いちばん速い速さ（1秒あたり）")]
    public float maxMoveSpeed = 3.5f;
    [Tooltip("なめらかさ（大きいほどゆっくり追いかける）")]
    public float smoothTime = 1.1f;
    [Tooltip("見下ろす角度")]
    public float pitch = 55f;
    [Tooltip("左右に向きを変える、いちばん大きい角度")]
    public float maxYaw = 20f;
    [Tooltip("見る場所からカメラまでの距離（小さいとズームイン）")]
    public float distanceMin = 9f;
    public float distanceMax = 16f;
    [Tooltip("画角（小さいとズームイン）")]
    public float fovMin = 32f;
    public float fovMax = 42f;

    // 今の状態（ほかのスクリプトから見られるように）
    public bool IsWarning { get; private set; }
    public bool IsActive { get; private set; }
    public bool HasFinished { get; private set; }

    private float activateAt;   // 発動する残り時間
    // 発動する残り時間（陣地のおひっこしが、重ならないように見る）
    public float ActivateAt { get { return activateAt; } }
    private bool started;

    // 動きの今の値と目標
    private Vector3 look, lookTarget, lookVel;
    private float yaw, yawTarget, yawVel;
    private float dist, distTarget, distVel;
    private float fov, fovTarget, fovVel;
    private float retargetTimer;

    void Start()
    {
        // 発動する時間は 60秒の試合のときの値。試合時間が長いときは、その分だけずらす（いつも真ん中あたり）
        float scale = GameManager.Instance != null ? GameManager.Instance.MatchLength / 60f : 1f;
        activateAt = Random.Range(activateTimeMin, activateTimeMax) * scale;
        if (chaosCamera != null) chaosCamera.Priority = idlePriority;
        if (warningText != null) warningText.gameObject.SetActive(false);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || started) return;
        if (!gm.isGameActive) return;

        // 予告を出す時間になったら、予告 → 発動 → 戻る、を順番に行う
        if (gm.timer <= activateAt + warningTime)
        {
            started = true;
            StartCoroutine(Run());
        }
    }

    // テスト用：今すぐ予告から始める
    [ContextMenu("今すぐ発動（テスト用）")]
    public void TriggerNow()
    {
        if (started) return;
        started = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        // ① 予告（2秒）
        IsWarning = true;
        if (warningText != null) StartCoroutine(ShowWarning());
        yield return Wait(warningTime);
        IsWarning = false;

        // ② 発動：ギミック用カメラに切りかえて、10秒動き回る
        IsActive = true;
        StartChaosCamera();
        float t = 0f;
        while (t < chaosDuration)
        {
            // 時間切れになったら、そこで終わる
            if (GameManager.Instance != null && !GameManager.Instance.isGameActive) break;
            MoveChaosCamera(Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }

        // ③ いつものカメラに戻る
        if (chaosCamera != null) chaosCamera.Priority = idlePriority;
        IsActive = false;
        HasFinished = true;
    }

    private void StartChaosCamera()
    {
        if (chaosCamera == null) return;

        // いつものカメラの見え方から始める（切りかえがなめらかになる）
        Camera main = Camera.main;
        Transform from = main != null ? main.transform : chaosCamera.transform;
        float startFov = main != null ? main.fieldOfView : 40f;
        Vector3 forward = from.forward;
        float down = Mathf.Max(0.01f, -forward.y);
        float toGround = from.position.y / down;
        look = from.position + forward * toGround;
        look.y = 0f;
        dist = toGround;
        yaw = from.eulerAngles.y;
        if (yaw > 180f) yaw -= 360f;
        fov = startFov;
        lookVel = Vector3.zero; yawVel = distVel = fovVel = 0f;

        PickNewTarget();
        ApplyToCamera();
        chaosCamera.Priority = activePriority;
    }

    private void MoveChaosCamera(float dt)
    {
        retargetTimer -= dt;
        if (retargetTimer <= 0f) PickNewTarget();

        look = Vector3.SmoothDamp(look, lookTarget, ref lookVel, smoothTime, maxMoveSpeed, dt);
        yaw = Mathf.SmoothDamp(yaw, yawTarget, ref yawVel, smoothTime * 1.5f, 15f, dt);
        dist = Mathf.SmoothDamp(dist, distTarget, ref distVel, smoothTime * 1.5f, 4f, dt);
        fov = Mathf.SmoothDamp(fov, fovTarget, ref fovVel, smoothTime * 1.5f, 8f, dt);
        ApplyToCamera();
    }

    // 次に見に行く場所・向き・ズームを決める
    private void PickNewTarget()
    {
        retargetTimer = Random.Range(retargetMin, retargetMax);
        lookTarget = new Vector3(Random.Range(lookAreaMin.x, lookAreaMax.x), 0f, Random.Range(lookAreaMin.y, lookAreaMax.y));
        yawTarget = Random.Range(-maxYaw, maxYaw);
        distTarget = Random.Range(distanceMin, distanceMax);
        fovTarget = Random.Range(fovMin, fovMax);
    }

    private void ApplyToCamera()
    {
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        chaosCamera.transform.SetPositionAndRotation(look + rot * new Vector3(0f, 0f, -dist), rot);
        LensSettings lens = chaosCamera.Lens;
        lens.FieldOfView = fov;
        chaosCamera.Lens = lens;
    }

    // 「カメラが暴れるぞ！」を、点滅させながら出す
    private IEnumerator ShowWarning()
    {
        Transform tr = warningText.transform;
        Color baseColor = warningText.color;
        warningText.gameObject.SetActive(true);
        for (float t = 0f; t < warningTime; t += Time.deltaTime)
        {
            float pop = Mathf.Clamp01(t / 0.25f);
            float blink = 0.55f + 0.45f * Mathf.Cos(t * Mathf.PI * 2f * 2.5f);
            Color c = baseColor; c.a = baseColor.a * blink;
            warningText.color = c;
            tr.localScale = Vector3.one * (pop + Mathf.Sin(pop * Mathf.PI) * 0.3f);
            tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 18f) * 4f);
            yield return null;
        }
        warningText.gameObject.SetActive(false);
        warningText.color = baseColor;
        tr.localScale = Vector3.one;
        tr.localRotation = Quaternion.identity;
    }

    private static IEnumerator Wait(float sec)
    {
        for (float t = 0f; t < sec; t += Time.deltaTime) yield return null;
    }
}
