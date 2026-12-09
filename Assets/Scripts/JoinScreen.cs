// 参加確認画面：「スタート」のあとに出る
// ① はじめに「あそぶ人数（1人・2人・4人）」と「CPU の数」を選ぶ（合わせて4人まで）→「参加をうけつける」
// ② 人の枠だけ「ボタンを押して参加」が出る。押した人から順番に 1P・2P… の枠に入る
//    ・コントローラー：何台でも。右ボタン（戻る）と OPTIONS 以外のボタンで参加
//    ・キーボード：2人で分けられる。WASD 組（W A S D Q E）と 矢印キー組（↑↓←→）
//      （キーボードの人が1人だけなら、試合では WASD と矢印キーのどちらでも動ける）
// ③ 人の枠が全部うまったら 3・2・1・スタート！
//    全員そろわなくても、参加した人が「スタート」（OPTIONS・スペース・Enter）を押せば、あいている枠を CPU にして始める
// ・CPU の枠は「CPU」と出るだけ（CPU の中身はこのあと作る）
// ・戻る（Esc・右ボタン）：② なら ① へ、① ならタイトルへ（タイトルへ戻すのは TitleScreen）

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class JoinScreen : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        [Tooltip("カード全体（準備OKになったら、ぽよんとさせる）")]
        public RectTransform root;
        [Tooltip("上の帯（プレイヤーの色にする）")]
        public Image band;
        [Tooltip("「1P」など")]
        public TextMeshProUGUI titleText;
        [Tooltip("使う機器の名前（キーボード（WASD）・コントローラー・CPU）")]
        public TextMeshProUGUI deviceText;
        [Tooltip("「ボタンを押して参加」「準備OK！」など")]
        public TextMeshProUGUI statusText;
        [Tooltip("準備OKのときだけ出す物（チェックの印など）")]
        public GameObject readyMark;

        [NonSerialized] public float pop = 999f;
    }

    // 枠の中身
    private class SlotState
    {
        public bool cpu;      // はじめから CPU の枠
        public bool joined;   // 人が参加した
        public MatchSetup.Control control;
        public int gamepadId = -1;
    }

    private enum Phase { Setup, Join }

    [Header("① 人数を選ぶ")]
    public ChoiceSelector humanSelector;
    public ChoiceSelector cpuSelector;
    [Tooltip("「ルール」個人戦／チーム戦（合わせて4人のときだけ選べる）")]
    public ChoiceSelector modeSelector;
    [Tooltip("「参加をうけつける」ボタン")]
    public Button acceptButton;
    [Tooltip("① のときだけ出す物（説明など）")]
    public GameObject setupOnly;

    [Header("② 参加のカード（0 = 1P … 3 = 4P）")]
    public Card[] cards = new Card[MatchSetup.MaxPlayers];
    [Tooltip("カードの中心どうしの間")]
    public float cardSpacing = 430f;
    public float cardY = -60f;
    [Tooltip("チーム戦のとき、左右のチームのカードの間に足すすきま")]
    public float teamGap = 60f;

    [Header("下の説明")]
    public TextMeshProUGUI hintText;
    [TextArea] public string setupHint = "↑↓ で えらぶ ／ ←→ で 人数を変える ／ 決定で 参加をうけつける";
    [TextArea] public string joinHint = "参加：コントローラーのボタン ／ キーボード WASD組（W A S D）・矢印キー組（↑↓←→）\n全員そろわなくても始める：OPTIONS・スペース・Enter（あいた枠は CPU）　　もどる：Esc・右ボタン";

    [Header("文字")]
    public string waitingMessage = "ボタンを押して参加";
    public string readyMessage = "準備OK！";
    public string cpuMessage = "CPU";
    public string previewMessage = "人の枠";
    public Color waitingColor = Color.white;
    public Color readyColor = new Color(1f, 0.85f, 0.25f);
    public Color cpuColor = new Color(0.75f, 0.85f, 1f);

    [Header("カウント")]
    public TextMeshProUGUI countdownText;
    public int countdownFrom = 3;
    public string goMessage = "スタート！";
    [Tooltip("スタートしたときに読み込むシーンの名前")]
    public string gameSceneName = "3DGameMainScene";

    [Tooltip("② になってから、参加を受け付けるまでの秒数（「参加をうけつける」を押したボタンで参加しないように）")]
    public float acceptDelay = 0.3f;

    // カウントの最後（「スタート！」のあと）は戻れない
    public bool CanGoBack { get; private set; } = true;

    // 開いたときに選ぶもの（① のときは人数の行）
    public Selectable DefaultSelectable { get { return phase == Phase.Setup ? (Selectable)humanSelector : null; } }

    private Phase phase;
    private readonly List<SlotState> slots = new List<SlotState>();
    private float timer;
    private Coroutine countdown;
    private bool earlyStart;  // 全員そろう前に始めた（あいている枠は CPU になる）
    private bool listenersAdded;

    // キーボードの組ごとの参加キー
    private static readonly Key[] WasdKeys = { Key.W, Key.A, Key.S, Key.D, Key.Q, Key.E };
    private static readonly Key[] ArrowKeys = { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow };

    private int HumanCount { get { return GameSettings.HumanCount; } }
    private int CpuCount { get { return GameSettings.CpuCount; } }
    private int TotalCount { get { return Mathf.Clamp(HumanCount + CpuCount, 1, MatchSetup.MaxPlayers); } }
    // チーム戦にするか（合わせて4人で、チーム戦を選んでいるとき）
    private bool TeamMode { get { return TotalCount == MatchSetup.MaxPlayers && GameSettings.TeamBattle; } }

    // チーム戦のときのカードの並び（左チーム 1P・3P｜右チーム 2P・4P）
    private static readonly int[] TeamColumn = { 0, 2, 1, 3 };

    void Awake()
    {
        AddListeners();
    }

    private void AddListeners()
    {
        if (listenersAdded) return;
        listenersAdded = true;
        if (humanSelector != null) humanSelector.onChanged.AddListener(i =>
        {
            GameSettings.HumanCount = GameSettings.HumanCounts[Mathf.Clamp(i, 0, GameSettings.HumanCounts.Length - 1)];
            GameSettings.CpuCount = Mathf.Min(GameSettings.CpuCount, MatchSetup.MaxPlayers - GameSettings.HumanCount);
            // 1人のときは、残りを CPU にして遊べるように（CPU が0人なら、残り全部を CPU にする）
            if (GameSettings.HumanCount == 1 && GameSettings.CpuCount == 0) GameSettings.CpuCount = MatchSetup.MaxPlayers - 1;
            SetupSelectors();
            BuildSlots();
        });
        if (cpuSelector != null) cpuSelector.onChanged.AddListener(i =>
        {
            GameSettings.CpuCount = i;
            SetupSelectors();
            BuildSlots();
        });
        if (modeSelector != null) modeSelector.onChanged.AddListener(i =>
        {
            if (TotalCount == MatchSetup.MaxPlayers) GameSettings.TeamBattle = i == 1;
            BuildSlots();
        });
        if (acceptButton != null) acceptButton.onClick.AddListener(StartJoin);
    }

    void OnEnable()
    {
        AddListeners();
        CanGoBack = true;
        if (countdownText != null) countdownText.gameObject.SetActive(false);
        SetPhase(Phase.Setup);
    }

    void OnDisable()
    {
        if (countdown != null) { StopCoroutine(countdown); countdown = null; }
    }

    // ---------------------------------------------------------------- ① 人数を選ぶ

    private void SetupSelectors()
    {
        if (humanSelector != null)
        {
            string[] h = new string[GameSettings.HumanCounts.Length];
            for (int i = 0; i < h.Length; i++) h[i] = GameSettings.HumanCounts[i] + "人";
            humanSelector.options = h;
            humanSelector.wrap = false;
            humanSelector.SetIndex(Array.IndexOf(GameSettings.HumanCounts, HumanCount), false);
        }
        if (cpuSelector != null)
        {
            int max = MatchSetup.MaxPlayers - HumanCount;
            string[] c = new string[max + 1];
            for (int i = 0; i <= max; i++) c[i] = i + "人";
            cpuSelector.options = c;
            cpuSelector.wrap = false;
            cpuSelector.index = -1; // 必ず表示を書きかえる
            cpuSelector.SetIndex(Mathf.Clamp(CpuCount, 0, max), false);
            cpuSelector.interactable = phase == Phase.Setup && max > 0;
        }
        if (modeSelector != null)
        {
            // 4人のときだけ「チーム戦」を選べる
            bool four = TotalCount == MatchSetup.MaxPlayers;
            modeSelector.options = four ? new[] { "個人戦", "チーム戦" } : new[] { "個人戦" };
            modeSelector.wrap = false;
            modeSelector.index = -1; // 必ず表示を書きかえる
            modeSelector.SetIndex(TeamMode ? 1 : 0, false);
            modeSelector.interactable = phase == Phase.Setup && four;
        }
    }

    // 枠を作り直す（人の枠 → CPU の枠の順）
    private void BuildSlots()
    {
        slots.Clear();
        for (int i = 0; i < TotalCount; i++) slots.Add(new SlotState { cpu = i >= HumanCount });
        for (int i = 0; i < cards.Length; i++)
        {
            Card c = cards[i];
            if (c == null || c.root == null) continue;
            bool used = i < slots.Count;
            c.root.gameObject.SetActive(used);
            c.pop = 999f;
            if (!used) continue;
            bool team = TeamMode;
            float column = team ? TeamColumn[i] : i;
            float x = (column - (slots.Count - 1) * 0.5f) * cardSpacing;
            if (team) x += column < 2 ? -teamGap * 0.5f : teamGap * 0.5f; // チームの間を少しあける
            c.root.anchoredPosition = new Vector2(x, cardY);
            if (c.band != null) c.band.color = MatchSetup.DarkColorOf(i, team);
            // カードの本体は、帯の色を暗くした色
            Transform panel = c.root.Find("Panel");
            Image panelImage = panel != null ? panel.GetComponent<Image>() : null;
            if (panelImage != null)
            {
                Color d = MatchSetup.DarkColorOf(i, team) * 0.55f;
                d.a = 0.95f;
                panelImage.color = d;
            }
            if (c.titleText != null)
                c.titleText.text = (i + 1) + "P" + (team ? "<size=40%> " + MatchSetup.TeamNames[MatchSetup.TeamOf(i)] + "</size>" : "");
        }
        RefreshCards();
    }

    // 「参加をうけつける」
    public void StartJoin()
    {
        if (phase != Phase.Setup) return;
        SetPhase(Phase.Join);
    }

    private void SetPhase(Phase p)
    {
        phase = p;
        timer = 0f;
        earlyStart = false;
        StopCountdown();
        bool setup = p == Phase.Setup;
        if (humanSelector != null) humanSelector.interactable = setup;
        if (acceptButton != null) acceptButton.interactable = setup;
        if (setupOnly != null) setupOnly.SetActive(setup);
        SetupSelectors();
        BuildSlots();
        if (hintText != null) hintText.text = setup ? setupHint : joinHint;
        TitleScreen.SelectSilently(setup ? (Selectable)(acceptButton != null ? acceptButton : (Selectable)humanSelector) : null);
    }

    // 戻る（TitleScreen から呼ぶ）。② のときは ① に戻して true。① のときは false（タイトルへ戻る）
    public bool Back()
    {
        if (phase == Phase.Join)
        {
            SetPhase(Phase.Setup);
            return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- ② 参加

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (phase == Phase.Join)
        {
            CheckDisconnected();
            if (timer >= acceptDelay && CanGoBack)
            {
                CheckJoin();
                CheckEarlyStart();
                if (countdown == null && AllHumansJoined()) countdown = StartCoroutine(Countdown());
            }
        }
        RefreshCards();
        AnimateCards();
    }

    // 参加ボタンを押した機器を、あいている人の枠に入れる
    private void CheckJoin()
    {
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (AnyPressed(k, WasdKeys)) TryJoin(MatchSetup.Control.KeyboardWASD, -1);
            if (AnyPressed(k, ArrowKeys)) TryJoin(MatchSetup.Control.KeyboardArrows, -1);
        }
        foreach (Gamepad pad in Gamepad.all)
        {
            if (JoinButtonPressed(pad)) TryJoin(MatchSetup.Control.Gamepad, pad.deviceId);
        }
    }

    private void TryJoin(MatchSetup.Control control, int padId)
    {
        if (FindSlot(control, padId) >= 0) return; // もう参加している
        for (int i = 0; i < slots.Count; i++)
        {
            SlotState s = slots[i];
            if (s.cpu || s.joined) continue;
            s.joined = true;
            s.control = control;
            s.gamepadId = padId;
            if (i < cards.Length && cards[i] != null) cards[i].pop = 0f;
            MenuSound.Join();
            Debug.Log($"{i + 1}P 準備OK！（{MatchSetup.ControlName(control)}）");
            return;
        }
    }

    private int FindSlot(MatchSetup.Control control, int padId)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            SlotState s = slots[i];
            if (!s.joined || s.control != control) continue;
            if (control != MatchSetup.Control.Gamepad || s.gamepadId == padId) return i;
        }
        return -1;
    }

    // 参加した人が「スタート」を押したら、全員そろっていなくても始める
    private void CheckEarlyStart()
    {
        if (countdown != null || JoinedCount() == 0) return;
        bool pressed = false;
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.spaceKey.wasPressedThisFrame && FindSlot(MatchSetup.Control.KeyboardWASD, -1) >= 0) pressed = true;
            if ((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && FindSlot(MatchSetup.Control.KeyboardArrows, -1) >= 0) pressed = true;
        }
        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.startButton.wasPressedThisFrame && FindSlot(MatchSetup.Control.Gamepad, pad.deviceId) >= 0) pressed = true;
        }
        if (!pressed) return;
        earlyStart = true;
        countdown = StartCoroutine(Countdown());
    }

    // コントローラーを抜いたら、その人の参加を取り消す
    private void CheckDisconnected()
    {
        foreach (SlotState s in slots)
        {
            if (!s.joined || s.control != MatchSetup.Control.Gamepad) continue;
            if (InputSystem.GetDeviceById(s.gamepadId) is Gamepad pad && pad.added) continue;
            s.joined = false;
            StopCountdown();
        }
    }

    private static bool AnyPressed(Keyboard k, Key[] keys)
    {
        foreach (Key key in keys) if (k[key].wasPressedThisFrame) return true;
        return false;
    }

    // 右ボタン（戻る）と OPTIONS（スタート）以外のボタン
    private static bool JoinButtonPressed(Gamepad pad)
    {
        ButtonControl[] buttons =
        {
            pad.buttonSouth, pad.buttonNorth, pad.buttonWest, pad.selectButton,
            pad.leftShoulder, pad.rightShoulder, pad.leftTrigger, pad.rightTrigger,
            pad.leftStickButton, pad.rightStickButton,
            pad.dpad.up, pad.dpad.down, pad.dpad.left, pad.dpad.right
        };
        foreach (ButtonControl b in buttons) if (b.wasPressedThisFrame) return true;
        return false;
    }

    private int JoinedCount()
    {
        int n = 0;
        foreach (SlotState s in slots) if (s.joined) n++;
        return n;
    }

    private bool AllHumansJoined()
    {
        bool any = false;
        foreach (SlotState s in slots)
        {
            if (s.cpu) continue;
            if (!s.joined) return false;
            any = true;
        }
        return any;
    }

    private void RefreshCards()
    {
        for (int i = 0; i < cards.Length && i < slots.Count; i++)
        {
            Card c = cards[i];
            if (c == null) continue;
            SlotState s = slots[i];
            bool showAsCpu = s.cpu || (phase == Phase.Join && earlyStart && !s.joined);
            string device;
            string status;
            Color color;
            if (showAsCpu) { device = "CPU"; status = cpuMessage; color = cpuColor; }
            else if (s.joined) { device = MatchSetup.ControlName(s.control); status = readyMessage; color = readyColor; }
            else if (phase == Phase.Setup) { device = ""; status = previewMessage; color = new Color(1f, 1f, 1f, 0.55f); }
            else
            {
                device = "";
                status = waitingMessage;
                color = waitingColor;
                color.a = Mathf.Lerp(0.35f, 1f, 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f * 1.2f)); // 点滅
            }
            if (c.deviceText != null) c.deviceText.text = device;
            if (c.statusText != null) { c.statusText.text = status; c.statusText.color = color; }
            bool mark = s.joined && !showAsCpu;
            if (c.readyMark != null && c.readyMark.activeSelf != mark) c.readyMark.SetActive(mark);
        }
    }

    // 準備OKになったカードを、ぽよんとさせる
    private void AnimateCards()
    {
        foreach (Card c in cards)
        {
            if (c == null || c.root == null) continue;
            float scale = 1f;
            if (c.pop < 0.35f)
            {
                c.pop += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(c.pop / 0.35f);
                scale = 1f + Mathf.Sin(k * Mathf.PI) * 0.12f;
            }
            c.root.localScale = Vector3.one * scale;
        }
    }

    private void StopCountdown()
    {
        earlyStart = false;
        if (countdown == null) return;
        StopCoroutine(countdown);
        countdown = null;
        CanGoBack = true;
        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    // 3・2・1・スタート！ → 枠を決めてゲームへ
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
        SaveMatchSetup();
        yield return ShowCount(goMessage, 0.6f);
        SceneManager.LoadScene(gameSceneName);
    }

    // 参加した人・CPU を MatchSetup に入れる（キーボードの人が1人だけなら、キーボード全部を使える）
    private void SaveMatchSetup()
    {
        int keyboards = 0;
        foreach (SlotState s in slots) if (s.joined && s.control != MatchSetup.Control.Gamepad) keyboards++;

        var list = new List<MatchSetup.Slot>();
        foreach (SlotState s in slots)
        {
            var info = new MatchSetup.Slot { control = MatchSetup.Control.Cpu };
            if (s.joined)
            {
                info.control = s.control;
                info.gamepadId = s.gamepadId;
                if (keyboards == 1 && s.control != MatchSetup.Control.Gamepad) info.control = MatchSetup.Control.KeyboardAll;
            }
            list.Add(info);
        }
        MatchSetup.Set(list, TeamMode);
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
