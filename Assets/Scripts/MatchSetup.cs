// この試合に「だれが・何で」参加するかを覚えておく（タイトルの参加確認画面 → ゲーム本編へ渡す）
// ・枠は 0=1P、1=2P、2=3P、3=4P。枠の数がこの試合の人数（1〜4人）
// ・人の枠は、使う入力機器（キーボードのWASD組・矢印キー組・コントローラー）を持つ
// ・CPU の枠は、今は動かない（CPU の中身はこのあと作る）
// ・ゲーム本編をエディターでいきなり始めたときは、今までどおり「1P キーボード・2P コントローラー」の2人
// ・4人のときだけ「チーム戦」にできる：左チーム（1P・3P）と右チーム（2P・4P）。陣地が同じ側どうし

using System.Collections.Generic;
using UnityEngine;

public static class MatchSetup
{
    public enum Control
    {
        Cpu,            // CPU（今は動かない）
        KeyboardAll,    // キーボード全部（WASD と 矢印キーのどちらでも動ける。キーボードの人が1人だけのとき）
        KeyboardWASD,   // キーボードの左側（WASD）
        KeyboardArrows, // キーボードの右側（矢印キー）
        Gamepad         // コントローラー
    }

    public class Slot
    {
        public Control control;
        [Tooltip("コントローラーのとき、どのコントローラーか（InputDevice.deviceId。-1 = あいているものを自動で使う）")]
        public int gamepadId = -1;

        public bool IsCpu { get { return control == Control.Cpu; } }
    }

    public const int MaxPlayers = 4;

    // プレイヤーの色（1P青・2P赤・3P黄・4P緑）
    public static readonly Color[] PlayerColors =
    {
        new Color(0.28f, 0.56f, 1f),
        new Color(1f, 0.33f, 0.30f),
        new Color(1f, 0.80f, 0.18f),
        new Color(0.30f, 0.80f, 0.35f),
    };

    // 濃い色（バッジ・帯など）
    public static readonly Color[] PlayerDarkColors =
    {
        new Color(0.16f, 0.40f, 0.92f),
        new Color(0.88f, 0.18f, 0.16f),
        new Color(0.90f, 0.62f, 0.05f),
        new Color(0.15f, 0.62f, 0.22f),
    };

    // ---- チーム戦
    public const int TeamCount = 2;
    public static readonly string[] TeamNames = { "左チーム", "右チーム" };

    // チームの色（左＝青、右＝赤）
    public static readonly Color[] TeamColors =
    {
        new Color(0.28f, 0.56f, 1f),
        new Color(1f, 0.33f, 0.30f),
    };

    // チーム戦のときのプレイヤーの色（1P 青・3P 水色／2P 赤・4P ピンク）
    public static readonly Color[] TeamPlayerColors =
    {
        new Color(0.28f, 0.56f, 1f),
        new Color(1f, 0.33f, 0.30f),
        new Color(0.30f, 0.82f, 0.98f),
        new Color(1f, 0.50f, 0.68f),
    };

    public static readonly Color[] TeamPlayerDarkColors =
    {
        new Color(0.16f, 0.40f, 0.92f),
        new Color(0.88f, 0.18f, 0.16f),
        new Color(0.08f, 0.60f, 0.82f),
        new Color(0.88f, 0.26f, 0.48f),
    };

    // この試合がチーム戦か（4人のときだけ true になれる）
    public static bool TeamMode { get; private set; }

    // どちらのチームか（0 = 左チーム：1P・3P、1 = 右チーム：2P・4P）
    public static int TeamOf(int index) { return index % 2; }

    // プレイヤーの色（team = チーム戦の色にするか）
    public static Color ColorOf(int index, bool team)
    {
        Color[] a = team ? TeamPlayerColors : PlayerColors;
        return a[Mathf.Clamp(index, 0, a.Length - 1)];
    }

    public static Color DarkColorOf(int index, bool team)
    {
        Color[] a = team ? TeamPlayerDarkColors : PlayerDarkColors;
        return a[Mathf.Clamp(index, 0, a.Length - 1)];
    }

    // 今の試合の色
    public static Color ColorOf(int index) { return ColorOf(index, TeamMode); }
    public static Color DarkColorOf(int index) { return DarkColorOf(index, TeamMode); }

    private static List<Slot> slots;

    // タイトルの参加確認画面で決めたか（false ならエディターからいきなり始めた）
    public static bool Configured { get; private set; }

    public static IReadOnlyList<Slot> Slots
    {
        get
        {
            if (slots == null) SetDefault();
            return slots;
        }
    }

    public static int PlayerCount { get { return Slots.Count; } }

    public static Slot Get(int index)
    {
        return index >= 0 && index < Slots.Count ? Slots[index] : null;
    }

    // 参加確認画面から呼ぶ：この試合の枠を決める
    public static void Set(List<Slot> newSlots, bool teamMode = false)
    {
        slots = new List<Slot>(newSlots);
        TeamMode = teamMode && slots.Count == MaxPlayers;
        Configured = true;
    }

    // いきなり始めたとき：今までどおり 1P キーボード・2P コントローラー
    public static void SetDefault()
    {
        slots = new List<Slot>
        {
            new Slot { control = Control.KeyboardAll },
            new Slot { control = Control.Gamepad },
        };
        TeamMode = false;
        Configured = false;
    }

    public static string ControlName(Control c)
    {
        switch (c)
        {
            case Control.Cpu: return "CPU";
            case Control.KeyboardAll: return "キーボード";
            case Control.KeyboardWASD: return "キーボード（WASD）";
            case Control.KeyboardArrows: return "キーボード（矢印キー）";
            default: return "コントローラー";
        }
    }
}
