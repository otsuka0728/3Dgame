// CPU の頭：どこへ行くかを決めて、PlayerMove に「スティックをどっちに倒すか」だけを渡す
// ・動かすのは PlayerMove のまま（重さで遅くなる・泥沼・ぶつかり・陣地に持ち帰るなどのルールは人と同じ）
// ・道は NavMesh（CpuNavMesh が試合の始めに焼く）で探して、曲がり角を順番にたどる
// ・やること（考え直すたびに1つ選ぶ）
//     持ち帰る … ある程度持ったら自分（チーム）の陣地へ（よわい：欲張りすぎる／つよい：ちょうどいいところで帰る）
//     巨大お宝 … 出たら狙いに行く。だれかが持っていたら、その人に体当たり
//     体当たり … お宝をたくさん持っている人・1位の人を、たまに狙う（チーム戦の味方は狙わない）
//     お宝     … 近くて点数の高いお宝を拾いに行く
// ・爆弾が近いと、よける。泥沼は道を探すときに「なるべく通らない」
// ・頭の上に「CPU」と小さく出して、人と区別できるようにする
// ・人より強くなりすぎないように、つよい でも人より少し遅く、考え直すのも少し遅れる
// ※ PlayerSlotManager が、CPU の枠のときだけ有効にする

using TMPro;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(PlayerMove))]
public class CpuBrain : MonoBehaviour
{
    [System.Serializable]
    public class Level
    {
        public string name = "ふつう";
        [Tooltip("何秒ごとに、どこへ行くか考え直すか（長いほど反応がにぶい）")]
        public float thinkInterval = 0.4f;
        [Tooltip("スティックをどれだけ倒すか（1 = 人と同じ速さ）")]
        [Range(0.3f, 1f)] public float speed = 0.9f;
        [Tooltip("これだけ持ったら陣地に帰る")]
        public int carryLimit = 10;
        [Tooltip("賢い帰り方（残り時間・近くの敵・陣地までの遠さを見て、早めに帰る）")]
        public bool smartReturn = false;
        [Tooltip("体当たりを考えるとき、それを選ぶ確率（0〜1）")]
        [Range(0f, 1f)] public float attackChance = 0.2f;
        [Tooltip("体当たりをしたあと、次に考えるまでの秒数")]
        public float attackCooldown = 6f;
        [Tooltip("爆弾をこの距離からよける")]
        public float bombAvoidRadius = 1.8f;
        [Tooltip("泥沼を通るときの、道の長さの何倍あつかいにするか（1 = 気にしない）")]
        public float mudCost = 3f;
        [Tooltip("進む向きのふらつき（度）")]
        public float wobble = 12f;
        [Tooltip("いちばんよいお宝ではなく、2番目・3番目を選んでしまう確率（0〜1）")]
        [Range(0f, 1f)] public float missChoice = 0.3f;
    }

    [Tooltip("0 = よわい、1 = ふつう、2 = つよい（GameSettings.CpuLevel で選ぶ）")]
    public Level[] levels =
    {
        new Level { name = "よわい", thinkInterval = 0.7f, speed = 0.78f, carryLimit = 18, smartReturn = false, attackChance = 0.1f, attackCooldown = 9f, bombAvoidRadius = 1.0f, mudCost = 1f, wobble = 25f, missChoice = 0.5f },
        new Level { name = "ふつう", thinkInterval = 0.45f, speed = 0.85f, carryLimit = 11, smartReturn = false, attackChance = 0.2f, attackCooldown = 7f, bombAvoidRadius = 1.8f, mudCost = 3f, wobble = 12f, missChoice = 0.3f },
        new Level { name = "つよい", thinkInterval = 0.35f, speed = 0.9f, carryLimit = 8, smartReturn = true, attackChance = 0.3f, attackCooldown = 5f, bombAvoidRadius = 2.4f, mudCost = 5f, wobble = 5f, missChoice = 0f },
    };

    [Header("頭の上の「CPU」")]
    public TMP_FontAsset labelFont;
    public string labelText = "CPU";
    public float labelHeight = 2.05f;
    public float labelSize = 2.6f;

    [Header("そのほか")]
    [Tooltip("体当たりで追いかける最長の秒数")]
    public float attackMaxTime = 3.5f;
    [Tooltip("体当たりの相手を探す距離（道の長さ）")]
    public float attackRange = 7f;
    [Tooltip("曲がり角にこの距離まで近づいたら、次の角へ")]
    public float cornerReach = 0.35f;

    // PlayerMove が読む入力（-1〜1。カメラから見た向き。人のスティックと同じ）
    public Vector2 MoveInput { get; private set; }

    // 今何をしているか（確認用）
    public enum Goal { Idle, Treasure, Giant, Home, Attack, Item }
    public Goal CurrentGoal { get; private set; }

    // 陣地のおひっこしのあとなど、すぐに考え直す
    public void ThinkSoon() { thinkTimer = 0f; }

    private PlayerMove player;
    private Rigidbody rb;
    private Level level;
    private NavMeshPath path;
    private NavMeshQueryFilter filter;
    private Vector3[] corners = new Vector3[0];
    private int cornerIndex;
    private Vector3 goalPos;
    private Transform goalTarget;   // 追いかける物（お宝・人）
    private float thinkTimer;
    private float attackUntil = -1f;
    private float nextAttackTime;
    private float wobbleSeed;
    private Transform label;
    private bool filterReady;
    private Bomb[] bombs = new Bomb[0];

    // 引っかかり対策
    private Vector3 lastPos;
    private float stuckTimer;
    private float sidestepUntil = -1f;
    private Vector3 sidestepDir;

    void Awake()
    {
        player = GetComponent<PlayerMove>();
        rb = GetComponent<Rigidbody>();
        path = new NavMeshPath();
        wobbleSeed = Random.Range(0f, 100f);
    }

    void OnEnable()
    {
        level = levels[Mathf.Clamp(GameSettings.CpuLevel, 0, levels.Length - 1)];
        filterReady = false;
        // 考えるタイミングを CPU ごとにずらす
        thinkTimer = Random.Range(0f, level.thinkInterval) + 0.3f;
        nextAttackTime = Time.time + Random.Range(4f, 8f);
        lastPos = transform.position;
        MakeLabel();
    }

    void OnDisable()
    {
        MoveInput = Vector2.zero;
        if (label != null) label.gameObject.SetActive(false);
    }

    void Update()
    {
        bool active = GameManager.Instance == null || GameManager.Instance.isGameActive;
        if (!active || CpuNavMesh.Instance == null || !CpuNavMesh.Instance.Ready)
        {
            MoveInput = Vector2.zero;
            return;
        }
        if (!filterReady)
        {
            // 道の探し方（泥沼をどれだけさけるか）。NavMesh ができてから決める
            filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            filter.SetAreaCost(CpuNavMesh.Instance.mudArea, level.mudCost);
            filterReady = true;
        }

        thinkTimer -= Time.deltaTime;
        if (thinkTimer <= 0f)
        {
            thinkTimer = level.thinkInterval;
            Think();
        }

        Vector3 dir = Steer();
        MoveInput = ToInput(dir);
    }

    void LateUpdate()
    {
        // 「CPU」の文字をいつもカメラに向ける
        if (label != null && Camera.main != null)
        {
            label.position = transform.position + Vector3.up * labelHeight;
            label.rotation = Camera.main.transform.rotation;
        }
    }

    // ---------------------------------------------------------------- 考える

    private void Think()
    {
        Vector3 pos = transform.position;
        bombs = FindObjectsByType<Bomb>(FindObjectsSortMode.None);

        // ① 持ち帰る（体当たりの途中でも、たくさん持ったら帰る）
        Vector3 home;
        float homeDist = NearestHome(pos, out home);
        if (ShouldGoHome(homeDist))
        {
            SetGoal(Goal.Home, null, home);
            return;
        }

        // 体当たりの途中なら、時間まで続ける（相手のお宝がなくなったらやめる）
        if (CurrentGoal == Goal.Attack && Time.time < attackUntil && goalTarget != null)
        {
            PlayerMove prey = goalTarget.GetComponent<PlayerMove>();
            if (prey != null && (prey.carriedTreasure > 0 || prey.CarriedGiant != null))
            {
                SetGoal(Goal.Attack, prey.transform);
                return;
            }
        }

        // ② 巨大お宝（落ちていれば拾いに、だれかが持っていればその人に体当たり）
        GiantTreasure giant = FindObjectAnyGiant();
        if (giant != null && player.CarriedGiant == null)
        {
            if (!giant.IsCarried)
            {
                SetGoal(Goal.Giant, giant.transform);
                return;
            }
            PlayerMove carrier = giant.Carrier;
            if (carrier != null && carrier != player && !IsAlly(carrier) && Random.value < level.attackChance * 2f
                && PathLength(pos, carrier.transform.position) < attackRange)
            {
                StartAttack(carrier);
                return;
            }
        }

        // ③ たまに体当たり（自分があまり持っていないとき）
        if (Time.time >= nextAttackTime && player.carriedTreasure <= 4)
        {
            nextAttackTime = Time.time + level.attackCooldown * Random.Range(0.7f, 1.3f);
            if (Random.value < level.attackChance)
            {
                PlayerMove prey = FindPrey(pos);
                if (prey != null)
                {
                    StartAttack(prey);
                    return;
                }
            }
        }

        // ④ 重くなってきたら、回復アイテム（ふつう・つよい）
        if (level.mudCost > 1f && player.HeavyPoints >= 8)
        {
            SppedItem item = FindNearest<SppedItem>(pos, 6f);
            if (item != null)
            {
                SetGoal(Goal.Item, item.transform);
                return;
            }
        }

        // ⑤ お宝
        Treasure best = FindBestTreasure(pos);
        if (best != null)
        {
            SetGoal(Goal.Treasure, best.transform);
            return;
        }

        // 何もなければ、持っている分を持ち帰る／まん中へ
        if (player.carriedTreasure > 0) SetGoal(Goal.Home, null, home);
        else SetGoal(Goal.Idle, null, Vector3.zero);
    }

    // 陣地に帰るか
    private bool ShouldGoHome(float homeDist)
    {
        int carry = player.carriedTreasure;
        if (carry <= 0) return false;
        if (player.CarriedGiant != null) return true;            // 巨大お宝は重いので、すぐ持ち帰る
        if (carry >= level.carryLimit) return true;

        GameManager gm = GameManager.Instance;
        float timeLeft = gm != null ? gm.timer : 999f;
        float speed = Mathf.Max(0.5f, player.moveSpeed * level.speed);
        float travel = homeDist / speed;

        if (level.smartReturn)
        {
            // 時間ぎりぎりになる前に帰る
            if (timeLeft < travel + 2.5f) return true;
            // 遠くまで来ていて、そこそこ持っている
            if (carry >= level.carryLimit - 3 && homeDist > 6f) return true;
            // 敵が近くにいて、奪われそう
            if (carry >= 4 && NearestEnemyDistance(transform.position) < 2.5f) return true;
        }
        else
        {
            // ふつう・よわいも、時間切れの直前には帰る（よわいは間に合わないことも多い）
            if (timeLeft < travel + (level.carryLimit > 14 ? 0.5f : 1.5f)) return true;
        }
        return false;
    }

    private void StartAttack(PlayerMove prey)
    {
        attackUntil = Time.time + attackMaxTime;
        SetGoal(Goal.Attack, prey.transform);
    }

    private void SetGoal(Goal goal, Transform target, Vector3 fallback = default(Vector3))
    {
        CurrentGoal = goal;
        goalTarget = target;
        goalPos = target != null ? target.position : fallback;
        if (goal == Goal.Idle) goalPos = Vector3.zero;
        Plan(goalPos);
    }

    // 道を探す
    private void Plan(Vector3 to)
    {
        Vector3 from = CpuNavMesh.Snap(transform.position);
        Vector3 end = CpuNavMesh.Snap(to);
        if (NavMesh.CalculatePath(from, end, filter, path) && path.corners.Length > 0)
        {
            corners = path.corners;
            cornerIndex = corners.Length > 1 ? 1 : 0;
        }
        else
        {
            corners = new[] { to };
            cornerIndex = 0;
        }
    }

    // ---------------------------------------------------------------- 動く

    private Vector3 Steer()
    {
        Vector3 pos = transform.position;

        // 追いかけている物が消えたら、すぐ考え直す
        if ((CurrentGoal == Goal.Treasure || CurrentGoal == Goal.Giant || CurrentGoal == Goal.Item || CurrentGoal == Goal.Attack) && goalTarget == null)
        {
            thinkTimer = 0f;
            return Vector3.zero;
        }
        // 人を追うときは、相手が動くので、道の最後を相手の今の場所にする
        if (CurrentGoal == Goal.Attack && goalTarget != null && corners.Length > 0)
            corners[corners.Length - 1] = goalTarget.position;

        // 曲がり角をたどる
        while (cornerIndex < corners.Length - 1 && Flat(corners[cornerIndex] - pos).magnitude < cornerReach) cornerIndex++;
        Vector3 dir = cornerIndex < corners.Length ? Flat(corners[cornerIndex] - pos) : Vector3.zero;

        // 目的地に着いた
        if (cornerIndex >= corners.Length - 1 && dir.magnitude < 0.15f)
        {
            if (CurrentGoal == Goal.Home || CurrentGoal == Goal.Idle) thinkTimer = Mathf.Min(thinkTimer, 0.1f);
            dir = Vector3.zero;
        }
        if (dir.sqrMagnitude > 0.0001f) dir.Normalize();

        // 爆弾をよける：進む先にある爆弾だけ、横にずれてよける
        // （後ろへ下がると壁に追いつめられて動けなくなるので、下がらない）
        if (dir.sqrMagnitude > 0.0001f)
        {
            Vector3 avoid = Vector3.zero;
            foreach (Bomb bomb in bombs)
            {
                if (bomb == null) continue;
                Vector3 toBomb = Flat(bomb.transform.position - pos);
                float d = toBomb.magnitude;
                if (d > level.bombAvoidRadius || d < 0.01f) continue;
                if (Vector3.Dot(toBomb, dir) <= 0f) continue; // 後ろの爆弾は気にしない
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                if (Vector3.Dot(side, toBomb) > 0f) side = -side; // 爆弾と反対の横へ
                avoid += side * (1f - d / level.bombAvoidRadius) * 1.6f;
            }
            dir = (dir + avoid).normalized;
        }

        // 引っかかったら、少し横にずれてから考え直す
        if (Time.time < sidestepUntil) return sidestepDir;
        float moved = Flat(pos - lastPos).magnitude;
        lastPos = pos;
        if (dir.sqrMagnitude > 0.01f && moved < 0.25f * Time.deltaTime)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer > 0.6f)
            {
                stuckTimer = 0f;
                sidestepDir = Quaternion.Euler(0f, Random.value < 0.5f ? 90f : -90f, 0f) * dir.normalized;
                sidestepUntil = Time.time + 0.35f;
                thinkTimer = 0.35f;
            }
        }
        else stuckTimer = 0f;

        if (dir.sqrMagnitude < 0.0001f) return Vector3.zero;

        // 少しふらつかせる（人っぽく、強すぎないように）
        float angle = (Mathf.PerlinNoise(wobbleSeed, Time.time * 0.8f) - 0.5f) * 2f * level.wobble;
        dir = Quaternion.Euler(0f, angle, 0f) * dir.normalized;
        return dir * level.speed;
    }

    // 行きたい向き（世界）を、スティックの入力（カメラから見た向き）に直す
    private static Vector2 ToInput(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return Vector2.zero;
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 forward = cam != null ? cam.forward : Vector3.forward;
        Vector3 right = cam != null ? cam.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        return Vector2.ClampMagnitude(new Vector2(Vector3.Dot(dir, right), Vector3.Dot(dir, forward)), 1f);
    }

    // ---------------------------------------------------------------- さがす

    // いちばん近い自分（チーム）の陣地
    private float NearestHome(Vector3 pos, out Vector3 home)
    {
        home = pos;
        float best = float.MaxValue;
        GameManager gm = GameManager.Instance;
        foreach (Base b in FindObjectsByType<Base>(FindObjectsSortMode.None))
        {
            bool mine = gm != null ? gm.IsSameTeam(player.playerIndex, b.ownerIndex) : b.ownerIndex == player.playerIndex;
            if (!mine) continue;
            float d = PathLength(pos, b.transform.position);
            if (d < best)
            {
                best = d;
                home = b.transform.position;
            }
        }
        return best == float.MaxValue ? 0f : best;
    }

    // 拾いに行くお宝：点数が高くて近いもの（ほかの人のほうがずっと近いものは、つよいとあきらめる）
    private Treasure FindBestTreasure(Vector3 pos)
    {
        Treasure[] all = FindObjectsByType<Treasure>(FindObjectsSortMode.None);
        Treasure best = null, second = null, third = null;
        float bestScore = 0f, secondScore = 0f, currentScore = -1f;
        Treasure current = CurrentGoal == Goal.Treasure && goalTarget != null ? goalTarget.GetComponent<Treasure>() : null;
        GameManager gm = GameManager.Instance;
        int mult = gm != null ? gm.TreasureMultiplier : 1;
        foreach (Treasure t in all)
        {
            float straight = Flat(t.transform.position - pos).magnitude;
            if (straight > 14f) continue;
            float d = PathLength(pos, t.transform.position);
            if (d == float.MaxValue) continue;
            float value = t.scoreValue * mult;
            // 欲張らない CPU（つよい）は、重いお宝を持ちすぎない
            if (level.smartReturn && player.carriedTreasure + value > level.carryLimit + 4) value *= 0.4f;
            float score = value / (d + 1.5f);
            if (level.smartReturn && OtherIsCloser(t.transform.position, d)) score *= 0.3f;
            if (IsNearBomb(t.transform.position, level.bombAvoidRadius)) score *= 0.3f;
            if (t == current) currentScore = score;
            if (score > bestScore)
            {
                third = second;
                second = best;
                secondScore = bestScore;
                bestScore = score;
                best = t;
            }
            else if (score > secondScore)
            {
                third = second;
                second = t;
                secondScore = score;
            }
        }
        // 今ねらっているお宝は、ずっとよいお宝が出てこない限り変えない（行ったり来たりしないように）
        if (current != null && currentScore >= bestScore * 0.6f) return current;
        // よわい・ふつうは、ときどき一番よいお宝を見のがす
        if (Random.value < level.missChoice)
        {
            if (third != null && Random.value < 0.4f) return third;
            if (second != null) return second;
        }
        return best;
    }

    // 体当たりの相手：お宝をたくさん持っている人・1位の人（味方と自分以外）
    private PlayerMove FindPrey(Vector3 pos)
    {
        GameManager gm = GameManager.Instance;
        int leader = gm != null ? gm.GetLeaderIndex() : -1;
        PlayerMove best = null;
        float bestScore = 0f;
        foreach (PlayerMove p in FindObjectsByType<PlayerMove>(FindObjectsSortMode.None))
        {
            if (p == player || IsAlly(p)) continue;
            bool isLeader = p.playerIndex == leader;
            if (p.carriedTreasure < 5 && !(isLeader && p.carriedTreasure > 0)) continue;
            float d = PathLength(pos, p.transform.position);
            if (d > attackRange) continue;
            float score = p.carriedTreasure + (isLeader ? 6f : 0f) - d;
            if (score > bestScore)
            {
                bestScore = score;
                best = p;
            }
        }
        return best;
    }

    private T FindNearest<T>(Vector3 pos, float maxDist) where T : Component
    {
        T best = null;
        float bestDist = maxDist;
        foreach (T t in FindObjectsByType<T>(FindObjectsSortMode.None))
        {
            float d = PathLength(pos, t.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = t;
            }
        }
        return best;
    }

    private static GiantTreasure FindObjectAnyGiant()
    {
        return FindAnyObjectByType<GiantTreasure>();
    }

    private bool IsAlly(PlayerMove other)
    {
        GameManager gm = GameManager.Instance;
        return gm != null && other != player && gm.IsSameTeam(player.playerIndex, other.playerIndex);
    }

    // ほかの人（味方以外）のほうが、ずっと近いか
    private bool OtherIsCloser(Vector3 target, float myDist)
    {
        foreach (PlayerMove p in FindObjectsByType<PlayerMove>(FindObjectsSortMode.None))
        {
            if (p == player || IsAlly(p)) continue;
            if (Flat(p.transform.position - target).magnitude < myDist * 0.5f) return true;
        }
        return false;
    }

    private float NearestEnemyDistance(Vector3 pos)
    {
        float best = float.MaxValue;
        foreach (PlayerMove p in FindObjectsByType<PlayerMove>(FindObjectsSortMode.None))
        {
            if (p == player || IsAlly(p)) continue;
            best = Mathf.Min(best, Flat(p.transform.position - pos).magnitude);
        }
        return best;
    }

    private static bool IsNearBomb(Vector3 pos, float radius)
    {
        foreach (Bomb b in FindObjectsByType<Bomb>(FindObjectsSortMode.None))
            if (Flat(b.transform.position - pos).magnitude < radius) return true;
        return false;
    }

    // 道の長さ（道がなければ float.MaxValue）
    private float PathLength(Vector3 from, Vector3 to)
    {
        NavMeshPath p = new NavMeshPath();
        if (!NavMesh.CalculatePath(CpuNavMesh.Snap(from), CpuNavMesh.Snap(to), filter, p) || p.status == NavMeshPathStatus.PathInvalid)
            return float.MaxValue;
        float len = 0f;
        for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
        return len;
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    // ---------------------------------------------------------------- 頭の上の「CPU」

    private void MakeLabel()
    {
        if (label == null)
        {
            GameObject go = new GameObject("CpuLabel");
            // TextMeshPro を付けると Transform が RectTransform に入れかわるので、付けてから覚える
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            label = tmp.transform;
            label.SetParent(transform, false);
            if (labelFont != null) tmp.font = labelFont;
            tmp.text = labelText;
            tmp.fontSize = labelSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(3f, 1f);
            tmp.color = Color.Lerp(MatchSetup.ColorOf(player.playerIndex), Color.white, 0.35f);
            tmp.outlineWidth = 0.3f;
            tmp.outlineColor = new Color32(0, 0, 0, 255);
        }
        label.gameObject.SetActive(true);
    }
}
