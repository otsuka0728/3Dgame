// ギミック「陣地のおひっこし」
// ・試合中に2回（試合時間の 1/3 と 2/3 のあたり）、陣地の場所が変わる
// ・動く3秒前に「陣地がおひっこし！」と予告して、新しい場所の床をその人の色で光らせる
// ・暴れるカメラの予告・発動中と、ラスト10秒のお宝2倍の間は動かさない（終わるのを待つ。2倍に入ったらやめる）
// ・動き方
//   個人戦：陣地がとなりの角へぐるっと回る（回る向きは試合ごとにランダム）。角はどれも真ん中から同じ距離なので、どこかだけ有利にならない
//   チーム戦：同じ側（左チームは左の辺、右チームは右の辺）の中で、上と下が入れかわる
// ・しくみ：四すみの「角」（床・壁・飾り）はその場に置いたまま、「どの角がだれの陣地か」を入れかえる
//   → 陣地（Base）の持ち主・床の色・旗・明かりの色を、新しい持ち主のものにする
//   → 2〜3人のときは空いている角があるので、使う角の壁・飾りだけ出す（CPU の NavMesh も作り直す）
// ・動いたとき：新しい陣地の中にいるほかの人・お宝・爆弾、出てきた壁と重なる物は、そっと横へどかす
//   自分の新しい陣地の中にいた人は、その場で持ち帰り（持っているお宝はなくならない）
// ・動いたあと5秒間、プレイヤーの足元に自分の陣地の方向を示す矢印を出す
// ・設定の「陣地のおひっこし」が OFF なら何もしない
// ※ 得点・時間は GameManager を見るだけ（ここでは変えない）

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class BaseMover : MonoBehaviour
{
    [Header("つながり")]
    public PlayerSlotManager slotManager;
    public CameraChaos cameraChaos;
    [Tooltip("巨大お宝の「出現！」が出ている間は、予告を出すのを少し待つ（文字が重ならないように）")]
    public GiantTreasureSpawner giantSpawner;

    [Header("いつ動くか（試合時間に対する、残り時間の割合）")]
    [Tooltip("1.0 = 試合開始、0 = 試合終了。0.667 = 試合時間の 1/3 がたったとき")]
    public float[] moveAtFractions = { 2f / 3f, 1f / 3f };
    [Tooltip("予告から動くまでの秒数")]
    public float warningTime = 3f;
    [Tooltip("暴れるカメラが始まる、何秒前までなら予告を出してよいか（動いたあとに少し間をあける）")]
    public float chaosMargin = 1f;

    [Header("予告")]
    public TextMeshProUGUI warningText;
    [Tooltip("床を光らせるマテリアル（透明・光る）")]
    public Material glowMaterial;
    [Tooltip("光らせる床の大きさ")]
    public float glowSize = 2.4f;
    [Tooltip("光の明るさ（Bloom で光って見える）")]
    public float glowIntensity = 1.8f;
    [Tooltip("光る床の上に出す「1P」などの文字のフォント")]
    public TMP_FontAsset labelFont;

    [Header("矢印（動いたあと）")]
    public float arrowTime = 5f;
    [Tooltip("足元から矢印までの距離")]
    public float arrowDistance = 0.85f;
    public float arrowLength = 0.75f;
    public float arrowWidth = 0.55f;
    [Tooltip("陣地がこれより近いときは、矢印を出さない")]
    public float arrowHideDistance = 1.4f;

    [Header("どかす")]
    [Tooltip("陣地の半分の大きさ（陣地の当たり判定 2.2 の半分）")]
    public float baseHalfSize = 1.1f;
    [Tooltip("陣地の外へどれだけはなすか")]
    public float pushMargin = 0.55f;
    [Tooltip("どかすのにかける秒数")]
    public float pushTime = 0.25f;

    public int MoveCount { get; private set; }
    public bool IsWarning { get; private set; }
    // どれかの BaseMover が予告中か（巨大お宝の「出現！」を少し待ってもらう）
    public static bool AnyWarning { get; private set; }

    // 角（シーンに置いてある、四すみの陣地のセット）
    private class Corner
    {
        public GameObject root;      // 陣地（Base の GameObject）
        public Base baseScript;
        public Renderer floor;
        public GameObject walls;
        public GameObject decor;
        public MeshFilter[] banners;
        public Light[] lights;
        public Vector3 Position { get { return root.transform.position; } }
    }

    // 持ち主ごとの見た目（はじめに、それぞれの陣地から覚えておく）
    private class OwnerLook
    {
        public Material floorMaterial;
        public Dictionary<string, Mesh> bannerMeshes = new Dictionary<string, Mesh>();
        public Color lightColor;
    }

    private Corner[] corners;
    private OwnerLook[] looks;
    private int[] cornerOwner;   // 角ごとの持ち主（いなければ -1）
    private int playerCount;
    private bool teamMode;
    private bool enabledBySettings;
    private int rotateDir;       // 個人戦で回る向き（+1 / -1）
    private bool busy;

    private PlayerMove[] players;
    private readonly List<GameObject> glows = new List<GameObject>();
    private Transform[] arrows;
    private Material[] arrowMats;
    private float arrowUntil;

    // 角の並び（ぐるっと回る順）：左下 → 左上 → 右上 → 右下（slots の番号で）
    private static readonly int[] RingOrder = { 0, 2, 1, 3 };

    void Start()
    {
        enabledBySettings = GameSettings.BaseMove;
        if (warningText != null) warningText.gameObject.SetActive(false);
        if (slotManager == null) slotManager = FindFirstObjectByType<PlayerSlotManager>();
        if (slotManager == null) { enabled = false; return; }

        playerCount = slotManager.PlayerCount;
        teamMode = slotManager.TeamMode;
        rotateDir = Random.value < 0.5f ? 1 : -1;

        int n = slotManager.slots.Length;
        corners = new Corner[n];
        looks = new OwnerLook[n];
        cornerOwner = new int[n];
        for (int i = 0; i < n; i++)
        {
            PlayerSlotManager.SlotObjects s = slotManager.slots[i];
            Corner c = new Corner();
            c.root = s.playerBase;
            c.baseScript = s.playerBase != null ? s.playerBase.GetComponent<Base>() : null;
            Transform floorT = s.playerBase != null ? s.playerBase.transform.Find("BaseFloor") : null;
            c.floor = floorT != null ? floorT.GetComponent<Renderer>() : null;
            c.walls = s.baseWalls;
            c.decor = s.baseDecor;
            List<MeshFilter> banners = new List<MeshFilter>();
            if (s.baseDecor != null)
                foreach (MeshFilter mf in s.baseDecor.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.name.StartsWith("Banner")) banners.Add(mf);
            c.banners = banners.ToArray();
            c.lights = s.baseDecor != null ? s.baseDecor.GetComponentsInChildren<Light>(true) : new Light[0];
            corners[i] = c;

            // 見た目は、PlayerSlotManager がチームの色にしたあとのものを覚える
            OwnerLook look = new OwnerLook();
            look.floorMaterial = c.floor != null ? c.floor.sharedMaterial : null;
            foreach (MeshFilter mf in c.banners) look.bannerMeshes[mf.name] = mf.sharedMesh;
            look.lightColor = c.lights.Length > 0 ? c.lights[0].color : Color.white;
            looks[i] = look;

            cornerOwner[i] = i < playerCount ? i : -1;
        }

        players = new PlayerMove[n];
        foreach (PlayerMove p in FindObjectsByType<PlayerMove>(FindObjectsSortMode.None))
            if (p.playerIndex >= 0 && p.playerIndex < n) players[p.playerIndex] = p;
        MakeArrows();
    }

    void Update()
    {
        UpdateArrows();
        if (!enabledBySettings || busy) return;
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.isGameActive) return;
        if (MoveCount >= moveAtFractions.Length) return;

        float moveAt = moveAtFractions[MoveCount] * gm.MatchLength;
        if (gm.timer > moveAt) return;

        // ラスト10秒の2倍に入る前に動き終わらないなら、この回はやめる
        if (gm.timer - warningTime <= gm.doubleTime) { MoveCount++; return; }
        if (!CanStartNow(gm)) return;
        StartCoroutine(Run());
    }

    // 今、予告を始めてよいか（暴れるカメラ・巨大お宝の出現の文字と重ならないように）
    private bool CanStartNow(GameManager gm)
    {
        if (cameraChaos != null && !cameraChaos.HasFinished)
        {
            if (cameraChaos.IsWarning || cameraChaos.IsActive) return false;
            // 予告の間に暴れるカメラが始まってしまうときも待つ
            float chaosWarnAt = cameraChaos.ActivateAt + cameraChaos.warningTime;
            if (gm.timer - warningTime - chaosMargin <= chaosWarnAt) return false;
        }
        if (giantSpawner != null && giantSpawner.announceText != null && giantSpawner.announceText.gameObject.activeInHierarchy) return false;
        return true;
    }

    // テスト用：今すぐ予告から始める
    [ContextMenu("今すぐおひっこし（テスト用）")]
    public void MoveNow()
    {
        if (busy || corners == null) return;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        busy = true;
        int[] next = NextOwners();

        // ① 予告：文字を出して、新しい場所の床を光らせる
        IsWarning = AnyWarning = true;
        ShowGlows(next);
        if (SoundManager.Instance != null) SoundManager.Instance.PlayGiantAppear();
        if (warningText != null) StartCoroutine(ShowWarning());
        float t = 0f;
        while (t < warningTime)
        {
            PulseGlows(t);
            t += Time.deltaTime;
            yield return null;
        }
        ClearGlows();
        IsWarning = AnyWarning = false;

        // 時間切れになっていたら動かさない
        if (GameManager.Instance != null && !GameManager.Instance.isGameActive) { busy = false; yield break; }

        // ② 動く
        List<Collider> newWalls = new List<Collider>();
        bool wallsChanged = false;
        for (int k = 0; k < corners.Length; k++)
        {
            bool was = cornerOwner[k] >= 0, now = next[k] >= 0;
            if (was != now)
            {
                wallsChanged = true;
                if (now && corners[k].walls != null) newWalls.AddRange(corners[k].walls.GetComponentsInChildren<Collider>(true));
            }
        }
        cornerOwner = next;
        ApplyOwners();
        MoveCount++;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayScoreUp();

        // ③ 重なった物をどかす
        Physics.SyncTransforms();
        ClearSpots(newWalls);

        // ④ 壁が出たり消えたりしたら、CPU の道を作り直す。CPU にはすぐ考え直してもらう
        if (wallsChanged && CpuNavMesh.Instance != null) CpuNavMesh.Instance.Rebuild();
        foreach (CpuBrain brain in FindObjectsByType<CpuBrain>(FindObjectsSortMode.None)) brain.ThinkSoon();

        // ⑤ 足元の矢印
        arrowUntil = Time.time + arrowTime;
        busy = false;
    }

    // 次の持ち主の並び
    private int[] NextOwners()
    {
        int n = cornerOwner.Length;
        int[] next = new int[n];
        if (teamMode)
        {
            // 同じ側の上と下を入れかえる（左：0⇔2、右：1⇔3）
            next[0] = cornerOwner[2]; next[2] = cornerOwner[0];
            next[1] = cornerOwner[3]; next[3] = cornerOwner[1];
            return next;
        }
        // 個人戦：となりの角へぐるっと回る
        for (int r = 0; r < RingOrder.Length; r++)
        {
            int from = RingOrder[r];
            int to = RingOrder[(r + rotateDir + RingOrder.Length) % RingOrder.Length];
            next[to] = cornerOwner[from];
        }
        return next;
    }

    // 角ごとに、持ち主の陣地にする（いない角は、壁・飾りごとかくす）
    private void ApplyOwners()
    {
        for (int k = 0; k < corners.Length; k++)
        {
            Corner c = corners[k];
            int owner = cornerOwner[k];
            bool used = owner >= 0;
            SetActive(c.root, used);
            SetActive(c.walls, used);
            SetActive(c.decor, used);
            if (!used) continue;

            if (c.baseScript != null) c.baseScript.ownerIndex = owner;
            OwnerLook look = looks[owner];
            if (c.floor != null && look.floorMaterial != null) c.floor.sharedMaterial = look.floorMaterial;
            foreach (MeshFilter mf in c.banners)
            {
                Mesh m;
                if (look.bannerMeshes.TryGetValue(mf.name, out m) && m != null) mf.sharedMesh = m;
            }
            foreach (Light l in c.lights) l.color = look.lightColor;

            // ぽよんと大きくなって見せる
            StartCoroutine(Pop(c.root.transform));
        }
    }

    private IEnumerator Pop(Transform tr)
    {
        Transform floor = tr.Find("BaseFloor");
        if (floor == null) yield break;
        Vector3 baseScale = floor.localScale;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            float s = 1f + Mathf.Sin(t / 0.35f * Mathf.PI) * 0.18f;
            floor.localScale = new Vector3(baseScale.x * s, baseScale.y, baseScale.z * s);
            yield return null;
        }
        floor.localScale = baseScale;
    }

    // ───── どかす ─────

    private void ClearSpots(List<Collider> newWalls)
    {
        GameManager gm = GameManager.Instance;

        // プレイヤー
        foreach (PlayerMove p in players)
        {
            if (p == null || !p.gameObject.activeInHierarchy) continue;
            Vector3 pos = p.transform.position;
            for (int k = 0; k < corners.Length; k++)
            {
                int owner = cornerOwner[k];
                if (owner < 0 || !InsideBase(pos, corners[k].Position, 0.35f)) continue;
                bool mine = gm != null ? gm.IsSameTeam(p.playerIndex, owner) : p.playerIndex == owner;
                // 自分の新しい陣地の中にいたら、そのまま持ち帰り
                if (mine) { p.DepositTreasure(); break; }
                pos = OutsideBase(pos, corners[k].Position);
            }
            pos = OutsideWalls(pos, newWalls, 0.45f);
            if ((pos - p.transform.position).sqrMagnitude > 0.0001f) StartCoroutine(Slide(p.GetComponent<Rigidbody>(), p.transform, pos));
        }

        // お宝・巨大お宝・爆弾（だれも持っていない物だけ）
        List<Transform> things = new List<Transform>();
        foreach (Treasure tr in FindObjectsByType<Treasure>(FindObjectsSortMode.None)) things.Add(tr.transform);
        foreach (GiantTreasure g in FindObjectsByType<GiantTreasure>(FindObjectsSortMode.None)) if (!g.IsCarried) things.Add(g.transform);
        foreach (Bomb b in FindObjectsByType<Bomb>(FindObjectsSortMode.None)) things.Add(b.transform);
        foreach (Transform tr in things)
        {
            Vector3 pos = tr.position;
            for (int k = 0; k < corners.Length; k++)
                if (cornerOwner[k] >= 0 && InsideBase(pos, corners[k].Position, 0.6f)) pos = OutsideBase(pos, corners[k].Position);
            pos = OutsideWalls(pos, newWalls, 0.5f);
            if ((pos - tr.position).sqrMagnitude > 0.0001f) StartCoroutine(Slide(tr.GetComponent<Rigidbody>(), tr, pos));
        }
    }

    private bool InsideBase(Vector3 p, Vector3 center, float margin)
    {
        float h = baseHalfSize + margin;
        return Mathf.Abs(p.x - center.x) < h && Mathf.Abs(p.z - center.z) < h;
    }

    // 陣地の外のいちばん近い所（陣地は角にあるので、ステージの真ん中の側へ出す）
    private Vector3 OutsideBase(Vector3 p, Vector3 center)
    {
        float edge = baseHalfSize + pushMargin;
        Vector3 byX = p, byZ = p;
        byX.x = center.x - Mathf.Sign(center.x) * edge;
        byZ.z = center.z - Mathf.Sign(center.z) * edge;
        Vector3 best = Mathf.Abs(byX.x - p.x) < Mathf.Abs(byZ.z - p.z) ? byX : byZ;
        best = CpuNavMesh.Snap(best, 1f);
        best.y = p.y;
        return best;
    }

    // 出てきた壁と重なっていたら、いちばん近い外へ
    private static Vector3 OutsideWalls(Vector3 p, List<Collider> walls, float radius)
    {
        foreach (Collider col in walls)
        {
            if (col == null) continue;
            Bounds b = col.bounds;
            b.Expand(new Vector3(radius * 2f, 0f, radius * 2f));
            if (p.x <= b.min.x || p.x >= b.max.x || p.z <= b.min.z || p.z >= b.max.z) continue;
            float left = p.x - b.min.x, right = b.max.x - p.x, down = p.z - b.min.z, up = b.max.z - p.z;
            float m = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
            if (m == left) p.x = b.min.x - 0.05f;
            else if (m == right) p.x = b.max.x + 0.05f;
            else if (m == down) p.z = b.min.z - 0.05f;
            else p.z = b.max.z + 0.05f;
        }
        return p;
    }

    // そっと動かす
    private IEnumerator Slide(Rigidbody rb, Transform tr, Vector3 to)
    {
        Vector3 from = tr.position;
        for (float t = 0f; t < pushTime; t += Time.deltaTime)
        {
            if (tr == null) yield break;
            float k = Mathf.SmoothStep(0f, 1f, t / pushTime);
            Vector3 p = Vector3.Lerp(from, to, k);
            if (rb != null && !rb.isKinematic) { rb.position = p; rb.linearVelocity = Vector3.zero; }
            else tr.position = p;
            yield return null;
        }
        if (tr == null) yield break;
        if (rb != null && !rb.isKinematic) { rb.position = to; rb.linearVelocity = Vector3.zero; }
        else tr.position = to;
    }

    // ───── 予告の光 ─────

    private void ShowGlows(int[] next)
    {
        ClearGlows();
        for (int k = 0; k < corners.Length; k++)
        {
            int owner = next[k];
            if (owner < 0) continue;
            Color color = MatchSetup.ColorOf(owner, teamMode);

            GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "BaseMoveGlow";
            Destroy(glow.GetComponent<Collider>());
            glow.transform.position = corners[k].Position + Vector3.up * 0.05f;
            glow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            glow.transform.localScale = Vector3.one * glowSize;
            Renderer r = glow.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (glowMaterial != null) r.material = glowMaterial;
            r.material.SetColor("_BaseColor", color);
            glows.Add(glow);

            // だれの陣地になるか（「1P」など）
            GameObject label = new GameObject("BaseMoveLabel");
            TextMeshPro tmp = label.AddComponent<TextMeshPro>();
            label.transform.SetParent(glow.transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            label.transform.localRotation = Quaternion.identity;
            label.transform.localScale = Vector3.one / glowSize;
            if (labelFont != null) tmp.font = labelFont;
            tmp.text = (owner + 1) + "P";
            tmp.fontSize = 9f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(3f, 1.5f);
            tmp.color = Color.Lerp(color, Color.white, 0.4f);
            tmp.outlineWidth = 0.3f;
            tmp.outlineColor = new Color32(0, 0, 0, 255);
        }
    }

    private void PulseGlows(float t)
    {
        float pulse = 0.45f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f * 1.6f);
        foreach (GameObject g in glows)
        {
            if (g == null) continue;
            Material m = g.GetComponent<Renderer>().material;
            Color c = m.GetColor("_BaseColor");
            Color hdr = new Color(c.r, c.g, c.b, 1f);
            // 色の明るさを強めて光らせる。透明度で点滅
            float max = Mathf.Max(hdr.r, Mathf.Max(hdr.g, hdr.b));
            if (max > 0.0001f) hdr = hdr / max;
            hdr *= glowIntensity;
            hdr.a = pulse;
            m.SetColor("_BaseColor", hdr);
        }
    }

    private void ClearGlows()
    {
        foreach (GameObject g in glows) if (g != null) Destroy(g);
        glows.Clear();
    }

    private IEnumerator ShowWarning()
    {
        Transform tr = warningText.transform;
        Color baseColor = warningText.color;
        warningText.gameObject.SetActive(true);
        for (float t = 0f; t < warningTime; t += Time.deltaTime)
        {
            float pop = Mathf.Clamp01(t / 0.25f);
            float blink = 0.55f + 0.45f * Mathf.Cos(t * Mathf.PI * 2f * 2f);
            Color c = baseColor; c.a = baseColor.a * blink;
            warningText.color = c;
            tr.localScale = Vector3.one * (pop + Mathf.Sin(pop * Mathf.PI) * 0.3f);
            yield return null;
        }
        warningText.color = baseColor;
        tr.localScale = Vector3.one;
        warningText.gameObject.SetActive(false);
    }

    // ───── 足元の矢印 ─────

    private void MakeArrows()
    {
        arrows = new Transform[players.Length];
        arrowMats = new Material[players.Length];
        Mesh mesh = ArrowMesh();
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == null || i >= playerCount) continue;
            GameObject go = new GameObject("BaseArrow_" + (i + 1) + "P");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (glowMaterial != null) r.material = glowMaterial;
            arrowMats[i] = r.material;
            go.SetActive(false);
            arrows[i] = go.transform;
        }
    }

    // 平らな矢印（+Z 向き）
    private Mesh ArrowMesh()
    {
        float L = arrowLength, W = arrowWidth, stem = W * 0.38f, headL = L * 0.5f;
        Vector3[] v =
        {
            new Vector3(-stem * 0.5f, 0f, 0f), new Vector3(stem * 0.5f, 0f, 0f),
            new Vector3(stem * 0.5f, 0f, L - headL), new Vector3(-stem * 0.5f, 0f, L - headL),
            new Vector3(-W * 0.5f, 0f, L - headL), new Vector3(W * 0.5f, 0f, L - headL), new Vector3(0f, 0f, L),
        };
        int[] tris = { 0, 3, 2, 0, 2, 1, 4, 6, 5 };
        Mesh m = new Mesh { name = "BaseArrow" };
        m.vertices = v;
        m.triangles = tris;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private void UpdateArrows()
    {
        if (arrows == null) return;
        float left = arrowUntil - Time.time;
        for (int i = 0; i < arrows.Length; i++)
        {
            Transform a = arrows[i];
            if (a == null) continue;
            PlayerMove p = players[i];
            Vector3 home;
            bool show = left > 0f && p != null && p.gameObject.activeInHierarchy && OwnBase(i, out home)
                        && Flat(home - p.transform.position).magnitude > arrowHideDistance;
            if (!show) { if (a.gameObject.activeSelf) a.gameObject.SetActive(false); continue; }

            OwnBase(i, out home);
            Vector3 dir = Flat(home - p.transform.position).normalized;
            a.position = p.transform.position + dir * arrowDistance + Vector3.up * 0.07f;
            a.rotation = Quaternion.LookRotation(dir, Vector3.up);
            if (!a.gameObject.activeSelf) a.gameObject.SetActive(true);

            // 最後の0.6秒で消える。少し点滅
            Color c = MatchSetup.ColorOf(i, teamMode);
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (max > 0.0001f) c = c / max * 1.6f;
            c.a = Mathf.Clamp01(left / 0.6f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 10f));
            arrowMats[i].SetColor("_BaseColor", c);
        }
    }

    private bool OwnBase(int playerIndex, out Vector3 pos)
    {
        for (int k = 0; k < cornerOwner.Length; k++)
        {
            if (cornerOwner[k] == playerIndex) { pos = corners[k].Position; return true; }
        }
        pos = Vector3.zero;
        return false;
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }

    void OnDestroy()
    {
        AnyWarning = false;
        ClearGlows();
    }
}
