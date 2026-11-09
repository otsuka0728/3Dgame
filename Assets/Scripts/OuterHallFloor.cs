// 飾り用：ステージのまわり（宝物庫の広間）の床を、画面の端まで敷きつめる
// 床タイルを何百枚も置くとシーンやファイルが重くなるので、
// シーンを開いたとき・プレイしたときに、タイルを数個のメッシュにまとめて作る（ファイルには保存しない）
// 当たり判定は付けない（見た目だけ）

using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class OuterHallFloor : MonoBehaviour
{
    [Header("床タイル")]
    [Tooltip("並べる床タイル（見た目のもと）")]
    public GameObject tilePrefab;
    [Tooltip("床に使うマテリアル（空ならタイルのマテリアル）")]
    public Material material;
    [Tooltip("タイルの向きをばらばらにする（同じ模様が続かないように）")]
    public int randomSeed = 7;

    [Header("敷く範囲（ワールド座標・1マス単位）")]
    public int minZ = -9;
    public int maxZ = 14;
    [Tooltip("手前（minZ側）の横の半分の幅")]
    public float halfWidthNear = 15.6f;
    [Tooltip("奥（maxZ側）の横の半分の幅")]
    public float halfWidthFar = 26f;

    [Header("敷かない範囲（ステージの中）")]
    public Vector2Int stageMin = new Vector2Int(-8, -5);
    public Vector2Int stageMax = new Vector2Int(8, 5);

    private readonly List<GameObject> chunks = new List<GameObject>();

    void OnEnable()
    {
        Build();
    }

    void OnDisable()
    {
        Clear();
    }

    void OnValidate()
    {
        // Inspector で値を変えたら作り直す（エディタだけ）
        if (isActiveAndEnabled && !Application.isPlaying)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Build(); };
#endif
        }
    }

    public void Build()
    {
        Clear();
        if (tilePrefab == null) return;

        MeshFilter mf = tilePrefab.GetComponentInChildren<MeshFilter>();
        MeshRenderer mr = tilePrefab.GetComponentInChildren<MeshRenderer>();
        if (mf == null || mf.sharedMesh == null) return;

        Mesh tileMesh = mf.sharedMesh;
        Matrix4x4 tileLocal = tilePrefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        // このオブジェクトがどこにあっても、ワールド座標どおりに敷く
        Matrix4x4 toLocal = transform.worldToLocalMatrix;

        var all = new List<CombineInstance>();
        var rng = new System.Random(randomSeed);
        for (int iz = minZ; iz <= maxZ; iz++)
        {
            float t = Mathf.InverseLerp(minZ, maxZ, iz);
            int hw = Mathf.CeilToInt(Mathf.Lerp(halfWidthNear, halfWidthFar, t));
            for (int ix = -hw; ix <= hw; ix++)
            {
                bool insideStage = ix >= stageMin.x && ix <= stageMax.x && iz >= stageMin.y && iz <= stageMax.y;
                if (insideStage) continue;

                var ci = new CombineInstance();
                ci.mesh = tileMesh;
                ci.subMeshIndex = 0;
                ci.transform = toLocal
                    * Matrix4x4.TRS(new Vector3(ix, -0.002f, iz), Quaternion.Euler(0f, 90f * rng.Next(4), 0f), Vector3.one)
                    * tileLocal;
                all.Add(ci);
            }
        }

        // 1つのメッシュの頂点が多くなりすぎないように、いくつかに分ける
        int perChunk = Mathf.Max(1, 60000 / Mathf.Max(1, tileMesh.vertexCount));
        Material mat = material != null ? material : (mr != null ? mr.sharedMaterial : null);
        for (int start = 0; start < all.Count; start += perChunk)
        {
            int count = Mathf.Min(perChunk, all.Count - start);
            var mesh = new Mesh { name = "OuterHallFloor_" + chunks.Count, hideFlags = HideFlags.DontSave };
            mesh.CombineMeshes(all.GetRange(start, count).ToArray(), true, true);
            mesh.RecalculateBounds();

            var go = new GameObject("FloorChunk_" + chunks.Count);
            go.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            chunks.Add(go);
        }
    }

    private void Clear()
    {
        foreach (var go in chunks)
        {
            if (go == null) continue;
            var m = go.GetComponent<MeshFilter>() != null ? go.GetComponent<MeshFilter>().sharedMesh : null;
            if (Application.isPlaying) { Destroy(m); Destroy(go); }
            else { DestroyImmediate(m); DestroyImmediate(go); }
        }
        chunks.Clear();

        // 前に作ったものが残っていたら消す
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i);
            if (!c.name.StartsWith("FloorChunk_")) continue;
            if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject);
        }
    }
}
