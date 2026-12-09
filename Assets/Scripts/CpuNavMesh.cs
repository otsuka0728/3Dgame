// CPU が道を探すための NavMesh（AI Navigation）を、試合の始めに作る
// ・ステージの配置は試合ごとに変わる（StageManager が Awake で出す）ので、そのあと Start で焼く
// ・焼くのは Stage の子の当たり判定（床・壁・陣地の壁・配置の障害物）。プレイヤー・お宝・陣地の Trigger は入らない
// ・動く壁は焼かずに、NavMeshObstacle（Carve）で今いる所だけ穴をあける（動きについていく）
// ・泥沼は「通れるけど、なるべく通りたくない場所」（mudArea）にする。どれだけさけるかは CPU のつよさで変わる
// ※ CPU は NavMeshAgent を使わない。道（曲がり角の点）だけ聞いて、PlayerMove への入力を出す（CpuBrain）

using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class CpuNavMesh : MonoBehaviour
{
    public static CpuNavMesh Instance { get; private set; }

    [Tooltip("焼く NavMesh（Stage に付けてある。Collect Objects = Children、Use Geometry = Physics Colliders）")]
    public NavMeshSurface surface;
    [Tooltip("泥沼のエリア番号（3〜31 のどれか。ふつうの床は 0）")]
    public int mudArea = 3;
    [Tooltip("泥沼の範囲を、見た目のだ円よりどれだけ小さくするか（だ円を四角で囲むので少し小さめに）")]
    public float mudShrink = 0.8f;

    public bool Ready { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Build();
    }

    public void Build()
    {
        if (surface == null) return;

        // 動く壁：NavMesh には焼かず、動く穴（Carve）にする
        foreach (MovingWall wall in FindObjectsByType<MovingWall>(FindObjectsSortMode.None))
        {
            NavMeshModifier mod = wall.GetComponent<NavMeshModifier>();
            if (mod == null) mod = wall.gameObject.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
            BoxCollider box = wall.GetComponentInChildren<BoxCollider>();
            if (box != null && box.GetComponent<NavMeshObstacle>() == null)
            {
                NavMeshObstacle ob = box.gameObject.AddComponent<NavMeshObstacle>();
                ob.shape = NavMeshObstacleShape.Box;
                ob.center = box.center;
                ob.size = box.size;
                ob.carving = true;
                ob.carveOnlyStationary = false;
            }
        }

        // 泥沼：通りたくない場所にする
        foreach (MudPatch mud in MudPatch.All)
        {
            if (mud == null || mud.GetComponent<NavMeshModifierVolume>() != null) continue;
            NavMeshModifierVolume v = mud.gameObject.AddComponent<NavMeshModifierVolume>();
            v.area = mudArea;
            v.center = new Vector3(0f, 0.5f, 0f);
            v.size = new Vector3(mud.size.x * mudShrink, 2f, mud.size.y * mudShrink);
        }

        surface.BuildNavMesh();
        Ready = true;
    }

    // 陣地のおひっこしで壁が出たり消えたりしたときに、作り直す（少しずつ作るので止まらない）
    public void Rebuild()
    {
        if (surface == null || surface.navMeshData == null) return;
        surface.UpdateNavMesh(surface.navMeshData);
    }

    // NavMesh の上のいちばん近い点（見つからなければ元の場所）
    public static Vector3 Snap(Vector3 p, float range = 1.5f)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(p, out hit, range, NavMesh.AllAreas)) return hit.position;
        return p;
    }
}
