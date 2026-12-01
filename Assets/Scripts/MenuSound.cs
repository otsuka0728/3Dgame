// メニューの効果音（選択音・決定音・戻る音・参加音・カウント音）をまとめて鳴らす
// タイトル画面に1つ置いておく。ほかのスクリプトからは MenuSound.Select() のように呼ぶだけ
// ※ 今はゲーム用の音を仮で使っている。専用の音を用意したら、Inspector で差しかえるだけでよい

using UnityEngine;

public class MenuSound : MonoBehaviour
{
    public static MenuSound Instance { get; private set; }

    [Header("音")]
    [Tooltip("選択を動かしたとき")]
    public AudioClip selectSound;
    [Tooltip("決定したとき")]
    public AudioClip decideSound;
    [Tooltip("戻ったとき")]
    public AudioClip backSound;
    [Tooltip("参加した（準備OK）とき")]
    public AudioClip joinSound;
    [Tooltip("スタート前のカウント（3・2・1）")]
    public AudioClip countSound;
    [Tooltip("ゲーム開始！")]
    public AudioClip goSound;

    [Header("大きさ・高さ")]
    [Range(0f, 1f)] public float selectVolume = 0.35f;
    [Range(0.5f, 2f)] public float selectPitch = 1.35f;
    [Range(0f, 1f)] public float decideVolume = 0.7f;
    [Range(0f, 1f)] public float backVolume = 0.5f;
    [Range(0f, 1f)] public float joinVolume = 0.8f;
    [Range(0f, 1f)] public float countVolume = 0.6f;
    [Range(0f, 1f)] public float goVolume = 0.8f;

    private AudioSource source;      // ふつうの高さ
    private AudioSource pitchSource; // 高さを変える音（選択音）用

    void Awake()
    {
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        pitchSource = gameObject.AddComponent<AudioSource>();
        pitchSource.playOnAwake = false;
        pitchSource.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Select() { if (Instance != null) Instance.PlayPitched(Instance.selectSound, Instance.selectVolume, Instance.selectPitch); }
    public static void Decide() { if (Instance != null) Instance.Play(Instance.decideSound, Instance.decideVolume); }
    public static void Back() { if (Instance != null) Instance.Play(Instance.backSound, Instance.backVolume); }
    public static void Join() { if (Instance != null) Instance.Play(Instance.joinSound, Instance.joinVolume); }
    public static void Count() { if (Instance != null) Instance.Play(Instance.countSound, Instance.countVolume); }
    public static void Go() { if (Instance != null) Instance.Play(Instance.goSound, Instance.goVolume); }

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null) source.PlayOneShot(clip, volume * GameSettings.SeVolume);
    }

    private void PlayPitched(AudioClip clip, float volume, float pitch)
    {
        if (clip == null) return;
        pitchSource.pitch = pitch;
        pitchSource.PlayOneShot(clip, volume * GameSettings.SeVolume);
    }
}
