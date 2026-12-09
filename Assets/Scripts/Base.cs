// 陣地：自分の陣地に入ると、持っているお宝が得点になり、スピードも元に戻る
// Trigger（isTrigger をオン）のコライダーと一緒に使う

using System.Collections.Generic;
using UnityEngine;

public class Base : MonoBehaviour
{
    [Tooltip("だれの陣地か（0 = 1P、1 = 2P）。陣地のおひっこし（BaseMover）で変わる")]
    public int ownerIndex = 0;

    // 今出ている陣地の一覧（おひっこしで出たり消えたりするので、使うたびにこれを見る）
    public static readonly List<Base> All = new List<Base>();

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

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
