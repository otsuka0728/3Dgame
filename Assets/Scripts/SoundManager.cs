// 効果音をまとめて鳴らす
// どこからでも SoundManager.Instance.〜 で呼べる（シーンに1つ置く）
// ・ぶつかったとき / 得点が増えたとき / 所持が減ったとき / お宝・コインを拾ったとき
// ・残り時間が少なくなったら、カチカチ音（さらに少なくなったら倍速の音）

using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("効果音")]
    [Tooltip("プレイヤー同士がぶつかったとき")]
    public AudioClip bumpSound;
    [Tooltip("陣地に持ち帰って得点が増えたとき")]
    public AudioClip scoreUpSound;
    [Tooltip("ぶつかったり爆弾に当たったりして、所持が減ったとき")]
    public AudioClip scoreDownSound;
    [Tooltip("コインを拾ったとき")]
    public AudioClip coinSound;
    [Tooltip("コイン以外のお宝（宝石・王冠・宝箱）を拾ったとき")]
    public AudioClip treasureSound;

    [Header("制限時間の音")]
    [Tooltip("残り時間が少なくなったら流す音（くり返す）")]
    public AudioClip timerSound;
    [Tooltip("さらに少なくなったら流す倍速の音（くり返す）")]
    public AudioClip timerFastSound;
    [Tooltip("この秒数より少なくなったら、制限時間の音を鳴らす")]
    public float timerSoundTime = 10f;
    [Tooltip("この秒数より少なくなったら、倍速の音に切りかえる")]
    public float timerFastTime = 5f;

    [Header("音の大きさ")]
    [Range(0f, 1f)] public float bumpVolume = 0.8f;
    [Range(0f, 1f)] public float scoreUpVolume = 0.8f;
    [Range(0f, 1f)] public float scoreDownVolume = 0.8f;
    [Range(0f, 1f)] public float pickupVolume = 0.7f;
    [Range(0f, 1f)] public float timerVolume = 0.6f;

    [Tooltip("同じ音がこの秒数の間に何度も呼ばれたら、1回だけ鳴らす（2人が同時にぶつかったときなど）")]
    public float sameSoundGap = 0.1f;

    private AudioSource seSource;    // 効果音用
    private AudioSource timerSource; // 制限時間の音用（くり返し）
    private AudioClip lastClip;
    private float lastClipTime = -999f;

    void Awake()
    {
        Instance = this;

        // 見下ろしカメラから遠くても同じ大きさで聞こえるように、2Dの音にする
        seSource = gameObject.AddComponent<AudioSource>();
        seSource.playOnAwake = false;
        seSource.spatialBlend = 0f;

        timerSource = gameObject.AddComponent<AudioSource>();
        timerSource.playOnAwake = false;
        timerSource.spatialBlend = 0f;
        timerSource.loop = true;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        UpdateTimerSound();
    }

    public void PlayBump() { Play(bumpSound, bumpVolume); }
    public void PlayScoreUp() { Play(scoreUpSound, scoreUpVolume); }
    public void PlayScoreDown() { Play(scoreDownSound, scoreDownVolume); }

    // 拾ったお宝の種類で音を変える（コインだけ別の音）
    public void PlayPickup(Treasure.TreasureType type)
    {
        Play(type == Treasure.TreasureType.Coin ? coinSound : treasureSound, pickupVolume);
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        // 同じ音が同時に2回鳴らないようにする
        if (clip == lastClip && Time.unscaledTime - lastClipTime < sameSoundGap) return;
        lastClip = clip;
        lastClipTime = Time.unscaledTime;
        seSource.PlayOneShot(clip, volume);
    }

    // 残り時間を見て、制限時間の音を鳴らす・切りかえる・止める
    private void UpdateTimerSound()
    {
        GameManager gm = GameManager.Instance;
        AudioClip want = null;
        if (gm != null && gm.isGameActive && gm.timer > 0f)
        {
            if (gm.timer <= timerFastTime) want = timerFastSound != null ? timerFastSound : timerSound;
            else if (gm.timer <= timerSoundTime) want = timerSound;
        }

        if (want == null)
        {
            if (timerSource.isPlaying) timerSource.Stop();
            return;
        }

        if (timerSource.clip != want || !timerSource.isPlaying)
        {
            timerSource.clip = want;
            timerSource.volume = timerVolume;
            timerSource.Play();
        }
    }
}
