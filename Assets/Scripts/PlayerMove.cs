// Unity 6.3 (6000.3) / Input System 1.19 向け
// キーボード（WASD・矢印キー）とコントローラー（左スティック）の両方で操作できる
// 操作方法は Inspector の「操作タイプ」で切り替え可能
//   StickDirection : スティック（キー）を倒した方向へ歩く（カメラ基準）
//   Tank           : 今までのラジコン操作（前後で進む・左右で向きを変える）

using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class PlayerMove : MonoBehaviour
{
    public enum ControlType
    {
        StickDirection, // 倒した方向へ歩く
        Tank            // ラジコン操作
    }

    [Header("UI設定")]
    // 得点・所持の表示は GameManager が担当する
    public TextMeshProUGUI timerText;
    public GameObject resultPanel;
    public GameObject retryButton;

    [Header("操作設定")]
    public ControlType controlType = ControlType.StickDirection;
    [Tooltip("StickDirection用：振り向く速さ（1秒あたりの角度）")]
    public float turnSpeed = 720f;

    [Header("プレイヤー設定")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 2f; // ←Tank用：キャラクターが振り向くスピード
    public int carriedTreasure = 0; // 今持っているお宝（陣地に持ち帰ると得点になる）
    public float minSpeed = 1.5f;

    [Header("ゲームシステム設定")]
    public float timer = 30.0f;
    public bool isGameActive = true;

    private Rigidbody rb;
    private Animator anim;

    // 入力まわり
    private InputAction moveAction;   // 「Move」アクション（WASD・矢印キー・左スティックがまとめて入っている）
    private Vector2 moveInput;        // 今の入力（-1〜1）
    private float startMoveSpeed;     // 回復アイテム用：最初のスピードを覚えておく

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // 子オブジェクト（キャラクター）についているAnimatorを自動で見つけて取得
        anim = GetComponentInChildren<Animator>();

        // ① Playerに「Player Input」コンポーネントが付いていれば、そこから「Move」を取る
        //    （ローカル対戦で、プレイヤーごとにコントローラーを分けるときはこちらを使う）
        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
        {
            moveAction = playerInput.actions.FindAction("Move");
        }
        // ② 付いていなければ、プロジェクト全体の入力設定（InputSystem_Actions）から取る
        else if (InputSystem.actions != null)
        {
            moveAction = InputSystem.actions.FindAction("Move");
        }

        if (moveAction == null)
        {
            Debug.LogError("「Move」アクションが見つかりません。Player Input の設定か、Project Settings > Input System Package を確認してください。");
        }
    }

    void OnEnable()
    {
        moveAction?.Enable();
    }

    void Start()
    {
        startMoveSpeed = moveSpeed;

        //ゲーム開始時に、最初の所持数(0)を画面に表示する
        UpdateCarryUI();
    }

    void Update()
    {
        // 入力は毎フレーム Update で読む（キーボードでもスティックでも同じ書き方でOK）
        moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
    }

    void FixedUpdate()
    {
        if (isGameActive == true)
        {
            timer -= Time.fixedDeltaTime;
            if (timer <= 0)
            {
                timer = 0;
                isGameActive = false;
                Debug.Log("タイムアップ！");

                if (resultPanel != null)
                {
                    resultPanel.SetActive(true);
                    EventSystem.current.SetSelectedGameObject(retryButton);
                }
            }
            //表示されているタイマーを更新する
            UpdateTimerUI();
        }

        //↓タイムアップ後(スイッチがOFF)は動けないようにする
        if (isGameActive == false)
        {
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
        Vector3 velocity = moveDir * moveSpeed;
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
        Vector3 movement = transform.forward * moveZ * moveSpeed;
        movement.y = rb.linearVelocity.y;
        rb.linearVelocity = movement;

        return Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveZ) > 0.01f;
    }

    public void AddTreasure(int score, float weight)
    {
        //タイムアップしたら、お宝に触れても拾えないようにする
        if (isGameActive == false) return;

        // まだ得点にはならない。陣地に持ち帰るまで「所持」として持つ
        carriedTreasure += score;
        moveSpeed -= weight;

        if (moveSpeed < minSpeed)
        {
            moveSpeed = minSpeed;
        }

        Debug.Log($"お宝ゲット！所持:{carriedTreasure}/現在のスピード:{moveSpeed}");

        UpdateCarryUI();
    }

    // 陣地に入ったときに呼ばれる：所持しているお宝を得点にして、スピードを元に戻す
    public void DepositTreasure()
    {
        if (isGameActive == false) return;
        if (carriedTreasure <= 0) return;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(carriedTreasure);
        }

        carriedTreasure = 0;
        moveSpeed = startMoveSpeed;

        UpdateCarryUI();
    }

    private void UpdateCarryUI()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateCarryUI(carriedTreasure);
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            // "F1"と書くと[29.5]のように小数点第一位まできれいに表示してくれる
            timerText.text = "Time" + timer.ToString("F1");
        }
    }

    public void ResetSpeed()
    {
        //タイムアップしていたら回復できないようにする
        if (isGameActive == false) return;

        // 5f の直書きをやめて、ゲーム開始時のスピードに戻す
        moveSpeed = startMoveSpeed;

        Debug.Log("回復アイテムゲット！スピードが戻った！");
    }

    public void DereaseScore(int penalty)
    {
        //ゲーム終了後ならなにもしない
        if (isGameActive == false) return;

        //持っているお宝を減らす（持ち帰り前のお宝を落とすイメージ）
        carriedTreasure -= penalty;

        //もしマイナスになったら、0に戻してあげる
        if (carriedTreasure < 0)
        {
            carriedTreasure = 0;
        }

        Debug.Log("爆弾に当たった！所持が" + penalty + "減った！");

        UpdateCarryUI();
    }

    public void RetryGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
