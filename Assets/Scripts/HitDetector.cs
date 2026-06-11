using UnityEngine;
using TMPro;

public class HitDetector : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    private static int score = 0; // 両手で点数を共有するためにstaticにします

    [Header("ヒット時に出すエフェクト")]
    public GameObject hitEffectPrefab;

    void Start()
    {
        // ゲーム開始時に点数を表示
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }
    }

    // Is Triggerがオンになっている物体に触れた瞬間に呼ばれる処理
    void OnTriggerEnter(Collider other)
    {
        // もし触れた相手のタグが「Target」だったら
        if (other.CompareTag("Target"))
        {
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
                scoreText.text = "Score: " + score; // 画面の文字を更新
            }
        }
    }
}