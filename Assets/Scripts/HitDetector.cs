using UnityEngine;
using TMPro;

public class HitDetector : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    private static int score = 0; 

    // ▼▼▼ 音のための追加パーツ ▼▼▼
    public AudioClip hitSound;       // 鳴らしたい音データ（カセットテープ）
    private AudioSource audioSource; // 音を再生するスピーカー本体

    void Start()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + score;
        }

        // ゲーム開始時に、自分の手についているスピーカーを取得しておく
        audioSource = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Target"))
        {
            Destroy(other.gameObject); 
            score += 100; 
            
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