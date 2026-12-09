// ゲーム本編：参加確認画面で決めた人数（MatchSetup）に合わせて、使う物だけを出す
// ・プレイヤー・陣地・陣地の壁・陣地の飾り・得点パネルは、シーンに4人分置いてある
//   → 使わない枠の物は、はじめにかくす（2人のときは、今までどおり対角の 1P と 2P だけ）
// ・それぞれのプレイヤーに、使う入力機器（キーボード・コントローラー・CPU）を渡す
// ・3人以上のときは、得点パネルを陣地と同じ角に並べかえる（1P 左下・2P 右上・3P 左上・4P 右下）
// ・チーム戦（4人）のときは、3P・4P をチームの色（3P 水色・4P ピンク）にして、画面の上にチームの合計を出す
//   → 足元の輪・陣地の床・旗・明かり・得点パネル。四すみの得点パネルは「所持」だけにして小さくする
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
        [Tooltip("チーム戦のときに使うマテリアル（足元の輪・陣地の床。空なら変えない）")]
        public Material teamMaterial;
        [Tooltip("teamMaterial に変えるもの（足元の輪・陣地の床）")]
        public Renderer[] colorRenderers;
    }

    [Tooltip("0 = 1P、1 = 2P、2 = 3P、3 = 4P")]
    public SlotObjects[] slots = new SlotObjects[MatchSetup.MaxPlayers];

    [Header("得点パネルの位置（3人以上のとき。下＝画面の下の角、上＝画面の上の角）")]
    [Tooltip("それぞれの得点パネルを画面の上の角に出すか（1P 左下・2P 右上・3P 左上・4P 右下）")]
    public bool[] hudOnTop = { false, true, true, false };
    [Tooltip("画面の端からのすきま")]
    public Vector2 hudMargin = new Vector2(28f, 14f);

    [Header("チーム戦")]
    [Tooltip("チームの合計のパネル（0番が左チーム、1番が右チーム）。チーム戦のときだけ出す")]
    public GameObject[] teamPanels;
    [Tooltip("チーム戦のとき、四すみの得点パネルの大きさ")]
    public float teamHudScale = 0.7f;

    public int PlayerCount { get; private set; }
    public bool TeamMode { get; private set; }

    void Awake()
    {
        PlayerCount = Mathf.Clamp(MatchSetup.PlayerCount, 1, slots.Length);
        TeamMode = MatchSetup.TeamMode && PlayerCount == MatchSetup.MaxPlayers;
        if (teamPanels != null) foreach (var p in teamPanels) SetActive(p, TeamMode);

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
                // CPU の枠だけ、CPU の頭を動かす
                CpuBrain brain = s.player.GetComponent<CpuBrain>();
                if (brain != null) brain.enabled = info.IsCpu;
            }
            if (s.hudLabel != null) s.hudLabel.text = info != null && info.IsCpu ? "CPU" : "得点";
            if (PlayerCount >= 3) PlaceHud(s.hud, i);
            if (TeamMode) ApplyTeamLook(s, i);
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

    // チーム戦の見た目にする（1P・2P はもともとチームの色なので、色はそのまま）
    private void ApplyTeamLook(SlotObjects s, int index)
    {
        Color color = MatchSetup.ColorOf(index, true);
        Color dark = MatchSetup.DarkColorOf(index, true);

        // 足元の輪・陣地の床
        if (s.teamMaterial != null && s.colorRenderers != null)
            foreach (var r in s.colorRenderers) if (r != null) r.sharedMaterial = s.teamMaterial;

        // 陣地の旗は味方（同じ側の 1P・2P）と同じ色の旗にする。明かりはチームの色
        SlotObjects mate = index >= 2 ? slots[index - 2] : null;
        if (s.baseDecor != null)
        {
            if (mate != null && mate.baseDecor != null)
            {
                foreach (var mf in s.baseDecor.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf.name.StartsWith("Banner")) continue;
                    foreach (var other in mate.baseDecor.GetComponentsInChildren<MeshFilter>(true))
                        if (other.name == mf.name) { mf.sharedMesh = other.sharedMesh; break; }
                }
            }
            foreach (var light in s.baseDecor.GetComponentsInChildren<Light>(true)) light.color = Color.Lerp(color, Color.white, 0.15f);
        }

        // 四すみの得点パネル：チームの色にして、「得点」はかくして「所持」だけにする（得点は上のチームのパネルに出る）
        if (s.hud != null)
        {
            SetImageColor(s.hud.Find("Panel"), color);
            SetImageColor(s.hud.Find("Badge"), dark);
            CompactHud(s.hud);
            s.hud.localScale = Vector3.one * teamHudScale;
        }
    }

    // 得点の数字をかくして、パネルを短くする（得点より外側にある物を、そのぶん内側へ寄せる）
    private static void CompactHud(RectTransform hud)
    {
        RectTransform score = null, label = null, carry = null;
        foreach (Transform c in hud)
        {
            // 名前は「ScoreText」「ScoreText2」など
            if (c.name.StartsWith("ScoreText")) score = c as RectTransform;
            else if (c.name.StartsWith("ScoreLabel")) label = c as RectTransform;
            else if (c.name.StartsWith("Carry")) carry = c as RectTransform;
        }
        if (score == null || carry == null) return;
        float sx = score.anchoredPosition.x;
        float gap = Mathf.Abs(carry.anchoredPosition.x - sx);
        score.gameObject.SetActive(false);
        if (label != null) label.gameObject.SetActive(false);
        foreach (Transform c in hud)
        {
            RectTransform rt = c as RectTransform;
            if (rt == null || rt.anchorMin != rt.anchorMax) continue; // 広がる物（影・パネル）はそのまま
            if (rt.anchoredPosition.x > sx) rt.anchoredPosition -= new Vector2(gap, 0f);
        }
        hud.sizeDelta -= new Vector2(gap, 0f);
    }

    private static void SetImageColor(Transform t, Color c)
    {
        UnityEngine.UI.Image img = t != null ? t.GetComponent<UnityEngine.UI.Image>() : null;
        if (img != null) img.color = c;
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
