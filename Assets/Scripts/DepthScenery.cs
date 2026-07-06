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
/// ・浮遊する塵…トンネル空間に漂う光の粒。近い粒ほど視差が大きく、
/// 　　　　　　　連続的な奥行きの層を作る（立体視で特に効く）
///
/// さらにアクセント色のリングは、曲の拍に合わせて発光が明滅する
/// （ConductorのSongPositionに同期。BPMはChartPlayerの譜面から自動取得）。
///
/// 【立体視での配置ルール】
/// ・startDistance は StereoRig の convergenceDistance（画面面）より奥にする。
///   画面面より手前の背景は飛び出して見え、画面端で切れると立体感が壊れる（ウィンドウ違反）。
///   ただし床レールだけは例外で、railStartDistance でカメラの後ろまで伸ばしてよい。
///   地面が画面の「下端」で切れるのは自然に見え（左右端の見切れと違い違和感が出にくい）、
///   足元から奥まで続く1本の線が最強の奥行き手がかりになる。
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
[ExecuteAlways] // 再生前のエディタでも空間を組み立てて見せる（生成物はDontSaveなのでシーンには保存されない）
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
    [Tooltip("レールの手前側の端(m)。0でカメラの真下、マイナスでカメラの後ろから始まり、\n画面の下端で見切れるまで伸びる（Beat Saberの床ライン風）。\n床は画面下端で切れても自然に見えるので、リングと違い画面面より手前に出してよい")]
    public float railStartDistance = -2f;

    [Header("リング（等間隔の四角い枠）")]
    [Tooltip("リングの間隔。細かい等間隔は壁紙効果を起こすので3m以上を推奨")]
    public float ringInterval = 5f;
    public float ringThickness = 0.08f;
    [Tooltip("何個ごとにアクセント色のリングにするか（0でアクセント無し）")]
    public int accentEvery = 2;
    [Tooltip("startDistanceより手前に追加で置くリングの数。画面面より手前＝飛び出して見える。\n近すぎると横・上の枠は視界の外になり、床を横切る線として見える")]
    [Range(0, 3)]
    public int extraNearRings = 1;

    [Header("側面の柱（リングとリングの中間に置く）")]
    public bool sidePillars = true;
    public float pillarThickness = 0.12f;

    [Header("色（クロストーク対策で明るさ控えめ推奨）")]
    public Color baseColor = new Color(0.25f, 0.30f, 0.60f);   // 藍色
    public Color accentColor = new Color(0.20f, 0.80f, 0.90f); // シアン
    [Tooltip("自己発光の強さ。ノーツ(1.5)より弱くして主役を立てる")]
    [Range(0f, 2f)]
    public float emissionIntensity = 0.5f;

    [Header("浮遊する塵（多層の奥行き手がかり）")]
    public bool enableDust = true;
    [Tooltip("粒の数。多いほど奥行きの層が増えるが、ノーツより目立たない程度に")]
    [Range(0, 2000)]
    public int dustCount = 400;
    [Tooltip("粒の大きさの範囲(m)。小さな粒の集まりの方が距離の比較がしやすい")]
    public float dustSizeMin = 0.01f;
    public float dustSizeMax = 0.06f;
    [Tooltip("粒の色。加算合成なのでアルファ＝明るさ")]
    public Color dustColor = new Color(0.6f, 0.7f, 1.0f, 0.6f);
    [Tooltip("粒がゆらゆら漂う動きの強さ。動きの視差も奥行きの手がかりになる")]
    [Range(0f, 1f)]
    public float dustWander = 0.15f;

    [Header("拍に合わせたアクセントリングの明滅")]
    public bool pulseOnBeat = true;
    [Tooltip("拍のBPM。0ならChartPlayerの譜面から自動取得（それも無ければ120）")]
    public float bpm = 0f;
    [Tooltip("拍頭で発光をどれだけ持ち上げるか（emissionIntensityへの上乗せ量）")]
    [Range(0f, 2f)]
    public float pulseStrength = 0.6f;

    // 生成物はこの名前の子オブジェクトの下にまとめる（Clearで名前を頼りに消す）
    const string RootName = "Generated";

    Material baseMat;
    Material accentMat;

    // 明滅に使うBPM（Startで一度だけ解決する）
    float resolvedBpm;

    // エディタで生成予約フラグ。Awake/OnEnable/OnValidateの最中に直接生成すると
    // 「シーン読込中は生成できない」警告が出るので、次のUpdateまで遅延させる。
    bool editorRebuildQueued;

    void Awake()
    {
        if (Application.isPlaying)
        {
            Regenerate();
        }
    }

    void OnEnable()
    {
        // 再生前のエディタでは、シーン読込・コンパイル後にここが呼ばれる。空間を組み直す予約をする。
        if (!Application.isPlaying)
        {
            editorRebuildQueued = true;
        }
    }

    void OnValidate()
    {
        // Inspectorで値をいじったらエディタのプレビューを作り直す（間隔・色などの調整に追従）
        if (!Application.isPlaying)
        {
            editorRebuildQueued = true;
        }
    }

    void OnDisable()
    {
        // コンポーネントを切ったらエディタのプレビューも消す（再生時のシーン再読込では自然に消えるので触らない）
        if (!Application.isPlaying)
        {
            Clear();
        }
    }

    void Start()
    {
        // BPMを解決：手動指定 ＞ ChartPlayerの譜面 ＞ 既定値120
        resolvedBpm = bpm;
        if (resolvedBpm <= 0f)
        {
            ChartPlayer player = FindAnyObjectByType<ChartPlayer>();
            if (player != null && player.chart != null)
            {
                resolvedBpm = player.chart.bpm;
            }
        }
        if (resolvedBpm <= 0f)
        {
            resolvedBpm = 120f;
        }
    }

    void Update()
    {
        // エディタで予約された生成を、警告の出ない安全なタイミング(Update)でここで実行する
        if (!Application.isPlaying && editorRebuildQueued)
        {
            editorRebuildQueued = false;
            Regenerate();
        }

        if (!pulseOnBeat || accentMat == null) return;

        // 曲の再生中はConductorの正確な時計に同期し、待機中は普通の時間で明滅を続ける
        double t = (Conductor.Instance != null && Conductor.Instance.IsPlaying)
            ? Conductor.Instance.SongPosition
            : Time.timeAsDouble;

        // 拍の頭(phase=0)で最も明るく、次の拍まで指数減衰する「ドッ…ドッ…」という光り方
        float phase = (float)((t * resolvedBpm / 60.0) % 1.0);
        float pulse = Mathf.Exp(-5f * phase);
        accentMat.SetColor("_EmissionColor", accentColor * (emissionIntensity + pulseStrength * pulse));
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
        if (enableDust)
        {
            BuildDust(root, far);
        }
    }

    /// <summary>
    /// 床レール：進行方向に伸びる長い線。左右の目で傾きがズレて見え、視差の勾配を作る。
    /// リングと違い railStartDistance からカメラの後ろまで伸ばし、
    /// 画面の下端で見切れさせる（＝床が足元まで続いて見える。Beat Saberの床ライン風）。
    /// </summary>
    void BuildRails(Transform root, float far)
    {
        if (railCount <= 0) return;

        float near = Mathf.Min(railStartDistance, far - 0.1f); // 奥端より手前にある保険
        float length = far - near;
        float centerZ = (near + far) * 0.5f;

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

    /// <summary>
    /// リング：等間隔の四角い枠。柱はリングの中間に置いて奥行きの目盛りを倍にする。
    /// extraNearRings の分だけ startDistance より手前（画面面より手前＝飛び出し側）にも置く。
    /// インデックス0＝startDistance のリングを基準に手前をマイナスで数えるので、
    /// 手前リングを増減してもアクセント色の並びは変わらない。
    /// </summary>
    void BuildRingsAndPillars(Transform root, float interval, float far)
    {
        float centerY = floorOffsetY + height * 0.5f;

        for (int index = -Mathf.Max(0, extraNearRings); ; index++)
        {
            float z = startDistance + index * interval;
            if (z > far + 0.01f) break;
            if (z < 0.5f) continue; // カメラの真上や後ろには置かない（保険）

            // 負のindexでも正しく判定できるよう正規化した剰余を使う
            bool isAccent = accentEvery > 0 && ((index % accentEvery) + accentEvery) % accentEvery == 0;
            Material mat = isAccent ? accentMat : baseMat;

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

    /// <summary>
    /// 浮遊する塵：トンネル空間全体に薄光る粒を漂わせる。
    /// あらゆる距離に粒が散らばるので「近い粒は視差が大きく、遠い粒は小さい」という
    /// 連続的な奥行きの層ができる。リングのような離散的な目盛りより滑らかな手がかりになる。
    /// </summary>
    void BuildDust(Transform root, float far)
    {
        GameObject go = new GameObject("Dust");
        go.transform.SetParent(root, false);
        // トンネルの中心（奥行きの真ん中・断面の中心）に置き、箱形の発生範囲を全体に広げる
        go.transform.localPosition = new Vector3(0f, floorOffsetY + height * 0.5f, (startDistance + far) * 0.5f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        const float lifetime = 20f; // 1粒の寿命。長めにして空間に留まらせる
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.prewarm = true; // 開始した瞬間から空間に粒が満ちているように
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(dustSizeMin, dustSizeMax);
        // 明るさをばらつかせる（暗い粒と明るい粒が混ざると距離の比較がしやすい）
        main.startColor = new ParticleSystem.MinMaxGradient(dustColor, dustColor * 0.35f);
        main.maxParticles = Mathf.Max(1, dustCount);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = dustCount / lifetime; // 定常状態でおよそdustCount個を維持

        // 発生範囲：トンネル断面より少し広げて画面の隅まで粒を届かせる
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width * 1.6f, height * 1.5f, far - startDistance);

        // その場でゆらゆら漂わせる（一方向に流すと画面手前へ抜けて視差が大きくなりすぎるため）
        if (dustWander > 0f)
        {
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = dustWander;
            noise.frequency = 0.15f;
        }

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psr.receiveShadows = false;

        // 加算合成の柔らかい光点（NeonDotの共有マテリアル。粒の色はstartColorの頂点色が乗る）
        psr.sharedMaterial = NeonDot.SharedMaterial;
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

        for (int i = -Mathf.Max(0, extraNearRings); ; i++)
        {
            float z = startDistance + i * interval;
            if (z > far + 0.01f) break;
            if (z < 0.5f) continue;
            Gizmos.DrawWireCube(new Vector3(0f, centerY, z), new Vector3(width, height, 0.01f));
        }
        // 床レールの範囲（リングより手前、カメラの後ろまで伸びる）
        float railNear = Mathf.Min(railStartDistance, far - 0.1f);
        Gizmos.DrawLine(new Vector3(-width * 0.5f, floorOffsetY, railNear),
                        new Vector3(-width * 0.5f, floorOffsetY, far));
        Gizmos.DrawLine(new Vector3(width * 0.5f, floorOffsetY, railNear),
                        new Vector3(width * 0.5f, floorOffsetY, far));
    }
}
