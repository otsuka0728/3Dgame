// 陣地：プレイヤーが入ると、持っているお宝が得点になり、スピードも元に戻る
// Trigger（isTrigger をオン）のコライダーと一緒に使う

using UnityEngine;

public class Base : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerMove playerScript = other.GetComponent<PlayerMove>();
            if (playerScript != null)
            {
                playerScript.DepositTreasure();
            }
        }
    }
}
