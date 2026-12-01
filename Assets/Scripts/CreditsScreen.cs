// 「クレジット」画面：使っている BGM・効果音・アセットの作者名とサイト名を一覧で出す
// ・一覧は Inspector の entries で書きかえられる（ここに足すと、画面にも行が増える）
// ・行の見た目は rowTemplate（シーンに置いて、かくしておく）をコピーして作る
// ※ 戻るは TitleScreen が見ている

using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CreditsScreen : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        [Tooltip("分類（音楽・効果音・3Dモデル など）。前の行と同じなら出さない")]
        public string category;
        [Tooltip("素材の名前")]
        public string title;
        [Tooltip("作者名")]
        public string author;
        [Tooltip("サイト名")]
        public string site;
    }

    public List<Entry> entries = new List<Entry>();

    [Header("見た目")]
    [Tooltip("行のひな形（子に Category・Title・Author の文字を持つ）")]
    public RectTransform rowTemplate;
    [Tooltip("行を並べる場所")]
    public RectTransform list;
    public float rowHeight = 62f;
    [Tooltip("分類が変わるときに空ける高さ")]
    public float categoryGap = 14f;

    private bool built;

    void OnEnable()
    {
        if (!built) Build();
    }

    // 一覧を作る（作り直すときは、前の行を消してから）
    public void Build()
    {
        if (rowTemplate == null || list == null) return;
        rowTemplate.gameObject.SetActive(false);
        for (int i = list.childCount - 1; i >= 0; i--)
        {
            Transform c = list.GetChild(i);
            if (c != rowTemplate) Destroy(c.gameObject);
        }

        float y = 0f;
        string lastCategory = null;
        foreach (var e in entries)
        {
            bool newCategory = e.category != lastCategory;
            if (newCategory && lastCategory != null) y -= categoryGap;
            lastCategory = e.category;

            RectTransform row = Instantiate(rowTemplate, list);
            row.gameObject.SetActive(true);
            row.name = "Row_" + e.title;
            row.anchoredPosition = new Vector2(0f, y);
            SetText(row, "Category", newCategory ? e.category : "");
            SetText(row, "Title", e.title);
            SetText(row, "Author", string.IsNullOrEmpty(e.site) ? e.author : e.author + "  /  " + e.site);
            y -= rowHeight;
        }
        built = true;
    }

    private static void SetText(RectTransform row, string child, string text)
    {
        Transform t = row.Find(child);
        if (t == null) return;
        TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
        if (tmp != null) tmp.text = text;
    }
}
