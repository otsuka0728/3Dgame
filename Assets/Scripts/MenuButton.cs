// メニューのボタン1つぶんの見た目と音
// ・選んでいるボタンは大きくなって、色が変わる（左に ▶ も出る）
// ・マウスを乗せると、そのボタンを選ぶ（キーボード・コントローラーと同じ動きになる）
// ・選択を動かしたら選択音、押したら決定音
// ※ 押したときに何をするかは、Button の On Click（TitleScreen などから登録）で決める
// ※ 設定画面の行（ChoiceSelector）にも付けて、同じ見た目にしている（押したときの音は ChoiceSelector が鳴らす）
//   → playPressSound を OFF にする

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Selectable))]
public class MenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, ISubmitHandler, IPointerClickHandler
{
    [Header("見た目")]
    public Image background;
    public TextMeshProUGUI label;
    [Tooltip("選んでいるときだけ出す印（▶ など）")]
    public GameObject marker;

    [Tooltip("選んでいないときの大きさ")]
    public float normalScale = 1f;
    [Tooltip("選んでいるときの大きさ")]
    public float selectedScale = 1.14f;
    public Color normalColor = new Color(0.78f, 0.62f, 0.48f);
    public Color selectedColor = new Color(1f, 0.82f, 0.3f);
    public Color normalTextColor = new Color(1f, 1f, 1f, 0.9f);
    public Color selectedTextColor = new Color(1f, 0.97f, 0.75f);
    [Tooltip("大きさが変わる速さ")]
    public float animSpeed = 14f;

    [Header("音")]
    [Tooltip("押したときに決定音を鳴らす（戻るボタンは戻る音にする）")]
    public bool isBackButton = false;
    [Tooltip("押したときに音を鳴らす（設定画面の行は OFF：値が変わったときに ChoiceSelector が鳴らす）")]
    public bool playPressSound = true;

    // スクリプトから選んだときは、選択音を鳴らさない（画面を開いたときなど）
    public static int SilentSelectFrame = -1;

    public bool IsSelected { get; private set; }

    private Selectable button; // Button でも、設定画面の ChoiceSelector でもよい
    private float scale;

    void Awake()
    {
        button = GetComponent<Selectable>();
        scale = normalScale;
        ApplyLook(true);
    }

    void OnEnable()
    {
        IsSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        ApplyLook(true);
    }

    void Update()
    {
        ApplyLook(false);
    }

    private void ApplyLook(bool instant)
    {
        float target = IsSelected ? selectedScale : normalScale;
        scale = instant ? target : Mathf.Lerp(scale, target, 1f - Mathf.Exp(-animSpeed * Time.unscaledDeltaTime));
        transform.localScale = Vector3.one * scale;
        // 今は選べない行（設定画面で使わない項目など）は、うすく見せる
        bool usable = button == null || button.interactable;
        Color bg = IsSelected ? selectedColor : normalColor;
        Color tx = IsSelected ? selectedTextColor : normalTextColor;
        if (!usable) { bg.a *= 0.4f; tx.a *= 0.4f; }
        if (background != null) background.color = bg;
        if (label != null) label.color = tx;
        if (marker != null && marker.activeSelf != IsSelected) marker.SetActive(IsSelected);
    }

    public void OnSelect(BaseEventData eventData)
    {
        IsSelected = true;
        if (Time.frameCount != SilentSelectFrame) MenuSound.Select();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        IsSelected = false;
    }

    // マウスを乗せたら、そのボタンを選ぶ
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable || EventSystem.current == null) return;
        if (EventSystem.current.currentSelectedGameObject != gameObject) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSubmit(BaseEventData eventData) { PlayPressSound(); }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) PlayPressSound();
    }

    private void PlayPressSound()
    {
        if (!button.interactable || !playPressSound) return;
        if (isBackButton) MenuSound.Back(); else MenuSound.Decide();
    }
}
