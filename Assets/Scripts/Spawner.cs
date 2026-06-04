using UnityEngine;

public class Spawner : MonoBehaviour
{
    public GameObject[] prefabs;
    public float spawnInterval = 2.0f; // 出現ペース（秒）
    
    // ▼ 追加：左右にどれくらいばらけさせるかの範囲
    public float spawnRangeX = 5.0f; 
    
    private float timer = 0f;

    void Update()
    {
        timer += Time.deltaTime;

        if (timer > spawnInterval)
        {
            int randomIndex = Random.Range(0, prefabs.Length);
            GameObject selectedPrefab = prefabs[randomIndex];

            // ▼ 変更：X軸（左右）にランダムな数値を足して出現位置をずらす
            float randomX = Random.Range(-spawnRangeX, spawnRangeX);
            Vector3 spawnPosition = transform.position + new Vector3(randomX, 0, 0);

            Instantiate(selectedPrefab, spawnPosition, transform.rotation);

            timer = 0f;
        }
    }
}