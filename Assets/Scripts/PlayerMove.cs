using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerMove : MonoBehaviour
{
    [Header("UI設定")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI timerText;
    public GameObject resultPanel;

    [Header("プレイヤー設定")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 2f; // ←キャラクターが振り向くスピード
    public int totalScore = 0;
    public float minSpeed = 1.5f;

    [Header("ゲームシステム設定")]
    public float timer = 30.0f;
    public bool isGameActive = true;

    private Rigidbody rb;
    private Animator anim;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // 子オブジェクト（キャラクター）についているAnimatorを自動で見つけて取得
        anim = GetComponentInChildren<Animator>();

        //ゲーム開始時に、最初のスコア(0を画面に表示する
        UpdateScoreUI();
    }

    void FixedUpdate()
    {
        if(isGameActive == true)
        {
            timer -= Time.fixedDeltaTime;
            if (timer <= 0)
            {
                timer = 0;
                isGameActive = false;
                Debug.Log("タイムアップ！");

                if(resultPanel != null)
                {
                    resultPanel.SetActive(true);
                }
            }
            //表示されているタイマーを更新する
            UpdateTimerUI();
        }

        //↓タイムアップ後(スイッチがOFF)は動けないようにする
        if(isGameActive == false)
        {
            //アニメーションを歩きから待機に変更し、下の処理に生かせないようにする
            if (anim != null) anim.SetBool("isWalking", false);
            return;//←ここで処理を強制終了して引き返す命令
        }

        float moveX = 0f;
        float moveZ = 0f;

        // 入力の取得（そのまま）
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveZ -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveZ += 1f;
        }

        // --- ① キャラクターの旋回（回転）処理 ---
        // A・Dキーの入力(moveX)を元に回転量を作ります
        Vector3 rotation = new Vector3(0f, moveX * rotationSpeed * Time.fixedDeltaTime, 0f);
        Quaternion deltaRotation = Quaternion.Euler(rotation);
        // Rigidbodyを使って安全に回転させます
        rb.MoveRotation(rb.rotation * deltaRotation);

        // --- ② キャラクターの前進・後退処理 ---
        // キャラクターの「現在の正面方向(transform.forward)」に、W・Sキーの入力(moveZ)を掛け合わせます
        Vector3 movement = transform.forward * moveZ * moveSpeed;

        // 重力による落下(Y軸の動き)はそのまま維持します
        movement.y = rb.linearVelocity.y;
        rb.linearVelocity = movement;

        // --- ③ アニメーションの切り替え処理 ---
        if (anim != null)
        {
            // 回転(moveX)か移動(moveZ)のどちらかに入力があれば歩きアニメーションを再生
            bool isMoving = (moveX != 0f || moveZ != 0f);
            anim.SetBool("isWalking", isMoving);
        }
    }

    public void AddTreasure(int score,float weight)
    {
        //タイムアップしたら、お宝に触れても拾えないようにする    
        if(isGameActive == false) return;

        totalScore += score;
        moveSpeed -= weight;

        if(moveSpeed < minSpeed)
        {
            moveSpeed = minSpeed;
        }

        Debug.Log($"お宝ゲット！スコア:{totalScore}/現在のスピード:{moveSpeed}");

        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if(scoreText != null)
        {
            scoreText.text = "Score:" + totalScore.ToString();
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            // "F1"と書くと[29.5]のように小数点第一位まできれいに表示してくれる
            timerText.text="Time"+timer.ToString("F1");
        }
    }

    public void ResetSpeed()
    {
        //タイムアップしていたら回復できないようにする
        if (isGameActive == false) return;

        moveSpeed = 5f;

        Debug.Log("回復アイテムゲット！スピードが戻った！");
    }

    public void DereaseScore(int penalty)
    {
        //ゲーム終了後ならなにもしない
        if(isGameActive == false) return;

        //スコアを減らす
        totalScore -= penalty;

        //もしスコアがマイナスになったら、0に戻してあげる
        if (totalScore < 0)
        {
            totalScore = 0;
        }

        Debug.Log("爆弾に当たった！スコアが" + penalty + "減った！");

        scoreText.text="Score:"+totalScore.ToString();
    }

    public void RetryGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}