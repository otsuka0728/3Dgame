// 効果音をまとめて鳴らす
// どこからでも SoundManager.Instance.〜 で呼べる（シーンに1つ置く）
// ・ぶつかったとき / 得点が増えたとき / 所持が減ったとき / お宝・コインを拾ったとき
// ・残り時間が少なくなったら、カチカチ音（さらに少なくなったら倍速の音）
// ・BGM：ゲームが始まったら流す。曲（約36秒）は60秒より短いので、つなぎ目なくくり返す
//   残り時間が少なくなったら、曲を少し速くして盛り上げる。時間切れでふわっと消す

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

    [Header("巨大お宝が出てきた音（空なら「お宝」の音を低くして使う）")]
    public AudioClip giantAppearSound;
    [Range(0f, 1f)] public float giantAppearVolume = 1f;
    [Range(0.3f, 2f)] public float giantAppearPitch = 0.7f;

    [Header("BGM")]
    [Tooltip("ゲーム中に流す曲（くり返し流す）")]
    public AudioClip bgm;
    [Range(0f, 1f)] public float bgmVolume = 0.45f;
    [Tooltip("この秒数より少なくなったら、曲を少し速くする（0 なら速くしない）")]
    public float bgmSpeedUpTime = 10f;
    [Tooltip("速くしたときの速さ（1 = ふつう）")]
    public float bgmFastPitch = 1.12f;
    [Tooltip("ふつうの速さから速くなるまでの秒数")]
    public float bgmSpeedUpDuration = 1.0f;
    [Tooltip("時間切れのあと、曲が消えるまでの秒数")]
    public float bgmFadeOutTime = 1.5f;

    [Tooltip("同じ音がこの秒数の間に何度も呼ばれたら、1回だけ鳴らす（2人が同時にぶつかったときなど）")]
    public float sameSoundGap = 0.1f;

    private AudioSource seSource;    // 効果音用
    private AudioSource timerSource; // 制限時間の音用（くり返し）
    private AudioSource bgmSource;   // BGM用（くり返し）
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

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f;
        bgmSource.loop = true;
        bgmSource.priority = 0; // 効果音がたくさん鳴っても、BGMは消えないように
    }

    void Start()
    {
        // ゲームが始まったら BGM を流す
        if (bgm != null)
        {
            bgmSource.clip = bgm;
            bgmSource.volume = BgmVolumeNow;
            bgmSource.pitch = 1f;
            bgmSource.Play();
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 設定の BGM 音量を掛けた、今の BGM の大きさ
    private float BgmVolumeNow { get { return bgmVolume * GameSettings.BgmVolume; } }

    void Update()
    {
        UpdateTimerSound();
        UpdateBgm();
    }

    // 残り時間に合わせて、BGM の速さと大きさを変える
    private void UpdateBgm()
    {
        if (bgmSource.clip == null) return;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.isGameActive == false)
        {
            // 時間切れ：ふわっと小さくして止める
            if (bgmSource.isPlaying)
            {
                float step = bgmFadeOutTime > 0f ? BgmVolumeNow / bgmFadeOutTime * Time.unscaledDeltaTime : BgmVolumeNow;
                bgmSource.volume = Mathf.Max(0f, bgmSource.volume - step);
                if (bgmSource.volume <= 0f) bgmSource.Stop();
            }
            return;
        }

        // 残り少ないときは、少しずつ速くする
        float targetPitch = (bgmSpeedUpTime > 0f && gm.timer <= bgmSpeedUpTime) ? bgmFastPitch : 1f;
        float speed = bgmSpeedUpDuration > 0f ? Mathf.Abs(bgmFastPitch - 1f) / bgmSpeedUpDuration : 100f;
        bgmSource.pitch = Mathf.MoveTowards(bgmSource.pitch, targetPitch, speed * Time.unscaledDeltaTime);
    }

    public void PlayBump() { Play(bumpSound, bumpVolume); }
    public void PlayScoreUp() { Play(scoreUpSound, scoreUpVolume); }
    public void PlayScoreDown() { Play(scoreDownSound, scoreDownVolume); }

    // 巨大お宝が出てきた音：お宝の音を低くして、得点増の音と重ねる（どっしり大きい感じ）
    public void PlayGiantAppear()
    {
        AudioClip clip = giantAppearSound != null ? giantAppearSound : treasureSound;
        if (clip != null)
        {
            GameObject go = new GameObject("GiantAppearSound");
            AudioSource src = go.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.pitch = giantAppearPitch;
            src.PlayOneShot(clip, giantAppearVolume * GameSettings.SeVolume);
            Destroy(go, clip.length / Mathf.Max(0.1f, giantAppearPitch) + 0.2f);
        }
        Play(scoreUpSound, scoreUpVolume);
    }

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
        seSource.PlayOneShot(clip, volume * GameSettings.SeVolume);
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
            timerSource.volume = timerVolume * GameSettings.SeVolume;
            timerSource.Play();
        }
    }
}
