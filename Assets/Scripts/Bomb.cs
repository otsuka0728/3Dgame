using UnityEngine;

public class Bomb : MonoBehaviour
{
    //Inspecterから「減らすスコアの量」が自由に変更できる
    public int damageAmount = 5;
    private void OnTriggerEnter(Collider other)
    {
        //ぶつかった相手がPlayerだったら
        if (other.CompareTag("Player"))
        {
            PlayerMove playerScript = other.GetComponent<PlayerMove>();
            if (playerScript != null)
            {
                //PlayerMoveのDecreaseScore(スコアを減らす)を呼ぶ
                //減らす量を(damageAmount)をカッコに入れて渡す
                playerScript.DereaseScore(damageAmount);
            }

            //爆発して消える
            Destroy(gameObject);
        }
    }
}
