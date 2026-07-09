using UnityEngine;

/// <summary>
/// 「いつ叩けばいいか」「自分がどこに立っているか」を床の上で伝える判定ガイド。
///
/// 空中の奥行きは立体視でも読み取り誤差が出るが、床の上の印どうしの距離は
/// 普通の2D視覚で正確に読める。そこで床を「時間と位置の共通の定規」にする：
/// ・判定ライン…hitPoint（判定面）の真下の床に横一直線の発光ラインを引く。
/// 　ノーツの床影(NoteShadow)がこのラインに乗った瞬間＝ジャストタイミング。
/// 　拍に合わせてふわっと明滅する（DepthSceneryのアクセントリングと同じ光り方）。
/// ・アバター影…自分の真下にも光だまりを落とす。ノーツ影と同じ床に自分の位置が映り、
/// 　「影がラインに重なる瞬間に叩く」というルールがひと目で伝わる。
///
/// 使い方：ChartPlayerと同じオブジェクトに付けるだけ（hitPointやBPMを自動で借りる）。
/// アバター影を出すには avatarTarget にアバターの腰（root）を割り当てる。
/// </summary>
public class JudgmentGuide : MonoBehaviour
{
    [Header("判定ライン（床に引く横一直線）")]
    [Tooltip("ラインを置く床の高さ（ワールドY）。progのshadowFloorYと同じ値にする")]
    public float floorY = 0f;
    [Tooltip("ラインの横幅(m)。0ならレーン幅から自動計算（グリッド幅＋余白）")]
    public float lineWidth = 0f;
    public float lineThickness = 0.06f;
    [Tooltip("ラインの色。リング（シアン）と見分けが付くよう金色を既定にしている")]
    public Color lineColor = new Color(0.95f, 0.8f, 0.25f);
    [Tooltip("自己発光の強さ。背景(0.5)より強く、ノーツ(1.5)より弱くして役割を明確に")]
    [Range(0f, 2f)]
    public float emissionIntensity = 1.0f;

    [Header("拍に合わせた明滅")]
    public bool pulseOnBeat = true;
    [Tooltip("拍頭で発光をどれだけ持ち上げるか（emissionIntensityへの上乗せ量）")]
    [Range(0f, 2f)]
    public float pulseStrength = 0.6f;

    [Header("アバター影（自分の真下の光だまり）")]
    [Tooltip("影を落とす相手。アバターの腰（rootボーン）あたりを割り当てる。未設定なら影は出ない")]
    public Transform avatarTarget;
    [Tooltip("影の色。ノーツ影（ノーツと同色）と区別できるよう白を既定にしている")]
    public Color avatarShadowColor = Color.white;
    public float avatarShadowSize = 0.9f;
    [Range(0f, 1f)]
    public float avatarShadowAlpha = 0.4f;

    Material lineMat;
    float resolvedBpm;

    void Start()
    {
        // ChartPlayerからhitPoint・グリッド・BPMを借りる（同じオブジェクトに付ける想定）
        ChartPlayer player = GetComponent<ChartPlayer>();
        if (player == null) player = FindAnyObjectByType<ChartPlayer>();
        if (player == null)
        {
            Debug.LogWarning("[JudgmentGuide] ChartPlayerが見つからないので判定ラインを出せません。");
            return;
        }

        BuildLine(player);

        if (avatarTarget != null)
        {
            Color c = avatarShadowColor;
            c.a = avatarShadowAlpha;
            NoteShadow.Create(avatarTarget, c, floorY, avatarShadowSize);
        }

        // BPMを解決：譜面から取得（無ければ120）。DepthSceneryと同じ方針
        resolvedBpm = (player.chart != null && player.chart.bpm > 0f) ? player.chart.bpm : 120f;
    }

    /// <summary>判定面の真下の床に発光ラインを1本置く。</summary>
    void BuildLine(ChartPlayer player)
    {
        // ノーツ進行方向(center.forward)に沿った判定面までの距離を測り、その真下を狙う
        // （ChartPlayer.ComputeTravelDistanceと同じ測り方）
        Transform center = (player.gridCenter != null) ? player.gridCenter : player.transform;
        float dist = (player.hitPoint != null)
            ? Mathf.Abs(Vector3.Dot(player.hitPoint.position - center.position, center.forward))
            : player.hitDistance;

        Vector3 pos = center.position + center.forward * dist;
        pos.y = floorY + 0.02f; // ノーツ影(+0.01)と重ならない高さにしてちらつきを防ぐ

        float width = (lineWidth > 0f) ? lineWidth : player.gridSpacingX * 2f + 2f;

        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "JudgmentLine";
        bar.transform.SetParent(transform, false);
        bar.transform.position = pos;
        bar.transform.rotation = center.rotation; // レーンに対して垂直な横線になる
        bar.transform.localScale = new Vector3(width, lineThickness, lineThickness);

        // HitDetectorはトリガー接触で判定しているので、余計なコライダーは外す
        Destroy(bar.GetComponent<Collider>());

        // 個別マテリアル（拍の明滅で発光を書き換えるため共有しない）
        lineMat = new Material(Shader.Find("Standard")) { name = "JudgmentLine" };
        lineMat.color = lineColor * 0.5f; // アルベドは暗めにしてクロストークのゴーストを抑える
        lineMat.EnableKeyword("_EMISSION");
        lineMat.SetColor("_EmissionColor", lineColor * emissionIntensity);

        Renderer rend = bar.GetComponent<Renderer>();
        rend.sharedMaterial = lineMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }

    void Update()
    {
        if (!pulseOnBeat || lineMat == null) return;

        // 曲の再生中はConductorの正確な時計に同期し、待機中は普通の時間で明滅を続ける
        double t = (Conductor.Instance != null && Conductor.Instance.IsPlaying)
            ? Conductor.Instance.SongPosition
            : Time.timeAsDouble;

        // 拍の頭(phase=0)で最も明るく、次の拍まで指数減衰（DepthSceneryと同じ式）
        float phase = (float)((t * resolvedBpm / 60.0) % 1.0);
        float pulse = Mathf.Exp(-5f * phase);
        lineMat.SetColor("_EmissionColor", lineColor * (emissionIntensity + pulseStrength * pulse));
    }
}
