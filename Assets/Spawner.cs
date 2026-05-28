using UnityEngine;

public class Spawner : MonoBehaviour
{
    // 飛ばしたい色々なプレハブを登録するリスト（配列）
    public GameObject[] prefabs;
    
    // 次の物体が飛んでくるまでの時間（秒）
    public float spawnInterval = 2.0f;
    
    private float timer = 0f;

    void Update()
    {
        // 毎フレームの時間を足してタイマーを進める
        timer += Time.deltaTime;

        // タイマーが設定時間を超えたら
        if (timer > spawnInterval)
        {
            // 登録されたプレハブの中からランダムに1つ選ぶ
            int randomIndex = Random.Range(0, prefabs.Length);
            GameObject selectedPrefab = prefabs[randomIndex];

            // このSpawnerがある位置に、選んだ物体を生成（Instantiate）する
            Instantiate(selectedPrefab, transform.position, transform.rotation);

            // タイマーを0に戻す
            timer = 0f;
        }
    }
}