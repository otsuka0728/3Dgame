using UnityEngine;

public class SppedItem : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        //触れたのがPlayerだったら
        if (other.CompareTag("Player"))
        {
            //触れてきた相手(Player)からPlayerMoveスクリプトを探す
            PlayerMove playerScript=other.GetComponent<PlayerMove>();

            //相手がPlayerMoveを持っていたら
            if (playerScript != null)
            {
                //PlayerMoveスクリプト内にあるResetSpeedを呼ぶ
                playerScript.ResetSpeed();
            }

            //アイテムで回復したから、アイテムを消す
            Destroy(gameObject);
        }
    }
}
