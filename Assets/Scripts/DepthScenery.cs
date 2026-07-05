using UnityEngine;

/// <summary>
/// 奥行き方向（ノーツの進行方向）に伸びる背景構造物を自動生成する。
/// 単色背景は左右の目に全く同じに映るため奥行きの手がかりがゼロになる。
/// 「手前ほど視差が大きく、奥ほど小さい」構造物を置くことで、
/// 裸眼立体視ディスプレイでの立体感を大きく強化する。
///
/// 生成するもの：
/// ・床レール　…進行方向に伸びる長い線。視差の勾配そのものを作る
/// ・リング　　…等間隔の四角い枠。距離のスケール感とノーツの接近速度の目安になる
/// ・側面の柱　…リングの中間に置き、画面端の奥行きを埋める
///
/// 【立体視での配置ルール】
/// ・startDistance は StereoRig の convergenceDistance（画面面）より奥にする。
///   画面面より手前の背景は飛び出して見え、画面端で切れると立体感が壊れる（ウィンドウ違反）。
/// ・ringInterval は細かくしすぎない（3m以上推奨）。細かい等間隔の繰り返しは
///   左右の目が隣のパターンを誤って融合し（壁紙効果）、奥行きが破綻する。
/// ・明るさは控えめに。裸眼立体視はクロストーク（反対の目への映像の漏れ）があり、
///   背景の高コントラストなエッジは二重像（ゴースト）として目立つ。
///   暗い背景 ＜ 背景構造物 ＜ ノーツ(発光1.5) の明度の階層を守ると主役が食われない。
/// ・遠端はフォグ（StereoRigで有効化済み）が自然に消してくれる。
///
/// 使い方：Headと同じ位置・向きの空オブジェクトに付けるだけで、Playすると自動生成される。
/// エディタで見た目を確認したいときはインスペクタ右クリック→「生成し直す」。
/// （エディタ生成分はシーンに保存されない。Play時に毎回作り直すので掃除も不要）
/// </summary>
public class DepthScenery : MonoBehaviour
{
    [Header("奥行き範囲（このオブジェクトのforward方向・m）")]
    [Tooltip("置き始めの距離。StereoRigのconvergenceDistance(=画面面)より奥にすること")]
    public float startDistance = 8f;
    [Tooltip("置き終わりの距離。ノーツ出現面より奥まで伸ばすと出現の瞬間が目立たない")]
    public float endDistance = 38f;

    [Header("トンネル断面")]
    [Tooltip("リングの幅。レーンより広く、カメラの視界を緩く囲える程度に")]
    public float width = 6f;
    [Tooltip("リングの高さ（床から天井まで）")]
    public float height = 4f;
    [Tooltip("床の高さ（このオブジェクトからの相対）。Head(y=1.2)に付けるなら-1.2で床=y0")]
    public float floorOffsetY = -1.2f;

    [Header("床レール（進行方向に伸びる線）")]
    [Range(0, 15)]
    public int railCount = 5;
    public float railThickness = 0.05f;

    [Header("リング（等間隔の四角い枠）")]
    [Tooltip("リングの間隔。細かい等間隔は壁紙効果を起こすので3m以上を推奨")]
    public float ringInterval = 5f;
    public float ringThickness = 0.08f;
    [Tooltip("何個ごとにアクセント色のリングにするか（0でアクセント無し）")]
    public int accentEvery = 2;

    [Header("側面の柱（リングとリングの中間に置く）")]
    public bool sidePillars = true;
    public float pillarThickness = 0.12f;

    [Header("色（クロストーク対策で明るさ控えめ推奨）")]
    public Color baseColor = new Color(0.25f, 0.30f, 0.60f);   // 藍色
    public Color accentColor = new Color(0.20f, 0.80f, 0.90f); // シアン
    [Tooltip("自己発光の強さ。ノーツ(1.5)より弱くして主役を立てる")]
    [Range(0f, 2f)]
    public float emissionIntensity = 0.5f;

    // 生成物はこの名前の子オブジェクトの下にまとめる（Clearで名前を頼りに消す）
    const string RootName = "Generated";

    Material baseMat;
    Material accentMat;

    void Awake()
    {
        if (Application.isPlaying)
        {
            Regenerate();
        }
    }

    [ContextMenu("生成し直す（エディタ確認用）")]
    public void Regenerate()
    {
        Clear();
        Build();
    }

    [ContextMenu("生成物を削除")]
    public void Clear()
    {
        // 名前で探して消す（エディタ生成分・Play生成分どちらも拾える）
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name != RootName) continue;
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }
    }

    void Build()
    {
        float safeInterval = Mathf.Max(0.5f, ringInterval);
        float far = Mathf.Max(endDistance, startDistance + safeInterval);

        Transform root = new GameObject(RootName).transform;
        root.SetParent(transform, false);
        if (!Application.isPlaying)
        {
            // エディタ確認用の生成分はシーンファイルに保存しない（Play時に毎回作るため）
            root.gameObject.hideFlags = HideFlags.DontSave;
        }

        baseMat = CreateMaterial("DepthSceneryBase", baseColor);
        accentMat = CreateMaterial("DepthSceneryAccent", accentColor);

        BuildRails(root, far);
        BuildRingsAndPillars(root, safeInterval, far);
    }

    /// <summary>床レール：進行方向に伸びる長い線。左右の目で傾きがズレて見え、視差の勾配を作る。</summary>
    void BuildRails(Transform root, float far)
    {
        if (railCount <= 0) return;

        float length = far - startDistance;
        float centerZ = (startDistance + far) * 0.5f;

        for (int i = 0; i < railCount; i++)
        {
            // 幅いっぱいに等間隔で並べる（1本だけなら中央）
            float t = (railCount == 1) ? 0.5f : (float)i / (railCount - 1);
            float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, t);

            CreateBar(root, $"Rail_{i}",
                new Vector3(x, floorOffsetY, centerZ),
                new Vector3(railThickness, railThickness, length),
                baseMat);
        }
    }

    /// <summary>リング：等間隔の四角い枠。柱はリングの中間に置いて奥行きの目盛りを倍にする。</summary>
    void BuildRingsAndPillars(Transform root, float interval, float far)
    {
        float centerY = floorOffsetY + height * 0.5f;
        int index = 0;

        for (float z = startDistance; z <= far + 0.01f; z += interval, index++)
        {
            Material mat = (accentEvery > 0 && index % accentEvery == 0) ? accentMat : baseMat;

            // 上下の横バー
            Vector3 hScale = new Vector3(width + ringThickness, ringThickness, ringThickness);
            CreateBar(root, $"Ring_{index}_Bottom", new Vector3(0f, floorOffsetY, z), hScale, mat);
            CreateBar(root, $"Ring_{index}_Top", new Vector3(0f, floorOffsetY + height, z), hScale, mat);

            // 左右の縦バー
            Vector3 vScale = new Vector3(ringThickness, height, ringThickness);
            CreateBar(root, $"Ring_{index}_Left", new Vector3(-width * 0.5f, centerY, z), vScale, mat);
            CreateBar(root, $"Ring_{index}_Right", new Vector3(width * 0.5f, centerY, z), vScale, mat);

            // 柱（次のリングとの中間。最後のリングの先には置かない）
            if (sidePillars && z + interval <= far + 0.01f)
            {
                float pz = z + interval * 0.5f;
                Vector3 pScale = new Vector3(pillarThickness, height, pillarThickness);
                CreateBar(root, $"Pillar_{index}_Left", new Vector3(-width * 0.5f, centerY, pz), pScale, baseMat);
                CreateBar(root, $"Pillar_{index}_Right", new Vector3(width * 0.5f, centerY, pz), pScale, baseMat);
            }
        }
    }

    /// <summary>細長いキューブを1本置く。判定に干渉しないようコライダーは外し、影も切る。</summary>
    void CreateBar(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = name;
        bar.transform.SetParent(parent, false);
        bar.transform.localPosition = localPos;
        bar.transform.localScale = localScale;

        // HitDetectorはトリガー接触で判定しているので、背景がコライダーを持つと余計な接触が起きうる
        Collider col = bar.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }

        Renderer rend = bar.GetComponent<Renderer>();
        rend.sharedMaterial = mat; // 全バーで共有してドローコールを抑える
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }

    /// <summary>暗めのアルベド＋弱い自己発光のマテリアルを作る（ノーツと同じStandard/Emission構成）。</summary>
    Material CreateMaterial(string name, Color color)
    {
        Material mat = new Material(Shader.Find("Standard")) { name = name };
        mat.color = color * 0.5f; // アルベドは暗めにしてクロストークのゴーストを抑える
        if (emissionIntensity > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emissionIntensity);
        }
        if (!Application.isPlaying)
        {
            mat.hideFlags = HideFlags.DontSave;
        }
        return mat;
    }

    // 生成せずに配置を確認できるよう、リングの枠と奥行き範囲をワイヤーで描く
    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);

        float interval = Mathf.Max(0.5f, ringInterval);
        float far = Mathf.Max(endDistance, startDistance + interval);
        float centerY = floorOffsetY + height * 0.5f;

        for (float z = startDistance; z <= far + 0.01f; z += interval)
        {
            Gizmos.DrawWireCube(new Vector3(0f, centerY, z), new Vector3(width, height, 0.01f));
        }
        // 床レールの範囲
        Gizmos.DrawLine(new Vector3(-width * 0.5f, floorOffsetY, startDistance),
                        new Vector3(-width * 0.5f, floorOffsetY, far));
        Gizmos.DrawLine(new Vector3(width * 0.5f, floorOffsetY, startDistance),
                        new Vector3(width * 0.5f, floorOffsetY, far));
    }
}
