// エフェクト用：出てから lifeTime 秒たったら、自分を消す（残りっぱなしで重くならないように）

using UnityEngine;

public class EffectAutoDestroy : MonoBehaviour
{
    [Tooltip("何秒で消すか")]
    public float lifeTime = 2f;

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }
}
