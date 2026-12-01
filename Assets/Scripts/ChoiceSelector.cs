// 設定画面の1行：「◀ 60秒 ▶」のように、左右で値を選ぶ
// ・キーボードの←→、十字キー・スティックの左右で値を変える（上下はいつもどおり、ほかの行へ移る）
// ・決定（Enter・下ボタン）またはクリックで、次の値へ進む（ON/OFF の切りかえなど）
// ・マウスで左半分をクリックすると前の値、右半分なら次の値（バーがあるときは、押した場所の値になる）
// ・showBar を ON にすると、音量のようなバー（0〜100%）を出す
// ※ 値が変わったら onChanged が呼ばれる（SettingsScreen が保存する）

using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class ChoiceSelector : Selectable, ISubmitHandler, IPointerClickHandler
{
    [Serializable] public class IntEvent : UnityEvent<int> { }

    [Tooltip("選べる値の表示（例：60秒・90秒・120秒）")]
    public string[] options = { "OFF", "ON" };
    [Tooltip("今の値の番号")]
    public int index;
    [Tooltip("端から進むと、反対の端に戻る（ON/OFF など）。音量は戻らない")]
    public bool wrap = true;

    [Header("表示")]
    public TextMeshProUGUI valueText;
    public GameObject leftArrow;
    public GameObject rightArrow;

    [Header("バー（音量など）")]
    public bool showBar = false;
    public RectTransform barArea;
    public Image barFill;

    public IntEvent onChanged = new IntEvent();

    // 値を変える（音・保存のお知らせつき）
    public void SetIndex(int newIndex, bool notify)
    {
        if (options == null || options.Length == 0) return;
        int count = options.Length;
        if (wrap) newIndex = (newIndex % count + count) % count;
        else newIndex = Mathf.Clamp(newIndex, 0, count - 1);
        bool changed = newIndex != index;
        index = newIndex;
        Refresh();
        if (notify && changed)
        {
            MenuSound.Select();
            onChanged.Invoke(index);
        }
    }

    public void Refresh()
    {
        if (options == null || options.Length == 0) return;
        index = Mathf.Clamp(index, 0, options.Length - 1);
        if (valueText != null) valueText.text = options[index];
        if (barFill != null)
        {
            barFill.gameObject.SetActive(showBar);
            float k = options.Length > 1 ? index / (float)(options.Length - 1) : 1f;
            barFill.fillAmount = k;
        }
        if (barArea != null) barArea.gameObject.SetActive(showBar);
        // 端で止まる値のときは、行けない側の矢印をうすくする
        if (!wrap)
        {
            SetArrowAlpha(leftArrow, index > 0);
            SetArrowAlpha(rightArrow, index < options.Length - 1);
        }
    }

    private static void SetArrowAlpha(GameObject arrow, bool on)
    {
        if (arrow == null) return;
        Graphic g = arrow.GetComponent<Graphic>();
        if (g != null) { Color c = g.color; c.a = on ? 1f : 0.25f; g.color = c; }
    }

    protected override void Start()
    {
        base.Start();
        Refresh();
    }

    // 左右は値を変える。上下はほかの行へ
    public override void OnMove(AxisEventData eventData)
    {
        if (!IsInteractable()) { base.OnMove(eventData); return; }
        if (eventData.moveDir == MoveDirection.Left) { SetIndex(index - 1, true); eventData.Use(); return; }
        if (eventData.moveDir == MoveDirection.Right) { SetIndex(index + 1, true); eventData.Use(); return; }
        base.OnMove(eventData);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (!IsInteractable()) return;
        // 音量のような止まる値は、決定では変えない（左右で変える）
        if (wrap) SetIndex(index + 1, true);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!IsInteractable() || eventData.button != PointerEventData.InputButton.Left) return;

        // バーの上を押したら、その場所の値にする
        if (showBar && barArea != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(barArea, eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            Rect r = barArea.rect;
            if (local.x >= r.xMin - 20f && local.x <= r.xMax + 20f)
            {
                float k = Mathf.InverseLerp(r.xMin, r.xMax, local.x);
                SetIndex(Mathf.RoundToInt(k * (options.Length - 1)), true);
                return;
            }
        }

        // それ以外は、左半分なら前・右半分なら次
        RectTransform rt = (RectTransform)transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out Vector2 p))
        {
            float valueCenter = valueText != null ? rt.InverseTransformPoint(valueText.transform.position).x : rt.rect.center.x;
            SetIndex(index + (p.x < valueCenter ? -1 : 1), true);
        }
    }
}
