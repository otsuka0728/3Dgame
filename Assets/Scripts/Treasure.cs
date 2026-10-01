using UnityEngine;

public class Treasure : MonoBehaviour
{
    [Header("お宝の設定")]
    public int scoreValue = 1;   // プレイヤーに渡す得点
    public float weight = 1.0f;  // プレイヤーに渡す重さ（速度低下用）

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
                // PlayerMoveの中に作った「AddTreasure」というレシピ（関数）を呼び出して、
                // このコインのスコア(scoreValue)と重さ(weight)をプレイヤーに渡す！
                playerScript.AddTreasure(scoreValue, weight);
            }

            // スコアを渡し終わったので、このお宝自身をゲームから消去する
            Destroy(gameObject);
        }
    }
}