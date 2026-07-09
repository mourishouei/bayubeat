using UnityEngine;

/// <summary>
/// とげボール（ボム）を赤く明滅させて「危険＝避けるもの」を直感的に伝える。
/// とげボールのプレハブ(TogeBallNote)のルートに付ける。
///
/// モデルの見えているメッシュ全部の自己発光(_EmissionColor)を、
/// sinカーブで赤く強弱させる。progが付けるランダム発光より後に毎フレーム
/// 上書きするので、ボムだけは常に赤い脈動になる。
/// </summary>
public class BombPulse : MonoBehaviour
{
    [Tooltip("点滅させる色（赤系）")]
    public Color pulseColor = new Color(1f, 0.12f, 0.1f);

    [Tooltip("1秒あたりの点滅回数")]
    public float pulsesPerSecond = 2.5f;

    [Tooltip("暗いときの発光の強さ")]
    public float minIntensity = 0.3f;
    [Tooltip("明るいときの発光の強さ")]
    public float maxIntensity = 2.0f;

    private Renderer[] rends;

    void Start()
    {
        // 子まで含めて見えるメッシュを集め、発光を有効にしておく
        rends = GetComponentsInChildren<Renderer>();
        foreach (Renderer r in rends)
        {
            if (r != null) r.material.EnableKeyword("_EMISSION");
        }
    }

    void Update()
    {
        if (rends == null) return;

        // 0→1→0…の脈動を作る
        float wave = Mathf.Sin(Time.time * pulsesPerSecond * Mathf.PI * 2f) * 0.5f + 0.5f;
        float intensity = Mathf.Lerp(minIntensity, maxIntensity, wave);
        Color c = pulseColor * intensity;

        foreach (Renderer r in rends)
        {
            if (r != null) r.material.SetColor("_EmissionColor", c);
        }
    }
}
