using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("移動の設定")]
    [Tooltip("歩くスピード")]
    public float moveSpeed = 5f;
    [Tooltip("ジャンプする力")]
    public float jumpForce = 5f;

    private Rigidbody rb;
    private Vector2 moveInput;

    void Start()
    {
        // Rigidbodyコンポーネントを取得
        rb = GetComponent<Rigidbody>();
        
        // キャラクターが倒れないように回転を固定
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezeRotationY;
    }

    // Input Systemから「Move」アクションが呼ばれたときに実行される
    void OnMove(InputValue value)
    {
        // WASDキーやスティックの入力値（XとY）を受け取る
        moveInput = value.Get<Vector2>();
    }

    // Input Systemから「Jump」アクションが呼ばれたときに実行される
    void OnJump(InputValue value)
    {
        // ジャンプキーが押されたら上向きに力を加える
        if (value.isPressed)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    void FixedUpdate()
    {
        // 物理演算（移動）の処理
        Move();
    }

    void Move()
    {
        // カメラの向きに合わせて移動させる準備（後でCinemachineと連動させるための基礎）
        Vector3 moveDirection = new Vector3(moveInput.x, 0, moveInput.y);

        // 現在のY軸の速度（落下など）は維持しつつ、XとZの速度を更新する
        Vector3 newVelocity = moveDirection * moveSpeed;
        newVelocity.y = rb.linearVelocity.y; // 重力による落下スピードをそのままにする

        rb.linearVelocity = newVelocity;
    }
}
