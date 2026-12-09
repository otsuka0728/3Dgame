// ゲーム本編：参加確認画面で決めた人数（MatchSetup）に合わせて、使う物だけを出す
// ・プレイヤー・陣地・陣地の壁・陣地の飾り・得点パネルは、シーンに4人分置いてある
//   → 使わない枠の物は、はじめにかくす（2人のときは、今までどおり対角の 1P と 2P だけ）
// ・それぞれのプレイヤーに、使う入力機器（キーボード・コントローラー・CPU）を渡す
// ・3人以上のときは、得点パネルを陣地と同じ角に並べかえる（1P 左下・2P 右上・3P 左上・4P 右下）
// ※ ほかのスクリプトが Awake/Start で陣地やプレイヤーを探す前に動くよう、いちばん先に動かす

using UnityEngine;
using TMPro;

[DefaultExecutionOrder(-500)]
public class PlayerSlotManager : MonoBehaviour
{
    [System.Serializable]
    public class SlotObjects
    {
        public PlayerMove player;
        [Tooltip("陣地（Base）")]
        public GameObject playerBase;
        [Tooltip("陣地を囲む壁")]
        public GameObject baseWalls;
        [Tooltip("陣地の飾り（宝箱・旗・明かり）")]
        public GameObject baseDecor;
        [Tooltip("画面の得点パネル")]
        public RectTransform hud;
        [Tooltip("得点パネルの「得点」の文字（CPU のときは「CPU」と出す）")]
        public TextMeshProUGUI hudLabel;
    }

    [Tooltip("0 = 1P、1 = 2P、2 = 3P、3 = 4P")]
    public SlotObjects[] slots = new SlotObjects[MatchSetup.MaxPlayers];

    [Header("得点パネルの位置（3人以上のとき。下＝画面の下の角、上＝画面の上の角）")]
    [Tooltip("それぞれの得点パネルを画面の上の角に出すか（1P 左下・2P 右上・3P 左上・4P 右下）")]
    public bool[] hudOnTop = { false, true, true, false };
    [Tooltip("画面の端からのすきま")]
    public Vector2 hudMargin = new Vector2(28f, 14f);

    public int PlayerCount { get; private set; }

    void Awake()
    {
        PlayerCount = Mathf.Clamp(MatchSetup.PlayerCount, 1, slots.Length);

        for (int i = 0; i < slots.Length; i++)
        {
            SlotObjects s = slots[i];
            bool used = i < PlayerCount;
            SetActive(s.player != null ? s.player.gameObject : null, used);
            SetActive(s.playerBase, used);
            SetActive(s.baseWalls, used);
            SetActive(s.baseDecor, used);
            SetActive(s.hud != null ? s.hud.gameObject : null, used);
            if (!used) continue;

            MatchSetup.Slot info = MatchSetup.Get(i);
            if (s.player != null && info != null)
            {
                s.player.playerIndex = i;
                s.player.inputDevice = ToDevice(info.control);
                s.player.gamepadId = info.control == MatchSetup.Control.Gamepad ? info.gamepadId : -1;
            }
            if (s.hudLabel != null) s.hudLabel.text = info != null && info.IsCpu ? "CPU" : "得点";
            if (PlayerCount >= 3) PlaceHud(s.hud, i);
        }
        Debug.Log($"この試合は {PlayerCount}人（{Describe()}）");
    }

    private static PlayerMove.InputDeviceType ToDevice(MatchSetup.Control c)
    {
        switch (c)
        {
            case MatchSetup.Control.Cpu: return PlayerMove.InputDeviceType.Cpu;
            case MatchSetup.Control.KeyboardWASD: return PlayerMove.InputDeviceType.KeyboardWASD;
            case MatchSetup.Control.KeyboardArrows: return PlayerMove.InputDeviceType.KeyboardArrows;
            case MatchSetup.Control.Gamepad: return PlayerMove.InputDeviceType.Gamepad;
            default: return PlayerMove.InputDeviceType.Keyboard;
        }
    }

    // 得点パネルを、陣地と同じ角へ動かす（左の角は左寄せ、右の角は右寄せ）
    private void PlaceHud(RectTransform hud, int index)
    {
        if (hud == null) return;
        bool right = index == 1 || index == 3;
        bool top = index < hudOnTop.Length && hudOnTop[index];
        Vector2 anchor = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
        hud.anchorMin = anchor;
        hud.anchorMax = anchor;
        hud.pivot = anchor;
        hud.anchoredPosition = new Vector2(right ? -hudMargin.x : hudMargin.x, top ? -hudMargin.y : hudMargin.y);
    }

    private static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }

    private string Describe()
    {
        string text = "";
        for (int i = 0; i < PlayerCount; i++)
        {
            MatchSetup.Slot info = MatchSetup.Get(i);
            if (i > 0) text += "・";
            text += (i + 1) + "P " + (info != null ? MatchSetup.ControlName(info.control) : "?");
        }
        return text;
    }
}
