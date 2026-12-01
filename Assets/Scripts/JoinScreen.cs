// 参加確認画面：「スタート」のあとに出る。2人とも準備OKになったら3秒数えてゲーム開始
// ・1P はキーボード、2P はコントローラー（ゲーム本編の PlayerMove の設定と同じ）
//   → キーボードの人は、Esc 以外のどのキーでも参加できる
//   → コントローラーの人は、右ボタン（戻る）以外のどのボタンでも参加できる
// ・コントローラーがつながっていない人には「コントローラーをつないでね」と出す（つなぐとすぐ参加できる）
// ・戻る（Esc・コントローラーの右ボタン）でタイトルに戻る（TitleScreen が見ている）

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class JoinScreen : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        [Tooltip("このプレイヤーが使う入力機器（ゲーム本編の PlayerMove と合わせる）")]
        public PlayerMove.InputDeviceType device = PlayerMove.InputDeviceType.Keyboard;
        [Tooltip("コントローラーのとき、何番目につないだものか（0 = 1台目）")]
        public int gamepadNumber = 0;

        [Header("表示")]
        public TextMeshProUGUI statusText;
        [Tooltip("使う機器の名前（キーボード／コントローラー）")]
        public TextMeshProUGUI deviceText;
        [Tooltip("準備OKになったら、ぽよんとさせる物（カード）")]
        public RectTransform card;
        [Tooltip("準備OKのときだけ出す物（チェックの印など）")]
        public GameObject readyMark;

        [NonSerialized] public bool ready;
        [NonSerialized] public float pop = 999f;
    }

    [Header("プレイヤー（0 = 1P、1 = 2P）")]
    public Slot[] slots = new Slot[2];

    [Header("文字")]
    public string waitingMessage = "ボタンを押して参加";
    public string readyMessage = "準備OK！";
    public string noPadMessage = "コントローラーをつないでね";
    public Color waitingColor = Color.white;
    public Color readyColor = new Color(1f, 0.85f, 0.25f);
    public Color noPadColor = new Color(1f, 0.55f, 0.5f);

    [Header("カウント")]
    public TextMeshProUGUI countdownText;
    public int countdownFrom = 3;
    public string goMessage = "スタート！";
    [Tooltip("スタートしたときに読み込むシーンの名前")]
    public string gameSceneName = "3DGameMainScene";

    [Tooltip("画面が出てから、参加を受け付けるまでの秒数（「スタート」を押したボタンで参加しないように）")]
    public float acceptDelay = 0.3f;

    // カウントの最後（「スタート！」のあと）は戻れない
    public bool CanGoBack { get; private set; } = true;

    private float timer;
    private Coroutine countdown;

    void OnEnable()
    {
        timer = 0f;
        CanGoBack = true;
        foreach (var s in slots) { s.ready = false; s.pop = 999f; }
        if (countdownText != null) countdownText.gameObject.SetActive(false);
        RefreshAll();
    }

    void OnDisable()
    {
        if (countdown != null) { StopCoroutine(countdown); countdown = null; }
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime;

        // コントローラーを抜いたら、その人の準備OKを取り消す
        foreach (var s in slots)
        {
            if (s.ready && s.device == PlayerMove.InputDeviceType.Gamepad && GetPad(s) == null)
            {
                s.ready = false;
                StopCountdown();
            }
        }

        // 参加ボタンを押した人を、準備OKにする
        if (timer >= acceptDelay && CanGoBack)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot s = slots[i];
                if (s.ready || !JoinPressed(s)) continue;
                s.ready = true;
                s.pop = 0f;
                MenuSound.Join();
                Debug.Log($"{i + 1}P 準備OK！");
            }
            if (AllReady() && countdown == null) countdown = StartCoroutine(Countdown());
        }

        RefreshAll();
        AnimateCards();
    }

    // この人が、今「参加」ボタンを押したか
    //   キーボード：Esc 以外のどのキーでも
    //   コントローラー：右ボタン（戻る）以外のどのボタンでも
    private static bool JoinPressed(Slot s)
    {
        if (s.device == PlayerMove.InputDeviceType.Keyboard)
        {
            Keyboard k = Keyboard.current;
            return k != null && k.anyKey.wasPressedThisFrame && !k.escapeKey.wasPressedThisFrame;
        }
        Gamepad pad = GetPad(s);
        if (pad == null) return false;
        return pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
            || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame
            || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
            || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame
            || pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame
            || pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame
            || pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame;
    }

    private static Gamepad GetPad(Slot s)
    {
        return s.gamepadNumber >= 0 && s.gamepadNumber < Gamepad.all.Count ? Gamepad.all[s.gamepadNumber] : null;
    }

    private bool AllReady()
    {
        foreach (var s in slots) if (!s.ready) return false;
        return slots.Length > 0;
    }

    private void RefreshAll()
    {
        foreach (var s in slots)
        {
            bool needPad = s.device == PlayerMove.InputDeviceType.Gamepad;
            bool hasPad = !needPad || GetPad(s) != null;
            if (s.deviceText != null)
            {
                s.deviceText.text = needPad ? "コントローラー" : "キーボード";
            }
            if (s.statusText != null)
            {
                if (s.ready) { s.statusText.text = readyMessage; s.statusText.color = readyColor; }
                else if (!hasPad) { s.statusText.text = noPadMessage; s.statusText.color = noPadColor; }
                else
                {
                    s.statusText.text = waitingMessage;
                    Color c = waitingColor;
                    c.a = Mathf.Lerp(0.35f, 1f, 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f * 1.2f)); // 点滅
                    s.statusText.color = c;
                }
            }
            if (s.readyMark != null && s.readyMark.activeSelf != s.ready) s.readyMark.SetActive(s.ready);
        }
    }

    // 準備OKになったカードを、ぽよんとさせる
    private void AnimateCards()
    {
        foreach (var s in slots)
        {
            if (s.card == null) continue;
            float scale = 1f;
            if (s.pop < 0.35f)
            {
                s.pop += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(s.pop / 0.35f);
                scale = 1f + Mathf.Sin(k * Mathf.PI) * 0.12f;
            }
            s.card.localScale = Vector3.one * scale;
        }
    }

    private void StopCountdown()
    {
        if (countdown == null) return;
        StopCoroutine(countdown);
        countdown = null;
        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    // 3・2・1・スタート！ → ゲームへ
    private IEnumerator Countdown()
    {
        if (countdownText != null) countdownText.gameObject.SetActive(true);
        for (int n = countdownFrom; n >= 1; n--)
        {
            MenuSound.Count();
            yield return ShowCount(n.ToString(), 1f);
        }
        CanGoBack = false;
        MenuSound.Go();
        yield return ShowCount(goMessage, 0.6f);
        SceneManager.LoadScene(gameSceneName);
    }

    private IEnumerator ShowCount(string text, float seconds)
    {
        if (countdownText == null) { yield return new WaitForSecondsRealtime(seconds); yield break; }
        countdownText.text = text;
        Transform tr = countdownText.transform;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / 0.3f);
            tr.localScale = Vector3.one * (1.6f - 0.6f * k + Mathf.Sin(k * Mathf.PI) * 0.1f);
            Color c = countdownText.color;
            c.a = t > seconds - 0.2f ? (seconds - t) / 0.2f : 1f;
            countdownText.color = c;
            yield return null;
        }
        tr.localScale = Vector3.one;
    }
}
