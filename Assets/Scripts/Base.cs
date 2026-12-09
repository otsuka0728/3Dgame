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
            // 自分の陣地のときだけ持ち帰れる（チーム戦なら、味方の陣地でもよい）
            if (playerScript == null) return;
            bool mine = GameManager.Instance != null
                ? GameManager.Instance.IsSameTeam(playerScript.playerIndex, ownerIndex)
                : playerScript.playerIndex == ownerIndex;
            if (mine)
            {
                playerScript.DepositTreasure();
            }
        }
    }
}
