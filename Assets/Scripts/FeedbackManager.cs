// 遊んだときの手ごたえ（見た目・ゆれ・振動）をまとめて出す
// ・お宝を拾ったら、頭の上に「+1」をポンと出す
// ・プレイヤー同士がぶつかったら、画面を少しだけ揺らす（Cinemachine Impulse）と、コントローラーを短く振動させる
// ・陣地に持ち帰ったら、金貨が飛び散るエフェクトを出す
// ※ 得点や所持の数はさわらない（見せるだけ）。PlayerMove から呼ばれる

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using TMPro;

public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [Header("「+1」の文字")]
    [Tooltip("ひな形（Canvas の中に置いて、かくしておく）")]
    public FloatingText popupTemplate;
    [Tooltip("頭の上の高さ")]
    public float popupHeight = 1.3f;
    [Tooltip("ふだんの色")]
    public Color popupColor = new Color(1f, 0.9f, 0.35f);
    [Tooltip("ラストのお宝2倍のときの色")]
    public Color popupDoubleColor = new Color(1f, 0.5f, 0.2f);

    [Header("画面のゆれ（ぶつかったとき）")]
    public CinemachineImpulseSource impulseSource;
    [Tooltip("ゆれの強さ（大きいと酔うので小さめに）")]
    public float shakeForce = 1f;

    [Header("コントローラーの振動（ぶつかったとき）")]
    [Range(0f, 1f)] public float rumbleLow = 0.45f;
    [Range(0f, 1f)] public float rumbleHigh = 0.75f;
    public float rumbleTime = 0.18f;

    [Header("持ち帰ったときのエフェクト")]
    public ParticleSystem coinBurstPrefab;
    [Tooltip("飛び散る金貨の数（持ち帰った点数で増える）")]
    public int minCoins = 8;
    public int maxCoins = 36;

    private float lastShakeTime = -999f;
    private readonly Dictionary<Gamepad, Coroutine> rumbling = new Dictionary<Gamepad, Coroutine>();

    void Awake()
    {
        Instance = this;
        if (popupTemplate != null) popupTemplate.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        // 振動が残ったままにならないように止める
        InputSystem.ResetHaptics();
        rumbling.Clear();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // お宝を拾ったとき：頭の上に「+点数」
    public void OnPickup(PlayerMove player, int amount)
    {
        if (popupTemplate == null || player == null || amount <= 0) return;
        bool isDouble = GameManager.Instance != null && GameManager.Instance.IsDoubleTime;
        FloatingText t = Instantiate(popupTemplate, popupTemplate.transform.parent);
        t.gameObject.SetActive(true);
        // 3人以上のときは、だれが拾ったか分かるように「3P」をその人の色で小さく出す
        string text = "+" + amount;
        bool many = GameManager.Instance != null && GameManager.Instance.playerCount >= 3;
        int idx = player.playerIndex;
        if (many && idx >= 0 && idx < MatchSetup.PlayerColors.Length)
        {
            text = "<size=55%><color=#" + ColorUtility.ToHtmlStringRGB(MatchSetup.PlayerColors[idx]) + ">" + (idx + 1) + "P</color></size>\n" + text;
        }
        t.Setup(text, isDouble ? popupDoubleColor : popupColor, player.transform, Vector3.up * popupHeight);
    }

    // ぶつかったとき：画面を少し揺らして、その人のコントローラーを振動させる
    // （2人ともから呼ばれるので、揺れは1回だけにする）
    public void OnBump(PlayerMove player)
    {
        if (impulseSource != null && Time.unscaledTime - lastShakeTime > 0.1f)
        {
            lastShakeTime = Time.unscaledTime;
            impulseSource.GenerateImpulseWithForce(shakeForce);
        }

        if (player != null && player.AssignedGamepad != null)
        {
            Rumble(player.AssignedGamepad);
        }
    }

    // 陣地に持ち帰ったとき：金貨が飛び散る
    public void OnDeposit(PlayerMove player, int amount)
    {
        if (coinBurstPrefab == null || player == null) return;
        ParticleSystem fx = Instantiate(coinBurstPrefab, player.transform.position + Vector3.up * 0.4f, Quaternion.identity);
        int count = Mathf.Clamp(minCoins + amount, minCoins, maxCoins);
        var emission = fx.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        fx.Play();
    }

    private void Rumble(Gamepad pad)
    {
        // 設定で振動が OFF なら、ふるわせない
        if (!GameSettings.Rumble) return;
        if (rumbling.TryGetValue(pad, out Coroutine old) && old != null) StopCoroutine(old);
        rumbling[pad] = StartCoroutine(RumbleRoutine(pad));
    }

    private IEnumerator RumbleRoutine(Gamepad pad)
    {
        pad.SetMotorSpeeds(rumbleLow, rumbleHigh);
        yield return new WaitForSecondsRealtime(rumbleTime);
        if (pad != null) pad.SetMotorSpeeds(0f, 0f);
        rumbling.Remove(pad);
    }
}
