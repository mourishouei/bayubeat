using UnityEngine;
using TMPro;

public class HitDetector : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    private static int score = 0; 

    // ▼▼▼ 音のための追加パーツ ▼▼▼
    public AudioClip hitSound;       // 鳴らしたい音データ（カセットテープ）
    private AudioSource audioSource; // 音を再生するスピーカー本体

    [Header("ヒットと判定する部位の最低速度")]
    public float minHitVelocity = 0.2f; //腕を振った時の速度は大体こんくらい。

    private Vector3 previousPosition;
    private Vector3 currentVelocity;

    void Start()
    {

        // static変数はシーンをまたいでも値が保持されるため、
        // ゲーム開始時にスコアが前回のままにならないようリセットします
        // （両手にスクリプトがある場合2回呼ばれますが、0に戻すだけなので問題ありません）
        if (score != 0)
        {
            score = 0;
        }

        // ゲーム開始時に点数を表示

        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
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

            Destroy(other.gameObject); // 飛んできた物体を消す
            score += 100; // 100点プラスする
            
            if (scoreText != null)
            {
                scoreText.text = "Score: " + score; 
            }

            // ▼▼▼ ターゲットに当たったら音を鳴らす ▼▼▼
            if (audioSource != null && hitSound != null)
            {
                // PlayOneShotを使うと、連続で叩いても音が途切れず重なって再生されます！
                audioSource.PlayOneShot(hitSound);
            }
        }
    }
}