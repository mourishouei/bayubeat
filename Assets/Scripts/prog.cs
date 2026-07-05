using UnityEngine;

public class prog : MonoBehaviour
{
    public float speed = 5.0f;

    [Tooltip("カメラが見つからないときの保険。この距離だけ飛んだら削除")]
    public float destroyDistance = 30.0f;

    [Tooltip("自己発光の強さ。暗い背景でネオンのように光らせる。0で発光なし。Bloomを入れるとさらに光る")]
    public float emissionIntensity = 1.5f;

    [Header("視点への接近演出（裸眼立体視の飛び出し感）")]
    [Tooltip("カメラにこの距離まで近づいたら透明化を始める")]
    public float fadeStartDistance = 5.0f;
    [Tooltip("カメラにこの距離まで近づいたら完全に透明になる")]
    public float fadeEndDistance = 1.0f;

    private Vector3 startPosition;
    private Renderer rend;
    private Color baseColor;        // 発現時に決めた色（アルファ操作の元）
    private bool fadeModeEnabled;   // マテリアルを透明対応に切り替えたか

    void Start()
    {
        startPosition = transform.position;

        rend = GetComponent<Renderer>();
        if (rend != null)
        {
            // 彩度・明度が高め（鮮やか）な色をランダムに出して塗る
            Color c = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
            rend.material.color = c;
            baseColor = c;

            // 同じ色で自己発光させてネオン風に（暗い背景で映える）
            if (emissionIntensity > 0f)
            {
                rend.material.EnableKeyword("_EMISSION");
                rend.material.SetColor("_EmissionColor", c * emissionIntensity);
            }
        }
    }

    void Update()
    {
        // 前に飛ぶ
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        Transform cam = FindCamera();
        if (cam != null)
        {
            // カメラの正面方向で見た「あと何mで視点か」
            float depth = Vector3.Dot(cam.forward, transform.position - cam.position);

            // 視点を通り過ぎたら削除（立体視の飛び出しを最後まで見せ切る）
            if (depth <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            // 視点に近づくほど透明に（急に消えると立体感の余韻が壊れるため）
            float alpha = Mathf.Clamp01(
                Mathf.InverseLerp(fadeEndDistance, fadeStartDistance, depth));
            ApplyAlpha(alpha);
        }
        else
        {
            // カメラが無い（単体テスト等）ときは従来どおり飛距離で削除
            float distance = Vector3.Distance(startPosition, transform.position);
            if (distance > destroyDistance)
            {
                Destroy(gameObject);
            }
        }
    }

    Transform FindCamera()
    {
        // 立体視で左右2カメラ構成のため、MainCameraタグに依存せず現役カメラを拾う
        if (Camera.main != null) return Camera.main.transform;
        Camera[] cams = Camera.allCameras;
        return cams.Length > 0 ? cams[0].transform : null;
    }

    void ApplyAlpha(float alpha)
    {
        if (rend == null) return;

        if (alpha >= 1f)
        {
            // まだフェード開始前。透明マテリアルは描画順が乱れやすいので、必要になるまで切り替えない
            if (!fadeModeEnabled) return;
        }
        else if (!fadeModeEnabled)
        {
            EnableFadeMode(rend.material);
            fadeModeEnabled = true;
        }

        Color c = baseColor;
        c.a = alpha;
        rend.material.color = c;

        // 発光もアルファに合わせて弱める（光だけ残ると不自然なため）
        if (emissionIntensity > 0f)
        {
            rend.material.SetColor("_EmissionColor", baseColor * (emissionIntensity * alpha));
        }
    }

    /// <summary>Standardシェーダを不透明→Fade（アルファで全体が薄れる）に切り替える。</summary>
    void EnableFadeMode(Material mat)
    {
        mat.SetFloat("_Mode", 2f); // 2 = Fade
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
