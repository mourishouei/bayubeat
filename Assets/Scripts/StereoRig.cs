using UnityEngine;

/// <summary>
/// 裸眼立体視ディスプレイ用の左右カメラ管理。
/// このオブジェクトの子に左目用・右目用カメラを置き、両方を割り当てて使う。
/// タイトル・プレイ両シーンで使い回せる。
///
/// 【立体感の仕組み】
/// ・eyeSeparation: 左右カメラの間隔。人間の目の間隔は約0.065m。
///   大きくするほど立体感が強くなるが、やりすぎると目が疲れて像が割れる。
/// ・convergenceDistance: 左右カメラの視線が交わる距離。
///   この距離にある物が「ちょうど画面の位置」に見える。
///   これより遠い物は画面の奥に、近い物は画面から飛び出して見える。
///   → アバター(判定点)までの距離に合わせると、ノーツが奥から飛び出してくる王道の見え方になる。
/// ・背景が真っ白だと奥行きの手がかりが無く立体に見えない。暗めの色を推奨。
///
/// ExecuteAlwaysなので、Playしなくてもインスペクタの値変更が即シーンに反映される。
/// </summary>
[ExecuteAlways]
public class StereoRig : MonoBehaviour
{
    [Header("カメラ（子に置いた左右のカメラを割り当てる）")]
    public Camera leftCamera;
    public Camera rightCamera;

    [Header("立体感の調整")]
    [Tooltip("左右カメラの間隔(m)。実際の目の間隔は約0.065。立体感が弱ければ0.1〜0.15まで上げて試す")]
    [Range(0f, 0.3f)]
    public float eyeSeparation = 0.065f;

    [Tooltip("視線が交わる距離(m)=画面面になる距離。アバター（判定点）までの距離に合わせるのがおすすめ。0で平行(交わらない)")]
    [Range(0f, 20f)]
    public float convergenceDistance = 3f;

    [Header("画面レイアウト")]
    [Tooltip("左カメラを画面左半分・右カメラを右半分に自動設定する（サイドバイサイド）")]
    public bool setSideBySideViewports = true;

    [Header("背景（白は立体に見えにくいので暗色推奨）")]
    [Tooltip("両カメラの背景色をここから一括設定する")]
    public bool applyBackgroundColor = true;
    public Color backgroundColor = new Color(0.05f, 0.06f, 0.12f); // 濃紺

    [Header("フォグ（遠いほど霞む＝強力な奥行き手がかり。任意）")]
    public bool enableFog = false;
    [Tooltip("フォグの色。背景色と同じにすると自然につながる")]
    public Color fogColor = new Color(0.05f, 0.06f, 0.12f);
    [Range(0f, 0.2f)]
    public float fogDensity = 0.03f;

    void LateUpdate()
    {
        Apply();
    }

    void OnValidate()
    {
        Apply();
    }

    void Apply()
    {
        if (leftCamera == null || rightCamera == null) return;

        float half = eyeSeparation * 0.5f;

        // 位置: リグの左右に配置
        leftCamera.transform.localPosition = new Vector3(-half, 0f, 0f);
        rightCamera.transform.localPosition = new Vector3(half, 0f, 0f);

        // 向き: convergenceDistance先の1点を両カメラで見る（トーイン方式）
        if (convergenceDistance > 0.01f)
        {
            float angle = Mathf.Atan2(half, convergenceDistance) * Mathf.Rad2Deg;
            leftCamera.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            rightCamera.transform.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }
        else
        {
            leftCamera.transform.localRotation = Quaternion.identity;
            rightCamera.transform.localRotation = Quaternion.identity;
        }

        // サイドバイサイド表示
        if (setSideBySideViewports)
        {
            leftCamera.rect = new Rect(0f, 0f, 0.5f, 1f);
            rightCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
        }

        // 背景色
        if (applyBackgroundColor)
        {
            leftCamera.clearFlags = CameraClearFlags.SolidColor;
            rightCamera.clearFlags = CameraClearFlags.SolidColor;
            leftCamera.backgroundColor = backgroundColor;
            rightCamera.backgroundColor = backgroundColor;
        }

        // フォグ（シーン全体の設定なのでリグから一括制御）
        if (enableFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }
    }

    // シーンビューで輻輳距離（画面面になる位置）を可視化
    void OnDrawGizmosSelected()
    {
        if (convergenceDistance <= 0.01f) return;
        Gizmos.color = Color.magenta;
        Vector3 center = transform.position + transform.forward * convergenceDistance;
        Gizmos.DrawWireCube(center, new Vector3(2f, 2f, 0.01f));
        Gizmos.DrawLine(transform.position, center);
    }
}
