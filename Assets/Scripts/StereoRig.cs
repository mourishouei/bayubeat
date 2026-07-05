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

    [Header("投影方式")]
    [Tooltip("オン＝平行法＋レンズシフト（推奨）。カメラを平行のまま投影窓を内側にずらす方式で、\n画面の四隅にキーストーン歪み（上下方向の視差）が出ず、目が疲れにくく端まで鮮明。\nオフ＝従来のトーイン（カメラを内側へ回す。比較用）")]
    public bool useLensShift = true;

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

    [Header("Bloom（発光のにじみ。Play時に左右カメラへ自動追加）")]
    public bool enableBloom = true;
    [Tooltip("この明るさを超えた部分だけが光る")]
    [Range(0f, 2f)]
    public float bloomThreshold = 0.9f;
    [Tooltip("にじみの強さ")]
    [Range(0f, 3f)]
    public float bloomIntensity = 0.8f;

    void Start()
    {
        // ExecuteAlwaysなのでエディタ停止中もStartが呼ばれる。コンポーネント追加はPlay中のみ
        if (!Application.isPlaying || !enableBloom) return;
        AttachBloom(leftCamera);
        AttachBloom(rightCamera);
    }

    /// <summary>カメラにブルームを付けてリグ側の設定を流し込む（二重追加はしない）。</summary>
    void AttachBloom(Camera cam)
    {
        if (cam == null) return;
        StereoBloom bloom = cam.GetComponent<StereoBloom>();
        if (bloom == null)
        {
            bloom = cam.gameObject.AddComponent<StereoBloom>();
        }
        bloom.threshold = bloomThreshold;
        bloom.intensity = bloomIntensity;
    }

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

        // 向きと投影: 輻輳（convergenceDistanceの面を画面面にする）の作り方は2方式
        if (useLensShift)
        {
            // 平行法＋レンズシフト（非対称視錐台）：カメラは平行のまま投影窓だけを内側にずらす。
            // トーインと違い画面の四隅にキーストーン歪み（上下視差）が出ないので、
            // 目が楽で画面端まで立体が鮮明。平面ディスプレイ向け立体視の正攻法。
            leftCamera.transform.localRotation = Quaternion.identity;
            rightCamera.transform.localRotation = Quaternion.identity;
            ApplyLensShift(leftCamera, +1f);
            ApplyLensShift(rightCamera, -1f);
        }
        else if (convergenceDistance > 0.01f)
        {
            // 従来のトーイン方式：convergenceDistance先の1点を両カメラで見る（比較用に残置）
            leftCamera.ResetProjectionMatrix();
            rightCamera.ResetProjectionMatrix();
            float angle = Mathf.Atan2(half, convergenceDistance) * Mathf.Rad2Deg;
            leftCamera.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            rightCamera.transform.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }
        else
        {
            leftCamera.ResetProjectionMatrix();
            rightCamera.ResetProjectionMatrix();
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

    /// <summary>
    /// 投影行列を横にずらして、convergenceDistanceの面がちょうど視差ゼロ（＝画面面）になるようにする。
    /// 左カメラは投影窓を右へ、右カメラは左へずらす（side: 左=+1 / 右=-1）。
    /// 導出：リグ正面のconvergenceDistance先の点が画面中央(NDC x=0)に映る条件から
    ///   shift = (目の間隔/2) / (輻輳距離 × tan(fov/2) × アスペクト比)
    /// </summary>
    void ApplyLensShift(Camera cam, float side)
    {
        cam.ResetProjectionMatrix(); // fovやビューポート変更を毎回反映してから加工する
        if (convergenceDistance <= 0.01f) return; // 0なら完全な平行法（無限遠が画面面）

        float halfSep = eyeSeparation * 0.5f;
        float tanHalfFov = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float shift = halfSep / (convergenceDistance * tanHalfFov * cam.aspect);

        Matrix4x4 proj = cam.projectionMatrix;
        proj[0, 2] += side * shift;
        cam.projectionMatrix = proj;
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
