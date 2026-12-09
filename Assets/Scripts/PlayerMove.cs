// Unity 6.3 (6000.3) / Input System 1.19 向け
// キーボード（WASD・矢印キー）とコントローラー（左スティック）の両方で操作できる
// 操作方法は Inspector の「操作タイプ」で切り替え可能
//   StickDirection : スティック（キー）を倒した方向へ歩く（カメラ基準）
//   Tank           : 今までのラジコン操作（前後で進む・左右で向きを変える）
// 対戦（1〜4人）：使う入力機器は PlayerSlotManager が参加確認画面の結果から決める
//   キーボード全部／WASD だけ／矢印キーだけ／コントローラー（自動で割り当て）／CPU（CpuBrain が入力を出す）
// タイマー・得点・勝敗は GameManager が担当する

using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    public enum ControlType
    {
        StickDirection, // 倒した方向へ歩く
        Tank            // ラジコン操作
    }

    public enum InputDeviceType
    {
        Keyboard,       // キーボード（WASD・矢印キーのどちらでも）
        Gamepad,        // コントローラー（PS5など）
        KeyboardWASD,   // キーボードの WASD だけ（キーボードを2人で分けるとき）
        KeyboardArrows, // キーボードの矢印キーだけ（キーボードを2人で分けるとき）
        Cpu             // CPU（入力は CpuBrain が出す。動き方のルールは人と同じ）
    }

    [Header("対戦設定")]
    [Tooltip("0 = 1P、1 = 2P、2 = 3P、3 = 4P")]
    public int playerIndex = 0;
    [Tooltip("このプレイヤーが使う入力機器（ふつうは PlayerSlotManager が参加確認画面の結果から決める）")]
    public InputDeviceType inputDevice = InputDeviceType.Keyboard;
    [Tooltip("コントローラーのとき、どのコントローラーを使うか（deviceId。-1 = まだだれも使っていないものを自動で使う）")]
    public int gamepadId = -1;

    // CPU の枠か（スティックの入力の代わりに、CpuBrain の入力で動く）
    public bool IsCpu { get { return inputDevice == InputDeviceType.Cpu; } }

    // シーンにいるプレイヤー全員（コントローラーを自動で割り当てるときに、ほかの人が使っているかを見る）
    private static readonly System.Collections.Generic.List<PlayerMove> activePlayers = new System.Collections.Generic.List<PlayerMove>();

    [Header("操作設定")]
    public ControlType controlType = ControlType.StickDirection;
    [Tooltip("StickDirection用：振り向く速さ（1秒あたりの角度）")]
    public float turnSpeed = 720f;

    [Header("プレイヤー設定")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 2f; // ←Tank用：キャラクターが振り向くスピード
    public int carriedTreasure = 0; // 今持っているお宝（陣地に持ち帰ると得点になる）
    public float minSpeed = 1.5f;
    [Tooltip("所持の点数1点につき、スピードがどれだけ下がるか")]
    public float slowPerPoint = 0.2f;

    // 回復アイテムで「重さを感じなくなった」重さ（この分は遅くならない）
    private int lightPoints = 0;

    // 持っている巨大お宝（持っていなければ null）。所持の点数には giantValue が入っている
    public GiantTreasure CarriedGiant { get; private set; }
    private int giantValue = 0;

    // 泥沼などで、スピードに最後に掛ける倍率（1 = そのまま）。MudWalker が決める
    // ※ moveSpeed（所持の重さで決まるスピード）は書きかえず、動かすときに掛けるだけ
    public float SpeedMultiplier { get; set; } = 1f;

    // 遅くなる原因になっている重さ（回復アイテムで軽くなった分は入らない）
    public int HeavyPoints
    {
        get { return Mathf.Max(0, WeightPoints - Mathf.Min(lightPoints, WeightPoints)); }
    }

    // 今の重さ（ふつうのお宝は点数がそのまま重さ。巨大お宝は点数ではなく weightPoints の重さ）
    private int WeightPoints
    {
        get
        {
            int normal = carriedTreasure - giantValue;
            return normal + (CarriedGiant != null ? CarriedGiant.weightPoints : 0);
        }
    }

    [Header("ぶつかり設定")]
    [Tooltip("ほかのプレイヤーとぶつかったときに減る所持の点数")]
    public int bumpPenalty = 3;
    [Tooltip("一度ぶつかったら、この秒数は減らない（くっついたまま何度も減らないように）")]
    public float bumpCooldown = 1.0f;
    [Tooltip("この速さより弱くふれただけなら、ぶつかったことにしない")]
    public float bumpMinSpeed = 1.0f;

    private float lastBumpTime = -999f;

    [Header("押し飛ばされ（動く障害物）")]
    [Tooltip("重さ1点ごとに、押し飛ばされにくくなる量（重さ15で約半分）")]
    public float knockWeightFactor = 0.06f;
    [Tooltip("押し飛ばされた勢いが弱まる速さ（大きいほどすぐ止まる）")]
    public float knockDecel = 14f;

    // 動く障害物に押し飛ばされた勢い（入力の動きに足す）。お宝は落とさない
    private Vector3 knockVelocity;

    private Rigidbody rb;
    private Animator anim;

    // 入力まわり
    private InputAction moveAction;   // 「Move」アクション（WASD・矢印キー・左スティックがまとめて入っている）
    private InputActionAsset myActions; // このプレイヤー専用の入力設定（コピー）
    private InputAction keyAction;      // キーボードを2人で分けるときの、WASD だけ／矢印キーだけの移動
    private bool hasDevice = true;    // 入力機器がつながっているか

    // このプレイヤーが使っているコントローラー（キーボードの人は null）。ぶつかったときの振動に使う
    public Gamepad AssignedGamepad { get; private set; }
    private Vector2 moveInput;        // 今の入力（-1〜1）
    private CpuBrain cpuBrain;        // CPU のときの頭
    private float startMoveSpeed;     // 回復アイテム用：最初のスピードを覚えておく

    // ゲーム中かどうかは GameManager に聞く
    private bool IsGameActive
    {
        get { return GameManager.Instance == null || GameManager.Instance.isGameActive; }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // 子オブジェクト（キャラクター）についているAnimatorを自動で見つけて取得
        anim = GetComponentInChildren<Animator>();
        cpuBrain = GetComponent<CpuBrain>();

        SetupInput();
    }

    // 入力のしくみを作る（CPU は入力なし。キーボードを分けるときは WASD だけ／矢印キーだけの移動を作る）
    private void SetupInput()
    {
        if (IsCpu)
        {
            moveAction = null;
            hasDevice = false;
            return;
        }

        // キーボードを2人で分けるとき：WASD 組と矢印キー組で、別々の移動を作る
        if (inputDevice == InputDeviceType.KeyboardWASD || inputDevice == InputDeviceType.KeyboardArrows)
        {
            bool wasd = inputDevice == InputDeviceType.KeyboardWASD;
            keyAction = new InputAction(wasd ? "MoveWASD" : "MoveArrows", InputActionType.Value);
            keyAction.AddCompositeBinding("2DVector")
                .With("Up", wasd ? "<Keyboard>/w" : "<Keyboard>/upArrow")
                .With("Down", wasd ? "<Keyboard>/s" : "<Keyboard>/downArrow")
                .With("Left", wasd ? "<Keyboard>/a" : "<Keyboard>/leftArrow")
                .With("Right", wasd ? "<Keyboard>/d" : "<Keyboard>/rightArrow");
            moveAction = keyAction;
            hasDevice = Keyboard.current != null;
            AssignedGamepad = null;
            return;
        }

        // ① Playerに「Player Input」コンポーネントが付いていれば、そこから「Move」を取る
        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
        {
            moveAction = playerInput.actions.FindAction("Move");
        }
        // ② 付いていなければ、プロジェクト全体の入力設定（InputSystem_Actions）を
        //    このプレイヤー専用にコピーして、使う入力機器（キーボード or コントローラー）だけに絞る
        else if (InputSystem.actions != null)
        {
            myActions = Instantiate(InputSystem.actions);
            moveAction = myActions.FindAction("Player/Move") ?? myActions.FindAction("Move");
        }

        if (moveAction == null)
        {
            Debug.LogError("「Move」アクションが見つかりません。Player Input の設定か、Project Settings > Input System Package を確認してください。");
        }
    }

    void OnEnable()
    {
        if (!activePlayers.Contains(this)) activePlayers.Add(this);
        moveAction?.Enable();
        // コントローラーを抜き差ししたときに、割り当てをやり直す
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    void OnDisable()
    {
        activePlayers.Remove(this);
        moveAction?.Disable();
        InputSystem.onDeviceChange -= OnDeviceChange;
    }

    void OnDestroy()
    {
        if (myActions != null) Destroy(myActions);
        if (keyAction != null) keyAction.Dispose();
    }

    // このプレイヤーが使う入力機器を決める（コントローラーは、まだだれも使っていないものを自動で割り当てる）
    private void AssignDevice()
    {
        if (myActions == null) return;

        InputDevice device = null;
        if (inputDevice == InputDeviceType.Keyboard)
        {
            device = Keyboard.current;
        }
        else if (inputDevice == InputDeviceType.Gamepad)
        {
            device = ChooseGamepad();
        }

        hasDevice = device != null;
        AssignedGamepad = device as Gamepad;
        if (hasDevice)
        {
            myActions.devices = new InputDevice[] { device };
            Debug.Log($"{playerIndex + 1}P の操作：{device.displayName}");
        }
        else
        {
            Debug.LogWarning($"{playerIndex + 1}P のコントローラーが見つかりません。つなぐと自動で使えるようになります。");
        }
    }

    // このプレイヤーのコントローラーを選ぶ
    //   ① 参加確認画面でボタンを押したコントローラー（gamepadId）がつながっていれば、それ
    //   ② 今使っているコントローラーがまだつながっていれば、そのまま
    //   ③ どちらもなければ、ほかの人が使っていない（予約もしていない）コントローラー
    private Gamepad ChooseGamepad()
    {
        if (gamepadId >= 0)
        {
            Gamepad mine = InputSystem.GetDeviceById(gamepadId) as Gamepad;
            if (mine != null && mine.added) return mine;
        }
        if (AssignedGamepad != null && AssignedGamepad.added && !UsedByOther(AssignedGamepad)) return AssignedGamepad;
        foreach (Gamepad pad in Gamepad.all)
        {
            if (!UsedByOther(pad)) return pad;
        }
        return null;
    }

    private bool UsedByOther(Gamepad pad)
    {
        foreach (PlayerMove p in activePlayers)
        {
            if (p == this || p == null || p.inputDevice != InputDeviceType.Gamepad) continue;
            if (p.AssignedGamepad == pad) return true;
            if (p.gamepadId >= 0 && p.gamepadId == pad.deviceId) return true;
        }
        return false;
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (change == InputDeviceChange.Added || change == InputDeviceChange.Removed)
        {
            AssignDevice();
        }
    }

    void Start()
    {
        // コントローラーの割り当ては、全員がそろってから（ほかの人が使うコントローラーと重ならないように）
        AssignDevice();
        startMoveSpeed = moveSpeed;

        //ゲーム開始時に、最初の所持数(0)を画面に表示する
        UpdateCarryUI();
    }

    void Update()
    {
        // 入力は毎フレーム Update で読む（キーボードでもスティックでも同じ書き方でOK）
        if (IsCpu)
        {
            // CPU：スティックの代わりに CpuBrain が出した入力を使う（あとは人と同じ動き方）
            moveInput = cpuBrain != null && cpuBrain.enabled ? cpuBrain.MoveInput : Vector2.zero;
            return;
        }
        moveInput = (moveAction != null && hasDevice) ? moveAction.ReadValue<Vector2>() : Vector2.zero;
    }

    void FixedUpdate()
    {
        //↓タイムアップ後は動けないようにする
        if (IsGameActive == false)
        {
            knockVelocity = Vector3.zero;
            // 横すべりしないように止める（落下だけは残す）
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            if (anim != null) anim.SetBool("isWalking", false);
            return;//←ここで処理を強制終了して引き返す命令
        }

        bool isMoving;
        if (controlType == ControlType.StickDirection)
        {
            isMoving = MoveStickDirection();
        }
        else
        {
            isMoving = MoveTank();
        }

        // 動く障害物に押し飛ばされた勢いを足して、少しずつ弱める
        if (knockVelocity.sqrMagnitude > 0.0001f)
        {
            rb.linearVelocity += knockVelocity;
            knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, knockDecel * Time.fixedDeltaTime);
        }

        // --- アニメーションの切り替え処理 ---
        if (anim != null)
        {
            anim.SetBool("isWalking", isMoving);
        }
    }

    // スティック（キー）を倒した方向へ歩く操作
    private bool MoveStickDirection()
    {
        // スティックを少し倒しただけなら小さく、全部倒したら最大（キーボードは常に最大）
        Vector2 input = Vector2.ClampMagnitude(moveInput, 1f);

        // カメラから見た「前」と「右」を求める（上下の傾きは無視）
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 forward = cam != null ? cam.forward : Vector3.forward;
        Vector3 right = cam != null ? cam.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        // 入力をカメラ基準の「進みたい方向」に変える
        Vector3 moveDir = forward * input.y + right * input.x;

        // 移動（重力による落下 = Y軸 はそのまま）
        Vector3 velocity = moveDir * moveSpeed * SpeedMultiplier;
        velocity.y = rb.linearVelocity.y;
        rb.linearVelocity = velocity;

        // 進む方向へなめらかに振り向く
        if (moveDir.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(moveDir, Vector3.up);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
            return true;
        }
        return false;
    }

    // 今までのラジコン操作（前後で進む・左右で旋回）
    private bool MoveTank()
    {
        float moveX = moveInput.x;
        float moveZ = moveInput.y;

        // --- ① キャラクターの旋回（回転）処理 ---
        Vector3 rotation = new Vector3(0f, moveX * rotationSpeed * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(rotation));

        // --- ② キャラクターの前進・後退処理 ---
        Vector3 movement = transform.forward * moveZ * moveSpeed * SpeedMultiplier;
        movement.y = rb.linearVelocity.y;
        rb.linearVelocity = movement;

        return Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveZ) > 0.01f;
    }

    // 動く障害物に押し飛ばされる（回る棒・動く壁・せり上がる壁が呼ぶ）
    // ・重い人ほど飛ばされにくい（軽い人は遠くまで飛ぶ）
    // ・お宝は落とさない（落とすのはプレイヤーどうしの体当たりだけ）
    public void Knockback(Vector3 direction, float power)
    {
        if (IsGameActive == false) return;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        float k = 1f / (1f + WeightPoints * knockWeightFactor);
        Vector3 v = direction.normalized * power * k;
        // 今の勢いより強いときだけ入れかえる（何度も足して飛びすぎないように）
        if (v.sqrMagnitude > knockVelocity.sqrMagnitude) knockVelocity = v;
    }

    public void AddTreasure(int score)
    {
        //タイムアップしたら、お宝に触れても拾えないようにする
        if (IsGameActive == false) return;

        // まだ得点にはならない。陣地に持ち帰るまで「所持」として持つ
        carriedTreasure += score;
        UpdateSpeed();

        Debug.Log($"お宝ゲット！所持:{carriedTreasure}/現在のスピード:{moveSpeed}");

        UpdateCarryUI();

        // 頭の上に「+点数」
        if (FeedbackManager.Instance != null) FeedbackManager.Instance.OnPickup(this, score);
    }

    // 巨大お宝を拾った（GiantTreasure から呼ばれる）：点数は所持に入り、重さは巨大お宝の分だけ重くなる
    public void PickUpGiant(GiantTreasure giant, int value)
    {
        if (IsGameActive == false || giant == null || CarriedGiant != null) return;
        CarriedGiant = giant;
        giantValue = value;
        AddTreasure(value);
    }

    // 巨大お宝を落とす（ぶつかられた・爆弾に当たった）。所持からその点数を引く
    private void DropGiant(Vector3 away)
    {
        if (CarriedGiant == null) return;
        GiantTreasure giant = CarriedGiant;
        carriedTreasure = Mathf.Max(0, carriedTreasure - giantValue);
        CarriedGiant = null;
        giantValue = 0;
        giant.Drop(away);
        UpdateSpeed();
    }

    // 今の重さからスピードを決める（重いほど遅い。減れば速くなる）
    private void UpdateSpeed()
    {
        // 重さが減ったら、回復アイテムで軽くなった分もそれ以上は残さない
        int weight = WeightPoints;
        if (lightPoints > weight) lightPoints = weight;

        int heavyPoints = weight - lightPoints;
        moveSpeed = Mathf.Max(minSpeed, startMoveSpeed - heavyPoints * slowPerPoint);
    }

    // 陣地に入ったときに呼ばれる：所持しているお宝を得点にして、スピードを元に戻す
    public void DepositTreasure()
    {
        if (IsGameActive == false) return;
        if (carriedTreasure <= 0) return;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(playerIndex, carriedTreasure);
        }

        // 金貨が飛び散るエフェクト
        if (FeedbackManager.Instance != null) FeedbackManager.Instance.OnDeposit(this, carriedTreasure);

        // 巨大お宝も、いっしょに得点になって消える
        if (CarriedGiant != null) CarriedGiant.Deliver();
        CarriedGiant = null;
        giantValue = 0;

        carriedTreasure = 0;
        lightPoints = 0;
        UpdateSpeed();

        UpdateCarryUI();
    }

    private void UpdateCarryUI()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateCarryUI(playerIndex, carriedTreasure);
        }
    }

    public void ResetSpeed()
    {
        //タイムアップしていたら回復できないようにする
        if (IsGameActive == false) return;

        // 今持っている分は重さを感じなくなる（ゲーム開始時のスピードに戻る）
        // このあと拾った分は、また重くなる
        lightPoints = WeightPoints;
        UpdateSpeed();

        Debug.Log("回復アイテムゲット！スピードが戻った！");
    }

    public void DereaseScore(int penalty)
    {
        //ゲーム終了後ならなにもしない
        if (IsGameActive == false) return;

        int before = carriedTreasure;

        // 巨大お宝を持っていたら、その場に落とす
        DropGiant(-transform.forward);

        //持っているお宝を減らす（持ち帰り前のお宝を落とすイメージ）
        carriedTreasure -= penalty;

        //もしマイナスになったら、0に戻してあげる
        if (carriedTreasure < 0)
        {
            carriedTreasure = 0;
        }

        // 所持が減った分、スピードも上がる
        UpdateSpeed();

        Debug.Log("爆弾に当たった！所持が" + penalty + "減った！");

        // 本当に減ったときだけ、減った音
        if (carriedTreasure < before && SoundManager.Instance != null) SoundManager.Instance.PlayScoreDown();

        UpdateCarryUI();
    }

    // ほかのプレイヤーとぶつかったら、自分の所持が bumpPenalty 点減る（2人ともそれぞれ減る）
    void OnCollisionEnter(Collision collision)
    {
        if (IsGameActive == false) return;

        PlayerMove other = collision.gameObject.GetComponent<PlayerMove>();
        if (other == null) return;

        // チーム戦の味方どうしは、押し合うだけ（お宝は落とさない・音も揺れもなし）
        if (GameManager.Instance != null && GameManager.Instance.IsSameTeam(playerIndex, other.playerIndex)) return;

        // そっとふれただけのときは数えない
        if (collision.relativeVelocity.magnitude < bumpMinSpeed) return;

        // ぶつかったばかりなら数えない
        if (Time.time - lastBumpTime < bumpCooldown) return;
        lastBumpTime = Time.time;

        // ぶつかった音（2人とも呼ぶが、SoundManager が1回だけ鳴らす）
        if (SoundManager.Instance != null) SoundManager.Instance.PlayBump();

        // 画面を少し揺らして、自分のコントローラーを振動させる（揺れは FeedbackManager が1回だけにする）
        if (FeedbackManager.Instance != null) FeedbackManager.Instance.OnBump(this);

        if (carriedTreasure <= 0 && CarriedGiant == null) return;

        // 巨大お宝を持っていたら、1個のまま落とす（相手と反対の方へ）
        DropGiant(transform.position - other.transform.position);

        int lost = Mathf.Min(bumpPenalty, carriedTreasure);
        carriedTreasure -= lost;
        UpdateSpeed();
        Debug.Log($"{playerIndex + 1}P が {other.playerIndex + 1}P とぶつかった！所持が{lost}減った（のこり{carriedTreasure}）");

        // 所持が減った音
        if (SoundManager.Instance != null) SoundManager.Instance.PlayScoreDown();

        UpdateCarryUI();
    }
}
