// 「あそびかた」画面：ページ送り（左右で切りかえ）で見る
// ・左右キー／十字キー／スティックの左右、または画面の ◀ ▶ ボタン（マウス）でページを変える
// ・ページを変えたら選択音を鳴らす。いちばん端からさらに進むと、反対の端に戻る
// ・ページの中身（文字・スクショ・アイコン）はシーンの HowToScreen/Pages の下に置いてある
// ※ 戻るは TitleScreen が見ている（Esc・コントローラーの右ボタン・「もどる」ボタン）

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class HowToScreen : MonoBehaviour
{
    [Tooltip("ページ（左から順番）")]
    public GameObject[] pages;
    [Tooltip("ページの名前（上に出す）")]
    public string[] pageTitles = { "目的", "操作方法", "ギミック" };
    public TextMeshProUGUI pageTitleText;
    [Tooltip("「1 / 3」のような表示")]
    public TextMeshProUGUI pageNumberText;
    [Tooltip("今のページを表す丸（ページの数だけ）")]
    public Image[] dots;
    public Color dotOn = new Color(1f, 0.85f, 0.3f);
    public Color dotOff = new Color(1f, 1f, 1f, 0.3f);

    [Header("マウス用のボタン")]
    public Button prevButton;
    public Button nextButton;

    [Tooltip("スティックをこれ以上倒したら、ページを変える")]
    public float stickThreshold = 0.6f;

    public int Page { get; private set; }

    private bool stickHeld;

    void Awake()
    {
        if (prevButton != null) prevButton.onClick.AddListener(() => Turn(-1));
        if (nextButton != null) nextButton.onClick.AddListener(() => Turn(1));
    }

    void OnEnable()
    {
        Show(0);
        stickHeld = true; // 開いたときにスティックを倒したままでも、すぐにはめくらない
    }

    void Update()
    {
        int dir = 0;
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) dir = -1;
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) dir = 1;
        }

        float stickX = 0f;
        foreach (var pad in Gamepad.all)
        {
            if (pad.dpad.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame) dir = -1;
            if (pad.dpad.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame) dir = 1;
            if (Mathf.Abs(pad.leftStick.x.ReadValue()) > Mathf.Abs(stickX)) stickX = pad.leftStick.x.ReadValue();
        }
        // スティックは、倒したときに1回だけめくる（もどしてからまた倒すと次へ）
        if (Mathf.Abs(stickX) < stickThreshold * 0.5f) stickHeld = false;
        else if (!stickHeld && Mathf.Abs(stickX) >= stickThreshold) { stickHeld = true; dir = stickX > 0 ? 1 : -1; }

        if (dir != 0) Turn(dir);
    }

    public void Turn(int dir)
    {
        if (pages == null || pages.Length == 0) return;
        Show((Page + dir + pages.Length) % pages.Length);
        MenuSound.Select();
    }

    private void Show(int page)
    {
        Page = page;
        for (int i = 0; i < pages.Length; i++) if (pages[i] != null) pages[i].SetActive(i == page);
        if (pageTitleText != null && page < pageTitles.Length) pageTitleText.text = pageTitles[page];
        if (pageNumberText != null) pageNumberText.text = (page + 1) + " / " + pages.Length;
        if (dots != null) for (int i = 0; i < dots.Length; i++) if (dots[i] != null) dots[i].color = i == page ? dotOn : dotOff;
    }
}
