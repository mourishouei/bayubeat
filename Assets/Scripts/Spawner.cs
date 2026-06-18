using UnityEngine;

public class Spawner : MonoBehaviour
{
    public GameObject[] prefabs;
    public float spawnInterval = 2.0f; 
    public float spawnRangeX = 5.0f; 
    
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

        if (timer > spawnInterval)
        {
            int randomIndex = Random.Range(0, prefabs.Length);
            GameObject selectedPrefab = prefabs[randomIndex];

            float randomX = Random.Range(-spawnRangeX, spawnRangeX);
            Vector3 spawnPosition = transform.position + new Vector3(randomX, 0, 0);

            Instantiate(selectedPrefab, spawnPosition, transform.rotation);

            timer = 0f;
        }
    }
}