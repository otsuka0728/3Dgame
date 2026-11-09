// タイトル画面：キーボードでもコントローラーでも、どのボタンを押してもゲームを始める
// ※ マウスのクリックは数えない（Game画面をクリックしただけで始まらないように）

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

public class TitleScreen : MonoBehaviour
{
    [Tooltip("スタートしたときに読み込むシーンの名前")]
    public string gameSceneName = "3DGameMainScene";
    [Tooltip("タイトルが出てから、ボタンを受け付けるまでの秒数（前の画面で押したボタンで、すぐ始まらないように）")]
    public float acceptDelay = 1.0f;

    private IDisposable buttonListener;
    private float timer;
    private bool started;

    void OnEnable()
    {
        timer = 0f;
        started = false;
        // どの機器の、どのボタンが押されても呼ばれる
        buttonListener = InputSystem.onAnyButtonPress.Call(OnAnyButton);
    }

    void OnDisable()
    {
        buttonListener?.Dispose();
        buttonListener = null;
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime;
    }

    private void OnAnyButton(InputControl control)
    {
        if (started || timer < acceptDelay) return;
        // マウス・タッチ・ペンは数えない
        if (control.device is Pointer) return;
        started = true;
        Debug.Log($"スタート！（押したボタン：{control.displayName} / {control.device.displayName}）");
        SceneManager.LoadScene(gameSceneName);
    }
}
