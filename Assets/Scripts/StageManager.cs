// ステージの中の配置（壁・障害物）を、ゲーム開始時にランダムで1つ選んで出す
// ・床・外壁・陣地はシーンにそのまま置いてある。ここで出すのは「中の配置」のプレハブだけ
// ・前回と同じ配置は、続けて出さない
// ・テスト用に、Inspector で配置を固定できる
// ・開始時に「ステージ：迷路」のように名前を少しだけ画面に出す
// ※ お宝の湧きや爆弾は Start() で壁を探すので、配置は Awake() で先に出しておく

using System.Collections;
using UnityEngine;
using TMPro;

public class StageManager : MonoBehaviour
{
    [System.Serializable]
    public class Pattern
    {
        [Tooltip("画面に出す名前（例：迷路）")]
        public string displayName = "標準";
        [Tooltip("中の配置のプレハブ（ワールドの原点に置く）")]
        public GameObject prefab;
        [Tooltip("このステージの床の色（白 = もとの色のまま）")]
        public Color floorColor = Color.white;
    }

    [Header("配置のパターン")]
    public Pattern[] patterns;

    [Header("テスト用")]
    [Tooltip("ON にすると、下の番号の配置に固定する")]
    public bool fixPattern = false;
    [Tooltip("固定するときの番号（0=からくり部屋、1=迷路、2=広場、3=柱の森、4=ぐるぐる部屋、5=せり上がり迷路）")]
    public int fixedPatternIndex = 0;

    [Header("出す場所")]
    [Tooltip("配置をこの下に入れる（空なら自分の下）")]
    public Transform layoutParent;

    [Header("床の色")]
    [Tooltip("色を変える床（ステージの中の床タイルの親）")]
    public Transform floorRoot;

    [Header("ステージ名の表示")]
    public TextMeshProUGUI stageNameText;
    [Tooltip("文字の前に付ける言葉")]
    public string namePrefix = "ステージ：";
    [Tooltip("名前を出しておく秒数")]
    public float nameShowTime = 2.0f;
    [Tooltip("出るとき・消えるときの秒数")]
    public float nameFadeTime = 0.35f;

    // いま出している配置
    public int CurrentIndex { get; private set; } = -1;
    public string CurrentName
    {
        get { return (CurrentIndex >= 0 && CurrentIndex < patterns.Length) ? patterns[CurrentIndex].displayName : ""; }
    }

    // 前回選んだ配置（リトライしても覚えておく）
    private static int lastIndex = -1;

    private GameObject currentLayout;

    void Awake()
    {
        CurrentIndex = ChooseIndex();
        lastIndex = CurrentIndex;
        SpawnLayout(CurrentIndex);
    }

    void Start()
    {
        if (stageNameText != null && CurrentIndex >= 0)
        {
            StartCoroutine(ShowName());
        }
    }

    // どの配置を出すか決める
    private int ChooseIndex()
    {
        if (patterns == null || patterns.Length == 0) return -1;

        if (fixPattern)
        {
            return Mathf.Clamp(fixedPatternIndex, 0, patterns.Length - 1);
        }

        // タイトルの設定で「ステージを選ぶ」にしているときは、そのステージ
        if (!GameSettings.StageRandom)
        {
            return Mathf.Clamp(GameSettings.StageIndex, 0, patterns.Length - 1);
        }

        // 前回と同じものを、続けて出さない（パターンが1つしかないときはそれを出す）
        if (patterns.Length == 1) return 0;
        int index = Random.Range(0, patterns.Length - 1);
        if (lastIndex >= 0 && index >= lastIndex) index++;
        return index;
    }

    private void SpawnLayout(int index)
    {
        if (index < 0) return;
        Pattern p = patterns[index];
        if (p.prefab == null)
        {
            Debug.LogWarning($"ステージ「{p.displayName}」のプレハブが入っていません");
            return;
        }

        // 動く壁は Awake で今の位置を覚えるので、最初から原点に出す
        Transform parent = layoutParent != null ? layoutParent : transform;
        currentLayout = Instantiate(p.prefab, Vector3.zero, Quaternion.identity, parent);
        currentLayout.name = p.prefab.name;
        Debug.Log($"ステージ：{p.displayName}");

        RemoveItemsInsideLayout();
        ApplyFloorColor(p.floorColor);
    }

    // 床タイルの色を、ステージごとに少し変える（マテリアルは共通のまま、色だけ上書き）
    private void ApplyFloorColor(Color color)
    {
        if (floorRoot == null) return;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        foreach (var r in floorRoot.GetComponentsInChildren<Renderer>())
        {
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            r.SetPropertyBlock(block);
        }
    }

    // はじめからシーンに置いてあるお宝・アイテムが、配置の壁や障害物と重なっていたら消す
    // （配置は点対称なので、消えるときは2人の側で同じように消える。あとからスポナーが湧かせる）
    private void RemoveItemsInsideLayout()
    {
        if (currentLayout == null) return;
        Physics.SyncTransforms();

        Collider[] hits = new Collider[16];
        foreach (var t in FindObjectsByType<Treasure>(FindObjectsSortMode.None)) RemoveIfInside(t.gameObject, hits);
        foreach (var b in FindObjectsByType<Bomb>(FindObjectsSortMode.None)) RemoveIfInside(b.gameObject, hits);
        foreach (var s in FindObjectsByType<SppedItem>(FindObjectsSortMode.None)) RemoveIfInside(s.gameObject, hits);
    }

    private void RemoveIfInside(GameObject item, Collider[] hits)
    {
        Vector3 p = item.transform.position;
        int count = Physics.OverlapSphereNonAlloc(new Vector3(p.x, 0.5f, p.z), 0.5f, hits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(currentLayout.transform))
            {
                Debug.Log($"{item.name} が {CurrentName} の壁と重なっていたので消しました");
                Destroy(item);
                return;
            }
        }
    }

    // 「ステージ：迷路」を、ふわっと出して少ししたら消す
    private IEnumerator ShowName()
    {
        stageNameText.text = namePrefix + CurrentName;
        stageNameText.gameObject.SetActive(true);
        Transform tr = stageNameText.transform;
        Color baseColor = stageNameText.color;

        for (float t = 0f; t < nameFadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / nameFadeTime;
            SetAlpha(baseColor, k);
            tr.localScale = Vector3.one * (0.7f + 0.3f * k + Mathf.Sin(k * Mathf.PI) * 0.15f);
            yield return null;
        }
        SetAlpha(baseColor, 1f);
        tr.localScale = Vector3.one;

        for (float t = 0f; t < nameShowTime; t += Time.unscaledDeltaTime) yield return null;

        for (float t = 0f; t < nameFadeTime; t += Time.unscaledDeltaTime)
        {
            SetAlpha(baseColor, 1f - t / nameFadeTime);
            yield return null;
        }
        stageNameText.gameObject.SetActive(false);
        stageNameText.color = baseColor;
    }

    private void SetAlpha(Color baseColor, float a)
    {
        Color c = baseColor;
        c.a = baseColor.a * a;
        stageNameText.color = c;
    }
}
