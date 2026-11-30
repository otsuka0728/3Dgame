// ギミック「泥沼床」の1か所ぶん
// ・だ円の形の沼。プレイヤーがこの中にいるかどうかは Contains() で調べる（当たり判定は使わない）
//   → 壁ではないので通れる。お宝の湧き・爆弾の動きのじゃまもしない
// ・遅くする・しぶき・沈む見た目は、プレイヤー側の MudWalker がやる
// ・ステージの配置のプレハブ（Assets/Prefabs/StageLayouts/）の中に、点対称になるように置いてある

using System.Collections.Generic;
using UnityEngine;

public class MudPatch : MonoBehaviour
{
    [Tooltip("沼の大きさ（だ円の横・縦の長さ）。見た目もこの大きさに合わせる")]
    public Vector2 size = new Vector2(2f, 1.6f);
    [Tooltip("見た目（Surface）を size に合わせて自動で大きさを変える")]
    public Transform surface;

    // 今ステージにある泥沼（MudWalker が見る）
    public static readonly List<MudPatch> All = new List<MudPatch>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetList() { All.Clear(); }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void OnValidate() { FitSurface(); }
    void Awake() { FitSurface(); }

    private void FitSurface()
    {
        if (surface != null) surface.localScale = new Vector3(size.x, 1f, size.y);
    }

    // この場所が沼の中か（高さは見ない）
    public bool Contains(Vector3 worldPos)
    {
        Vector3 p = transform.InverseTransformPoint(worldPos);
        float a = size.x * 0.5f, b = size.y * 0.5f;
        if (a <= 0f || b <= 0f) return false;
        return (p.x * p.x) / (a * a) + (p.z * p.z) / (b * b) <= 1f;
    }

    // どこかの沼の中か
    public static bool IsInAnyMud(Vector3 worldPos)
    {
        for (int i = 0; i < All.Count; i++) if (All[i] != null && All[i].Contains(worldPos)) return true;
        return false;
    }

    // シーン画面で、沼の範囲を茶色の線で見せる
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.55f, 0.35f, 0.15f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Vector3 prev = Vector3.zero;
        for (int i = 0; i <= 32; i++)
        {
            float t = i / 32f * Mathf.PI * 2f;
            Vector3 p = new Vector3(Mathf.Cos(t) * size.x * 0.5f, 0.05f, Mathf.Sin(t) * size.y * 0.5f);
            if (i > 0) Gizmos.DrawLine(prev, p);
            prev = p;
        }
    }
}
