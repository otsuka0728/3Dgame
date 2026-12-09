// 動く障害物の「予告」用の光（床の上に置く、光る板・円）
// ・回る棒・せり上がる壁が、動き出す前に床を光らせるのに使う
// ・マテリアルは BaseMoveGlow（URP Unlit・透明）を使う。色と透明度で点滅させる

using UnityEngine;

public static class ObstacleGlow
{
    // 光る板（Quad）を作る。size は横・縦の大きさ
    public static Renderer MakeQuad(Material material, Transform parent, Vector3 localPos, Vector2 size)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "WarnGlow";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        return Setup(go, material);
    }

    // 光る円（平たい円柱）を作る
    public static Renderer MakeDisc(Material material, Transform parent, Vector3 localPos, float radius)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "WarnGlow";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(radius * 2f, 0.004f, radius * 2f);
        return Setup(go, material);
    }

    private static Renderer Setup(GameObject go, Material material)
    {
        Renderer r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (material != null) r.material = material;
        go.SetActive(false);
        return r;
    }

    // 点滅させる（t は予告が始まってからの秒数）。強さ intensity で Bloom で光って見える
    public static void Pulse(Renderer r, Color color, float t, float intensity = 1.6f, float blinkSpeed = 3f)
    {
        if (r == null) return;
        if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
        float a = 0.35f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f * blinkSpeed);
        Color c = color * intensity;
        c.a = a;
        r.material.SetColor("_BaseColor", c);
    }

    public static void Hide(Renderer r)
    {
        if (r != null && r.gameObject.activeSelf) r.gameObject.SetActive(false);
    }
}
