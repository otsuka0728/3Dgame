// タイトル画面のメニュー：画面（メイン・参加確認・あそびかた・設定・クレジット）の切りかえをまとめて行う
// ・メイン：「スタート」「あそびかた」「設定」「クレジット」「やめる」を縦に並べる
// ・選ぶのはコントローラー（スティック・十字キー）、キーボード（矢印キー）、マウスのどれでもよい
//   （動かす・決定は EventSystem の InputSystemUIInputModule がやる。決定＝下ボタン・Enter・クリック）
// ・戻る＝コントローラーの右ボタン・Esc（ここで見ている）
// ・「スタート」は、すぐゲームに行かずに参加確認画面（JoinScreen）を出す

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TitleScreen : MonoBehaviour
{
    public enum Screen { Main, Join, HowTo, Settings, Credits }

    [Header("画面")]
    [Tooltip("タイトルとメニューのボタン")]
    public GameObject mainScreen;
    public JoinScreen joinScreen;
    public GameObject howToScreen;
    public GameObject settingsScreen;
    public GameObject creditsScreen;

    [Header("メインのボタン")]
    public Button startButton;
    public Button howToButton;
    public Button settingsButton;
    public Button creditsButton;
    public Button quitButton;

    [Header("ほかの画面で、はじめに選ぶボタン（もどるボタンなど）")]
    public Selectable howToFirst;
    public Selectable settingsFirst;
    public Selectable creditsFirst;

    [Tooltip("画面が出てから、決定・戻るを受け付けるまでの秒数（前の画面で押したボタンで、すぐ進まないように）")]
    public float acceptDelay = 0.25f;

    public Screen Current { get; private set; } = Screen.Main;

    private Selectable lastMainSelected;
    private float screenTimer;

    void Start()
    {
        if (startButton != null) startButton.onClick.AddListener(() => Open(Screen.Join));
        if (howToButton != null) howToButton.onClick.AddListener(() => Open(Screen.HowTo));
        if (settingsButton != null) settingsButton.onClick.AddListener(() => Open(Screen.Settings));
        if (creditsButton != null) creditsButton.onClick.AddListener(() => Open(Screen.Credits));
        if (quitButton != null) quitButton.onClick.AddListener(Quit);

        lastMainSelected = startButton;
        Open(Screen.Main, false);
    }

    void Update()
    {
        screenTimer += Time.unscaledDeltaTime;

        // 戻る（Esc・コントローラーの右ボタン）
        if (screenTimer >= acceptDelay && Current != Screen.Main && BackPressed())
        {
            // 参加確認画面：「スタート！」のあとは戻れない。参加をうけつけている間は、人数を選ぶところへ戻る
            if (Current != Screen.Join || joinScreen == null || joinScreen.CanGoBack)
            {
                MenuSound.Back();
                if (Current != Screen.Join || joinScreen == null || !joinScreen.Back()) Open(Screen.Main);
            }
        }

        // マウスで何もない所をクリックして選択が外れたら、キー・コントローラーで動かしたときに選び直す
        EventSystem es = EventSystem.current;
        if (es != null && (es.currentSelectedGameObject == null || !es.currentSelectedGameObject.activeInHierarchy) && NavigatePressed())
        {
            SelectSilently(DefaultSelectable(Current));
        }

        // メインで選んでいたボタンを覚えておく（戻ったときにそこを選ぶ）
        if (Current == Screen.Main && es != null && es.currentSelectedGameObject != null)
        {
            Selectable s = es.currentSelectedGameObject.GetComponent<Selectable>();
            if (s != null) lastMainSelected = s;
        }
    }

    // 画面を切りかえる
    public void Open(Screen screen) { Open(screen, true); }

    private void Open(Screen screen, bool fromMenu)
    {
        Current = screen;
        screenTimer = 0f;
        if (mainScreen != null) mainScreen.SetActive(screen == Screen.Main);
        if (joinScreen != null) joinScreen.gameObject.SetActive(screen == Screen.Join);
        if (howToScreen != null) howToScreen.SetActive(screen == Screen.HowTo);
        if (settingsScreen != null) settingsScreen.SetActive(screen == Screen.Settings);
        if (creditsScreen != null) creditsScreen.SetActive(screen == Screen.Credits);

        SelectSilently(DefaultSelectable(screen));
    }

    private Selectable DefaultSelectable(Screen screen)
    {
        switch (screen)
        {
            case Screen.Main: return lastMainSelected != null ? lastMainSelected : startButton;
            case Screen.HowTo: return howToFirst;
            case Screen.Settings: return settingsFirst;
            case Screen.Credits: return creditsFirst;
            // 参加確認画面：人数を選んでいる間は人数の行。参加をうけつけている間は何も選ばない（だれが押したかを見る）
            case Screen.Join: return joinScreen != null ? joinScreen.DefaultSelectable : null;
            default: return null;
        }
    }

    // 選択音を鳴らさずに選ぶ
    public static void SelectSilently(Selectable s)
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;
        MenuButton.SilentSelectFrame = Time.frameCount;
        es.SetSelectedGameObject(null);
        if (s != null && s.gameObject.activeInHierarchy) es.SetSelectedGameObject(s.gameObject);
    }

    // 戻るボタン（もどるボタンをマウスで押したときなど）から呼ぶ
    public void BackToMain()
    {
        Open(Screen.Main);
    }

    public void Quit()
    {
        Debug.Log("ゲームを終了します（エディターでは何も起きません）");
#if !UNITY_EDITOR
        Application.Quit();
#endif
    }

    public static bool BackPressed()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
        foreach (var pad in Gamepad.all) if (pad.buttonEast.wasPressedThisFrame) return true;
        return false;
    }

    private static bool NavigatePressed()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                          k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)) return true;
        foreach (var pad in Gamepad.all)
        {
            if (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
                pad.leftStick.up.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) return true;
        }
        return false;
    }
}
