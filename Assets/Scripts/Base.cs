// 陣地：自分の陣地に入ると、持っているお宝が得点になり、スピードも元に戻る
// Trigger（isTrigger をオン）のコライダーと一緒に使う

using UnityEngine;

public class Base : MonoBehaviour
{
    [Tooltip("だれの陣地か（0 = 1P、1 = 2P）")]
    public int ownerIndex = 0;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerMove playerScript = other.GetComponent<PlayerMove>();
            // 自分の陣地のときだけ持ち帰れる
            if (playerScript != null && playerScript.playerIndex == ownerIndex)
            {
                playerScript.DepositTreasure();
            }
        }
    }
}
