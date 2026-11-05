// お宝：プレイヤーが触れると「所持」になる（陣地に持ち帰ると得点）
// 種類ごとに得点と重さがちがう。得点が高いお宝ほど重くて、スピードが大きく下がる
//   金貨 1点 / 宝石 3点 / 王冠 5点 / 宝箱 10点
// 一目でお宝と分かるように、見た目（Model）を宙に浮かせてくるくる回す

using UnityEngine;

public class Treasure : MonoBehaviour
{
    public enum TreasureType
    {
        Coin,  // 金貨
        Gem,   // 宝石
        Crown, // 王冠
        Chest  // 宝箱
    }

    [Header("お宝の設定")]
    public TreasureType type = TreasureType.Coin;
    public int scoreValue = 1;   // プレイヤーに渡す得点
    public float weight = 1.0f;  // プレイヤーに渡す重さ（速度低下用）

    [Header("見た目の動き（目立たせる）")]
    [Tooltip("回したり浮かせたりする見た目のオブジェクト")]
    public Transform model;
    [Tooltip("1秒あたりに回る角度")]
    public float spinSpeed = 90f;
    [Tooltip("上下にゆれる高さ")]
    public float bobHeight = 0.08f;
    [Tooltip("上下にゆれる速さ")]
    public float bobSpeed = 2.5f;

    private Vector3 modelStartPos;
    private float bobOffset;

    // 今ステージにあるお宝の数（湧きすぎないように TreasureSpawner が見る）
    public static int ActiveCount { get; private set; }

    // プレイを始めるたびに数を0に戻す（エディタの設定によっては前の数が残るため）
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCount()
    {
        ActiveCount = 0;
    }

    void OnEnable()
    {
        ActiveCount++;
    }

    void OnDisable()
    {
        ActiveCount--;
    }

    void Start()
    {
        if (model != null) modelStartPos = model.localPosition;
        // お宝ごとにゆれるタイミングをずらす（全部そろうと不自然なので）
        bobOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (model == null) return;

        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        model.localPosition = modelStartPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + bobOffset) * bobHeight);
    }

    // 種類の名前（ログ表示用）
    public string GetTypeName()
    {
        switch (type)
        {
            case TreasureType.Gem: return "宝石";
            case TreasureType.Crown: return "王冠";
            case TreasureType.Chest: return "宝箱";
            default: return "金貨";
        }
    }

    // 何かがこのお宝の判定（センサー）に入ってきたら呼ばれる処理
    private void OnTriggerEnter(Collider other)
    {
        // もし触れてきた相手のタグが "Player" だったら
        if (other.CompareTag("Player"))
        {
            // 触れてきた相手（other）から「PlayerMove」というノート（スクリプト）を探して取得する
            PlayerMove playerScript = other.GetComponent<PlayerMove>();

            // もし相手がちゃんと PlayerMove を持っていたら
            if (playerScript != null)
            {
                Debug.Log($"{playerScript.playerIndex + 1}P が{GetTypeName()}をゲット！（{scoreValue}点）");

                // このお宝のスコア(scoreValue)と重さ(weight)をプレイヤーに渡す！
                playerScript.AddTreasure(scoreValue, weight);
            }

            // スコアを渡し終わったので、このお宝自身をゲームから消去する
            Destroy(gameObject);
        }
    }
}
