using UnityEngine;

/// <summary>
/// 体の部位（手・足・頭）に付ける当たり判定。
/// ノーツに触れたら、タイミングのズレを ScoreManager に渡して
/// PERFECT/GREAT/GOOD/MISS の判定と加点をしてもらう。
///
/// 部位ごとのボーナス倍率は partMultiplier で設定する（ポスター仕様）。
/// 例: 手=1.0 / 足=1.5 / 頭=2.0 （狙いにくい部位ほど高く）
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class HitDetector : MonoBehaviour
{
    [Header("この部位のボーナス倍率（手1.0 / 足1.5 / 頭2.0 など）")]
    public float partMultiplier = 1.0f;

    [Header("ボム専用の部位（胴体など）")]
    [Tooltip("ONにすると通常ノーツは無視し、とげとげボール(BombNote)にだけ反応する。\n" +
             "胴体・腰など「狙って当てる」部位ではない場所に付けて、\n" +
             "体の広い範囲でボムを避けさせる（触れたら減点）用途に使う")]
    public bool bombOnly = false;

    [Header("ヒット時に出すエフェクト（判定ごとに大きさ・色が変わる）")]
    public GameObject hitEffectPrefab;
    [Tooltip("PERFECT時のエフェクト倍率。派手に（ポスター仕様）")]
    public float perfectEffectScale = 2.5f;
    [Tooltip("GREAT時のエフェクト倍率")]
    public float greatEffectScale = 1.6f;
    [Tooltip("GOOD時のエフェクト倍率。控えめ")]
    public float goodEffectScale = 1.0f;

    [Header("PERFECT時のご褒美演出")]
    [Tooltip("PERFECTのとき、光の破片を視聴者側へ飛ばす。\n判定点は画面面より手前なので、立体視ディスプレイで一番飛び出して見える瞬間になる")]
    public bool perfectPopOutBurst = true;

    [Header("ヒットと判定する部位の最低速度")]
    public float minHitVelocity = 0.25f; //しっかり振った時だけ反応するようにシビアめ(0.25f)に設定

    [Header("ヒット判定の速度バッファ設定（mocopi遅延・パケット飛び対策）")]
    [Tooltip("直近何秒間のピーク速度（最大速度）をヒット判定に用いるか。\nmocopiの50Hz非同期通信スキップ（約20ms）による瞬間的な速度0を防ぎつつ、過去の勢いが残りすぎないよう短め(0.06秒)に設定")]
    public float peakWindowSeconds = 0.06f;

    [Header("ヒット時に鳴らす音")]
    public AudioClip hitSound;
    private AudioSource audioSource;

    private Vector3 previousPosition;
    private Vector3 currentVelocity;

    private struct SpeedSample
    {
        public float speed;
        public float time;
    }
    private readonly SpeedSample[] speedBuffer = new SpeedSample[20];
    private int bufferIndex = 0;

    void Start()
    {
        // ▼ 自分の体についているスピーカーを取得。無ければ自動で付ける
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // 位置の初期化
        previousPosition = transform.position;
    }

    void Update()
    {
        // 前のフレームからの移動距離と時間から、現在の部位の瞬間速度を計算する
        Vector3 instantVelocity = (transform.position - previousPosition) / Time.deltaTime;
        previousPosition = transform.position;

        currentVelocity = instantVelocity;

        // 過去 peakWindowSeconds 秒間のピーク速度用バッファに記録
        speedBuffer[bufferIndex] = new SpeedSample { speed = instantVelocity.magnitude, time = Time.time };
        bufferIndex = (bufferIndex + 1) % speedBuffer.Length;
    }

    /// <summary>
    /// 直近 peakWindowSeconds（デフォルト0.15秒）間における最大速度（ピーク速度）を取得する。
    /// mocopiのパケット飛び（瞬間的なフレームの速度0）や打撃頂点での減速を吸収して安定した判定を行う。
    /// </summary>
    private float GetPeakSpeed()
    {
        float peak = 0f;
        float currentTime = Time.time;
        for (int i = 0; i < speedBuffer.Length; i++)
        {
            // peakWindowSeconds 以内のサンプルの中で最大値を探す
            if (currentTime - speedBuffer[i].time <= peakWindowSeconds)
            {
                if (speedBuffer[i].speed > peak)
                {
                    peak = speedBuffer[i].speed;
                }
            }
        }
        return peak;
    }

    void OnTriggerEnter(Collider other)
    {
        TryHitNote(other);
    }

    void OnTriggerStay(Collider other)
    {
        TryHitNote(other);
    }

    void TryHitNote(Collider other)
    {
        if (!other.CompareTag("Target")) return;

        // ▼ とげとげボール（ボム）かどうかを最初に調べる
        // 子のモデル側のコライダーに当たっても拾えるよう、親までさかのぼって探す
        BombNote bomb = other.GetComponentInParent<BombNote>();
        if (bomb != null)
        {
            HitBomb(bomb, other);
            return; // ボムを処理したら、通常の加点処理には進まない
        }

        // ボム専用部位は通常ノーツに一切反応しない（判定もエフェクトも出さず素通りさせる）
        if (bombOnly) return;

        // 部位のピーク速度が設定した最低速度未満（そっと触れただけ）ならヒット判定にしない
        // 瞬間速度(currentVelocity.magnitude)ではなくGetPeakSpeed()を使うことで、
        // mocopiのパケット飛びによる瞬間的な速度0やスイング頂点での減速を吸収する
        float partSpeed = GetPeakSpeed();
        if (partSpeed < minHitVelocity)
        {
            return;
        }

        // ▼ タイミング判定。譜面再生中のノーツは NoteInfo に判定時刻を持っている
        NoteInfo info = other.GetComponentInParent<NoteInfo>();
        double timingError = 0.0;

        if (info != null && Conductor.Instance != null && Conductor.Instance.IsPlaying)
        {
            if (info.Judged) return; // すでにMISS確定済みなどは二重処理しない

            // mocopiの入力遅延を見越して判定時刻を巻き戻す（遅れて届いた接触を「今」の判定として扱う）
            double inputLatency = (ScoreManager.Instance != null) ? ScoreManager.Instance.inputLatency : 0.0;
            timingError = (Conductor.Instance.SongPosition - inputLatency) - info.targetTime;

            // 早すぎる接触（GOODの範囲にすら入っていない）は無視してノーツを残す。
            // 判定時刻が近づいてから触り直せばちゃんと判定される
            float goodWindow = (ScoreManager.Instance != null) ? ScoreManager.Instance.GoodWindow : 0.1f;
            if (timingError < -goodWindow)
            {
                return;
            }

            info.MarkJudged();
        }

        // 判定と加点はScoreManagerに任せる（無いシーンでは満点扱いで鳴らすだけ）
        ScoreManager.Judgment judgment = ScoreManager.Judgment.Perfect;
        if (ScoreManager.Instance != null)
        {
            judgment = ScoreManager.Instance.RegisterHit(timingError, partMultiplier);
        }

        // ヒットエフェクト（判定ごとに大きさ・色を変えて爽快感を出す）
        SpawnHitEffect(judgment, other.transform.position);

        // ▼ 的を消す前に音を鳴らす！
        if (audioSource != null && hitSound != null && judgment != ScoreManager.Judgment.Miss)
        {
            audioSource.PlayOneShot(hitSound);
        }

        // ノーツ本体を消す（NoteInfoがルートに付いているのでルートごと）
        Destroy(info != null ? info.gameObject : other.gameObject);
    }

    /// <summary>
    /// 判定に応じて大きさ・色を変えたヒットエフェクトを出す。
    /// 色はScoreManagerの判定色（perfect/great/good）を流用して統一感を出す。
    /// PERFECT=大きく金色、GREAT=中くらい緑、GOOD=控えめ青。
    /// </summary>
    void SpawnHitEffect(ScoreManager.Judgment judgment, Vector3 pos)
    {
        // PERFECTのご褒美：光の破片が画面から手前へ飛び出す（プレハブ不要のコード生成）
        if (perfectPopOutBurst && judgment == ScoreManager.Judgment.Perfect)
        {
            PopOutBurst.Spawn(pos, EffectColor(judgment));
        }

        if (hitEffectPrefab == null || judgment == ScoreManager.Judgment.Miss) return;

        GameObject effect = Instantiate(hitEffectPrefab, pos, Quaternion.identity);

        float scale = judgment switch
        {
            ScoreManager.Judgment.Perfect => perfectEffectScale,
            ScoreManager.Judgment.Great => greatEffectScale,
            _ => goodEffectScale,
        };
        effect.transform.localScale *= scale;

        // 判定色でパーティクルを染める（無ければRendererの色を変える）
        Color tint = EffectColor(judgment);
        ParticleSystem ps = effect.GetComponentInChildren<ParticleSystem>();
        if (ps != null)
        {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = tint;
        }
        else
        {
            Renderer rend = effect.GetComponentInChildren<Renderer>();
            if (rend != null) rend.material.color = tint;
        }

        Destroy(effect, 1.0f);
    }

    /// <summary>判定に対応する色をScoreManagerから取得する。</summary>
    Color EffectColor(ScoreManager.Judgment judgment)
    {
        if (ScoreManager.Instance == null) return Color.white;
        return judgment switch
        {
            ScoreManager.Judgment.Perfect => ScoreManager.Instance.perfectColor,
            ScoreManager.Judgment.Great => ScoreManager.Instance.greatColor,
            _ => ScoreManager.Instance.goodColor,
        };
    }

    /// <summary>
    /// とげとげボールに触れてしまったときの処理。
    /// 通常ノーツと違い「そっと触れてもアウト」なので速度チェックはしない。
    /// （速度チェックを通すと、体を止めておけば絶対に減点されず、避ける意味が無くなるため）
    /// </summary>
    void HitBomb(BombNote bomb, Collider other)
    {
        // ボム用のエフェクト（BombNote側に設定があれば出す）
        if (bomb.explodeEffectPrefab != null)
        {
            GameObject effect = Instantiate(bomb.explodeEffectPrefab, other.transform.position, Quaternion.identity);
            Destroy(effect, 1.0f);
        }

        // ボム用の音（BombNote側に設定があれば鳴らす）
        if (audioSource != null && bomb.explodeSound != null)
        {
            audioSource.PlayOneShot(bomb.explodeSound);
        }

        // ボム本体を消して減点（コンボも切れる）
        Destroy(bomb.gameObject); // ルートごと消す（otherが子のコライダーでも全体が消える）
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.RegisterBomb(bomb.penalty);
        }

        Debug.Log($"[HitDetector] ボムに接触！ -{bomb.penalty}点");
    }
}
