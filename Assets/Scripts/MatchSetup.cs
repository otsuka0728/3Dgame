// この試合に「だれが・何で」参加するかを覚えておく（タイトルの参加確認画面 → ゲーム本編へ渡す）
// ・枠は 0=1P、1=2P、2=3P、3=4P。枠の数がこの試合の人数（1〜4人）
// ・人の枠は、使う入力機器（キーボードのWASD組・矢印キー組・コントローラー）を持つ
// ・CPU の枠は、今は動かない（CPU の中身はこのあと作る）
// ・ゲーム本編をエディターでいきなり始めたときは、今までどおり「1P キーボード・2P コントローラー」の2人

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
    public static void Set(List<Slot> newSlots)
    {
        slots = new List<Slot>(newSlots);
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
