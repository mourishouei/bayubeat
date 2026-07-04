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

    [Header("ヒット時に出すエフェクト")]
    public GameObject hitEffectPrefab;
    [Tooltip("PERFECT時はエフェクトをこの倍率で特大表示する（ポスター仕様）")]
    public float perfectEffectScale = 2.5f;

    [Header("ヒットと判定する部位の最低速度")]
    public float minHitVelocity = 0.2f; //腕を振った時の速度は大体こんくらい。

    [Header("ヒット時に鳴らす音")]
    public AudioClip hitSound;
    private AudioSource audioSource;

    private Vector3 previousPosition;
    private Vector3 currentVelocity;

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
        // 前のフレームからの移動距離と時間から、現在の部位の速度を計算する
        currentVelocity = (transform.position - previousPosition) / Time.deltaTime;
        previousPosition = transform.position;
    }

    void OnTriggerEnter(Collider other)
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

        // 部位の速度が設定した最低速度未満（そっと触れただけ）ならヒット判定にしない
        float partSpeed = currentVelocity.magnitude;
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

            timingError = Conductor.Instance.SongPosition - info.targetTime;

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

        // エフェクト。PERFECTだけ特大（ポスター仕様）
        if (hitEffectPrefab != null && judgment != ScoreManager.Judgment.Miss)
        {
            GameObject effect = Instantiate(hitEffectPrefab, other.transform.position, Quaternion.identity);
            if (judgment == ScoreManager.Judgment.Perfect)
            {
                effect.transform.localScale *= perfectEffectScale;
            }
            Destroy(effect, 1.0f);
        }

        // ▼ 的を消す前に音を鳴らす！
        if (audioSource != null && hitSound != null && judgment != ScoreManager.Judgment.Miss)
        {
            audioSource.PlayOneShot(hitSound);
        }

        // ノーツ本体を消す（NoteInfoがルートに付いているのでルートごと）
        Destroy(info != null ? info.gameObject : other.gameObject);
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
