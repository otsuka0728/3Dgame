// 今1位のプレイヤーの頭の上に、王冠を出す（同点のときは出さない）
// だれが1位かは GameManager.GetLeaderIndex() に聞くだけ（ここでは決めない）
// 1位が入れかわると、王冠が新しい1位の頭へ移って、ぽよんと出る

using UnityEngine;

public class LeaderCrown : MonoBehaviour
{
    [Tooltip("頭の上に出す王冠（シーンに1つ置いておく）")]
    public Transform crown;
    [Tooltip("プレイヤーの足元から、王冠までの高さ")]
    public float height = 1.35f;
    [Tooltip("1位が巨大お宝を頭に乗せているとき、王冠をこれだけ上げる")]
    public float giantExtraHeight = 0.9f;
        [Tooltip("ふわふわ上下する幅")]
    public float bobHeight = 0.06f;
    [Tooltip("1秒に回る角度")]
    public float spinSpeed = 90f;
    [Tooltip("出るときに、ぽよんとなる秒数")]
    public float popTime = 0.35f;

    private PlayerMove[] players;
    private int currentLeader = -1;
    private float popTimer = 999f;
    private Vector3 baseScale = Vector3.one;

    void Start()
    {
        players = FindObjectsByType<PlayerMove>(FindObjectsSortMode.None);
        if (crown != null)
        {
            baseScale = crown.localScale;
            crown.gameObject.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (crown == null || GameManager.Instance == null) return;

        int leader = GameManager.Instance.GetLeaderIndex();
        PlayerMove target = FindPlayer(leader);

        if (target == null)
        {
            // 同点（または 0点どうし）のときは出さない
            if (crown.gameObject.activeSelf) crown.gameObject.SetActive(false);
            currentLeader = -1;
            return;
        }

        if (leader != currentLeader)
        {
            // 1位が入れかわった
            currentLeader = leader;
            popTimer = 0f;
            crown.gameObject.SetActive(true);
        }

        // 頭の上について行く（ふわふわしながら回る）
        float bob = Mathf.Sin(Time.time * 3f) * bobHeight;
        float h = height + (target.CarriedGiant != null ? giantExtraHeight : 0f); // 巨大お宝の上に乗せる
        crown.position = target.transform.position + Vector3.up * (h + bob);
        crown.rotation = Quaternion.Euler(0f, Time.time * spinSpeed, 0f);

        // 出たときに、ぽよんと大きくなる
        if (popTimer < popTime)
        {
            popTimer += Time.deltaTime;
            float k = Mathf.Clamp01(popTimer / popTime);
            crown.localScale = baseScale * (k + Mathf.Sin(k * Mathf.PI) * 0.5f);
        }
        else
        {
            crown.localScale = baseScale;
        }
    }

    private PlayerMove FindPlayer(int index)
    {
        if (index < 0 || players == null) return null;
        foreach (var p in players) if (p != null && p.playerIndex == index) return p;
        return null;
    }
}
