using UnityEngine;
using TMPro;

[RequireComponent(typeof(AudioSource))]
public class HitDetector : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    private static int score = 0; 

    [Header("ヒット時に出すエフェクト")]
    public GameObject hitEffectPrefab;

    [Header("この部位でヒットした時の獲得スコア")]
    public int hitScore = 100;

    [Header("ヒットと判定する部位の最低速度")]
    public float minHitVelocity = 0.2f; //腕を振った時の速度は大体こんくらい。

    [Header("ヒット時に鳴らす音")]
    public AudioClip hitSound;
    private AudioSource audioSource;

    private Vector3 previousPosition;
    private Vector3 currentVelocity;

    void Start()
    {
        // static変数はシーンをまたいでも値が保持されるため、
        // ゲーム開始時にスコアが前回のままにならないようリセットします
        if (score != 0)
        {
            score = 0;
        }

        // ゲーム開始時に点数を表示
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }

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
        if (other.CompareTag("Target"))
        {
            // ▼▼▼ 追加：とげとげボール（ボム）かどうかを最初に調べる ▼▼▼
            // 子のモデル側のコライダーに当たっても拾えるよう、親までさかのぼって探す
            BombNote bomb = other.GetComponentInParent<BombNote>();
            if (bomb != null)
            {
                HitBomb(bomb, other);
                return; // ボムを処理したら、通常の加点処理には進まない
            }
            // ▲▲▲ 追加ここまで ▲▲▲

            // 動かしている部位（このスクリプトがついているオブジェクト）の速度の大きさを計算
            float partSpeed = currentVelocity.magnitude;
            
            // デバッグ用に部位の速度をコンソールに表示
            Debug.Log($"ヒット時の部位の速度: {partSpeed}");

            // 部位の速度が設定した最低速度未満（そっと触れただけ）ならヒット判定にしない
            if (partSpeed < minHitVelocity)
            {
                return; // ここで処理を抜ける
            }

            // エフェクトを生成（触れた相手の位置に生成します）
            if (hitEffectPrefab != null)
            {
                GameObject effect = Instantiate(hitEffectPrefab, other.transform.position, Quaternion.identity);
                Destroy(effect, 1.0f); // 1秒後にエフェクトを自動で消す
            }

            // ▼ 的を消す前に音を鳴らす！
            if (audioSource != null && hitSound != null)
            {
                audioSource.PlayOneShot(hitSound);
            }

            Destroy(other.gameObject); // 飛んできた物体を消す
            score += hitScore; // 設定された点数をプラスする
            
            if (scoreText != null)
            {
                scoreText.text = "Score: " + score; 
            }
        }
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

        // ボム本体を消して減点
        Destroy(bomb.gameObject); // ルートごと消す（otherが子のコライダーでも全体が消える）
        score -= bomb.penalty;
        if (score < 0) score = 0; // スコアをマイナスまで行かせたい場合はこの行を消す

        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }

        Debug.Log($"[HitDetector] ボムに接触！ -{bomb.penalty}点");
    }
}
