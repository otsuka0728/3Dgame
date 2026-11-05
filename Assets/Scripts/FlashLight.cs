// エフェクト用：ライトを一瞬パッと明るくして、すぐ暗くする（爆発の光）

using UnityEngine;

[RequireComponent(typeof(Light))]
public class FlashLight : MonoBehaviour
{
    [Tooltip("いちばん明るいときの強さ")]
    public float peakIntensity = 8f;
    [Tooltip("暗くなるまでの秒数")]
    public float duration = 0.35f;

    private Light lightComp;
    private float time;

    void Awake()
    {
        lightComp = GetComponent<Light>();
        lightComp.intensity = peakIntensity;
    }

    void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / duration);
        lightComp.intensity = Mathf.Lerp(peakIntensity, 0f, t * t);
        if (t >= 1f) lightComp.enabled = false;
    }
}
