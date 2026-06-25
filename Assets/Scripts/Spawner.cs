using UnityEngine;

public class Spawner : MonoBehaviour
{
    public GameObject[] prefabs;
    public float spawnInterval = 2.0f; 
    public float spawnRangeX = 5.0f; 
    
    [Header("Debug Settings")]
    public bool isDebugMode = false;       // デバッグモードの切り替えスイッチ
    public float debugSpawnInterval = 0.2f; // デバッグ時の連続スポーン間隔

    private float timer = 0f;

    void Update()
    {
        // ▼▼▼ 追加：安全装置 ▼▼▼
        // 「もし弾（prefabs）が設定されていなかったら、ここで処理を止める！」
        if (prefabs == null || prefabs.Length == 0)
        {
            return;
        }
        // ▲▲▲ 追加ここまで ▲▲▲

        timer += Time.deltaTime;

        // デバッグモードがオンの場合はデバッグ用の間隔を、オフの場合は通常の間隔を使用
        float currentInterval = isDebugMode ? debugSpawnInterval : spawnInterval;

        if (timer > currentInterval)
        {
            int randomIndex = Random.Range(0, prefabs.Length);
            GameObject selectedPrefab = prefabs[randomIndex];

            // デバッグモードなら真正面（0f）、通常ならランダムなX座標を計算
            float currentX = isDebugMode ? 0f : Random.Range(-spawnRangeX, spawnRangeX);
            Vector3 spawnPosition = transform.position + new Vector3(currentX, 0, 0);

            Instantiate(selectedPrefab, spawnPosition, transform.rotation);

            timer = 0f;
        }
    }
}