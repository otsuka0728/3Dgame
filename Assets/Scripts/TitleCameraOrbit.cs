// タイトル画面用：カメラが、まん中のまわりをゆっくり回りながら見下ろす

using UnityEngine;

public class TitleCameraOrbit : MonoBehaviour
{
    [Tooltip("回るときの中心")]
    public Vector3 center = Vector3.zero;
    [Tooltip("中心からの距離（横）")]
    public float radius = 6f;
    [Tooltip("カメラの高さ")]
    public float height = 3f;
    [Tooltip("カメラが見る高さ（中心から）")]
    public float lookHeight = 0.6f;
    [Tooltip("1秒に回る角度")]
    public float degreesPerSecond = 6f;
    [Tooltip("始めの角度")]
    public float startAngle = 200f;

    private float angle;

    void OnEnable()
    {
        angle = startAngle;
        Apply();
    }

    void LateUpdate()
    {
        angle += degreesPerSecond * Time.unscaledDeltaTime;
        Apply();
    }

    private void Apply()
    {
        float rad = angle * Mathf.Deg2Rad;
        transform.position = center + new Vector3(Mathf.Sin(rad) * radius, height, Mathf.Cos(rad) * radius);
        transform.LookAt(center + Vector3.up * lookHeight);
    }
}
