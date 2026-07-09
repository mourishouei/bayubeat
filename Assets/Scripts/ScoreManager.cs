using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// スコアの中枢。ポスターの仕様どおりの複合評価を一手に引き受ける。
///
/// 【判定】タイミングのズレで4段階（Inspectorで調整可能）
///   PERFECT ±20ms / GREAT ±50ms / GOOD ±100ms / MISS 部位ミス・時間超過
/// 【スコア】基礎点 × 精度倍率 × 部位倍率(手/足/頭) × コンボ倍率
/// 【コンボ】ヒットで+1、MISS・ボムでリセット
///
/// UIは左右2画面（裸眼立体視）ぶんの配列。両方に同じ内容を表示する。
/// シーンに1個だけ置く（空のGameObject「ScoreManager」推奨）。
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public enum Judgment { Perfect, Great, Good, Miss }

    [Header("判定ウィンドウ（秒）")]
    [Tooltip("PERFECTの許容ズレ。ポスター仕様は0.02(±20ms)。\nmocopiのBluetooth遅延を考えると実機では0.04〜0.05に広げるのが現実的")]
    public float perfectWindow = 0.02f;
    [Tooltip("GREATの許容ズレ。ポスター仕様は0.05(±50ms)")]
    public float greatWindow = 0.05f;
    [Tooltip("GOODの許容ズレ。ポスター仕様は0.10(±100ms)。これを超えたらMISS")]
    public float goodWindow = 0.10f;

    /// <summary>NoteInfoが時間超過MISSの判断に使う</summary>
    public float GoodWindow => goodWindow;

    [Header("入力遅延の補正（mocopi対策）")]
    [Tooltip("mocopiは実際の動きから遅れて届くので、その遅れ秒数を入れると判定を前倒しして相殺する。\n" +
             "例: 0.08 = 80ms遅れを補正。HitDetectorが判定時刻をこの値ぶん巻き戻して評価する。\n" +
             "適正値の探し方: 0のままプレイし、Consoleの『平均ズレ』が +90ms なら 0.09 を入れる。\n" +
             "（ChartPlayerのライブ較正ONなら再生中に ↑↓ キーで調整できる）")]
    public float inputLatency = 0f;

    [Header("配点")]
    [Tooltip("1ノーツの基礎点。ここに精度・部位・コンボの倍率が掛かる")]
    public int baseScore = 100;
    [Tooltip("精度倍率: PERFECT")]
    public float perfectRatio = 1.0f;
    [Tooltip("精度倍率: GREAT")]
    public float greatRatio = 0.7f;
    [Tooltip("精度倍率: GOOD")]
    public float goodRatio = 0.4f;

    [Header("コンボ")]
    [Tooltip("コンボ1つごとに加算される倍率（0.01なら10コンボで+10%）")]
    public float comboBonusPerHit = 0.01f;
    [Tooltip("コンボ倍率の上限加算（1.0なら最大で基礎点の2倍）")]
    public float comboBonusMax = 1.0f;

    [Header("スコア表示（左右両画面ぶん入れる）")]
    public TMP_Text[] scoreTexts;
    [Header("コンボ表示（左右両画面ぶん・任意）")]
    public TMP_Text[] comboTexts;
    [Header("判定表示 PERFECT等（左右両画面ぶん・任意）")]
    public TMP_Text[] judgmentTexts;

    [Header("判定表示の色")]
    public Color perfectColor = new Color(1f, 0.84f, 0.2f);  // 金
    public Color greatColor = new Color(0.3f, 1f, 0.5f);     // 緑
    public Color goodColor = new Color(0.4f, 0.7f, 1f);      // 青
    public Color missColor = new Color(0.6f, 0.6f, 0.6f);    // 灰
    public Color bombColor = new Color(1f, 0.25f, 0.2f);     // 赤

    /// <summary>現在のスコア（リザルト画面などで参照する用）</summary>
    public int Score { get; private set; }
    /// <summary>現在のコンボ数</summary>
    public int Combo { get; private set; }
    /// <summary>今プレイの最大コンボ</summary>
    public int MaxCombo { get; private set; }

    private Coroutine judgmentAnim;

    // 較正用：直近ヒットの平均ズレを出す（inputLatencyの適正値探しに使う）
    private double timingErrorSum;
    private int timingErrorSamples;

    void Awake()
    {
        Instance = this;
        Score = 0;
        Combo = 0;
        MaxCombo = 0;

        // 画面赤フラッシュ用。シーンに無ければ自動で付ける（手配線不要）
        if (DamageFlash.Instance == null)
        {
            gameObject.AddComponent<DamageFlash>();
        }
    }

    void Start()
    {
        UpdateScoreUI();
        SetTexts(comboTexts, "");
        SetTexts(judgmentTexts, "");
    }

    /// <summary>
    /// ノーツヒットを登録する。timingError = 触った時刻 − 判定時刻（秒、負なら早い）。
    /// 判定・加点・コンボ処理をして、決まった判定を返す（エフェクトの出し分け用）。
    /// </summary>
    public Judgment RegisterHit(double timingError, float partMultiplier)
    {
        float absError = Mathf.Abs((float)timingError);

        Judgment j;
        float ratio;
        if (absError <= perfectWindow) { j = Judgment.Perfect; ratio = perfectRatio; }
        else if (absError <= greatWindow) { j = Judgment.Great; ratio = greatRatio; }
        else if (absError <= goodWindow) { j = Judgment.Good; ratio = goodRatio; }
        else
        {
            RegisterMiss();
            return Judgment.Miss;
        }

        Combo++;
        if (Combo > MaxCombo) MaxCombo = Combo;

        float comboMultiplier = 1f + Mathf.Min(Combo * comboBonusPerHit, comboBonusMax);
        int gained = Mathf.RoundToInt(baseScore * ratio * partMultiplier * comboMultiplier);
        Score += gained;

        UpdateScoreUI();
        UpdateComboUI();
        ShowJudgment(JudgmentLabel(j), JudgmentColor(j));

        Debug.Log($"[Score] {j} ズレ{timingError * 1000:F0}ms 部位x{partMultiplier} コンボx{comboMultiplier:F2} → +{gained}点（計{Score}）");

        // 較正助け：8ヒットごとに平均ズレを出す。+なら「遅い」＝inputLatencyを増やすと0に寄る
        timingErrorSum += timingError;
        timingErrorSamples++;
        if (timingErrorSamples >= 8)
        {
            double avgMs = timingErrorSum / timingErrorSamples * 1000.0;
            Debug.Log($"[Score] 直近{timingErrorSamples}ヒットの平均ズレ {avgMs:F0}ms" +
                      $"（+は遅い→inputLatencyを {avgMs / 1000.0:F3}s ぶん増やすと合う。現在 {inputLatency:F3}s）");
            timingErrorSum = 0;
            timingErrorSamples = 0;
        }

        return j;
    }

    /// <summary>時間超過や範囲外ヒットのMISS。コンボが切れる。</summary>
    public void RegisterMiss()
    {
        Combo = 0;
        UpdateComboUI();
        ShowJudgment("MISS", missColor);
    }

    /// <summary>とげボール接触。減点してコンボも切れる。画面を赤くフラッシュ。</summary>
    public void RegisterBomb(int penalty)
    {
        Score -= penalty;
        if (Score < 0) Score = 0;
        Combo = 0;
        UpdateScoreUI();
        UpdateComboUI();
        ShowJudgment("BOMB!", bombColor);

        // 画面全体を一瞬赤く（文字が見えなくても「やられた」と分かる）
        if (DamageFlash.Instance != null)
        {
            DamageFlash.Instance.Flash(bombColor);
        }
    }

    // ---------- 表示まわり ----------

    string JudgmentLabel(Judgment j) => j switch
    {
        Judgment.Perfect => "PERFECT",
        Judgment.Great => "GREAT",
        Judgment.Good => "GOOD",
        _ => "MISS",
    };

    Color JudgmentColor(Judgment j) => j switch
    {
        Judgment.Perfect => perfectColor,
        Judgment.Great => greatColor,
        Judgment.Good => goodColor,
        _ => missColor,
    };

    void UpdateScoreUI() => SetTexts(scoreTexts, "Score: " + Score);

    void UpdateComboUI()
    {
        // 2コンボ未満は表示しない（1コンボ表示はうるさいだけ）
        SetTexts(comboTexts, Combo >= 2 ? Combo + " COMBO" : "");
    }

    void ShowJudgment(string text, Color color)
    {
        if (judgmentTexts == null || judgmentTexts.Length == 0) return;

        foreach (TMP_Text t in judgmentTexts)
        {
            if (t == null) continue;
            t.text = text;
            t.color = color;
            t.alpha = 1f;
        }

        if (judgmentAnim != null) StopCoroutine(judgmentAnim);
        judgmentAnim = StartCoroutine(JudgmentPop());
    }

    /// <summary>判定文字のポップ＋フェードアウト（カウントダウンと同じ気持ちよさで）</summary>
    IEnumerator JudgmentPop()
    {
        const float popTime = 0.12f;
        const float holdTime = 0.35f;
        const float fadeTime = 0.25f;

        float e = 0f;
        while (e < popTime + holdTime + fadeTime)
        {
            e += Time.deltaTime;

            float scale = 1f;
            if (e < popTime)
            {
                float k = e / popTime;
                float ease = 1f - (1f - k) * (1f - k);
                scale = Mathf.Lerp(1.35f, 1f, ease);
            }

            float alpha = 1f;
            if (e > popTime + holdTime)
            {
                alpha = 1f - Mathf.Clamp01((e - popTime - holdTime) / fadeTime);
            }

            foreach (TMP_Text t in judgmentTexts)
            {
                if (t == null) continue;
                t.transform.localScale = Vector3.one * scale;
                t.alpha = alpha;
            }
            yield return null;
        }

        foreach (TMP_Text t in judgmentTexts)
        {
            if (t == null) continue;
            t.transform.localScale = Vector3.one;
            t.text = "";
            t.alpha = 1f;
        }
    }

    void SetTexts(TMP_Text[] targets, string text)
    {
        if (targets == null) return;
        foreach (TMP_Text t in targets)
        {
            if (t != null) t.text = text;
        }
    }
}
