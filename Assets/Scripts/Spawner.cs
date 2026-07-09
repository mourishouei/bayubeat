using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("出現させるオブジェクトのプレハブ")]
    public GameObject[] prefabs;

    [Header("グリッド設定")]
    [Tooltip("グリッドの中心と基準方向を定義します。未設定の場合はこのオブジェクト自身が基準になります。")]
    public Transform gridCenter;
    [Tooltip("グリッドの水平方向の間隔")]
    public float gridSpacingX = 1.5f;
    [Tooltip("グリッドの垂直方向の間隔")]
    public float gridSpacingY = 1.5f;

    [Header("通常時のスポーン間隔")]
    public float spawnInterval = 2.0f;
    
    [Header("Debug Settings")]
    public bool isDebugMode = false;       // デバッグモードの切り替えスイッチ
    public float debugSpawnInterval = 0.2f; // デバッグ時の連続スポーン間隔

    private float timer = 0f;
    private Vector3[] calculatedSpawnPositions;
    private Quaternion spawnRotation;

    void Awake()
    {
        // グリッドの位置と向きを計算して保持しておく
        CalculateGrid();
    }

    void Update()
    {
        // プレハブが未設定、またはスポーン位置が計算できていない場合は処理を中断
        if (prefabs == null || prefabs.Length == 0 || calculatedSpawnPositions == null || calculatedSpawnPositions.Length == 0)
        {
            return;
        }

        timer += Time.deltaTime;

        // デバッグモードがオンの場合はデバッグ用の間隔を、オフの場合は通常の間隔を使用
        float currentInterval = isDebugMode ? debugSpawnInterval : spawnInterval;

        if (timer > currentInterval)
        {
            // 出現させるプレハブをランダムに選ぶ
            int prefabIndex = Random.Range(0, prefabs.Length);
            GameObject selectedPrefab = prefabs[prefabIndex];

            // デバッグモードなら中央(インデックス4)から、通常なら9マスからランダムに選ぶ
            int spawnIndex = isDebugMode ? 4 : Random.Range(0, calculatedSpawnPositions.Length);
            Vector3 spawnPosition = calculatedSpawnPositions[spawnIndex];

            // 計算済みの位置と向きでプレハブを出現させる
            Instantiate(selectedPrefab, spawnPosition, spawnRotation);

            timer = 0f;
        }
    }

    /// <summary>
    /// グリッド設定に基づいて、9つのスポーン位置と向きを計算します。
    /// </summary>
    void CalculateGrid()
    {
        // グリッドの中心を設定 (未設定ならこのスクリプトがアタッチされているオブジェクト自身)
        Transform center = (gridCenter != null) ? gridCenter : transform;
        
        calculatedSpawnPositions = new Vector3[9];
        spawnRotation = center.rotation;
        int index = 0;

        // 3x3のグリッドを生成 (Y: 1, 0, -1 / X: -1, 0, 1)
        for (int y = 1; y >= -1; y--)
        {
            for (int x = -1; x <= 1; x++)
            {
                // 中心からの相対位置を、中心オブジェクトの向きを考慮して計算
                Vector3 offset = (center.right * x * gridSpacingX) + (center.up * y * gridSpacingY);
                calculatedSpawnPositions[index] = center.position + offset;
                index++;
            }
        }
    }

    // エディタ上でグリッドを視覚的に確認するためのGizmo描画
    void OnDrawGizmosSelected()
    {
        // Awakeと同じロジックで一時的に位置を計算して表示
        Transform center = (gridCenter != null) ? gridCenter : transform;
        Gizmos.color = Color.cyan;

        for (int y = 1; y >= -1; y--)
        {
            for (int x = -1; x <= 1; x++)
            {
                Vector3 offset = (center.right * x * gridSpacingX) + (center.up * y * gridSpacingY);
                Gizmos.DrawSphere(center.position + offset, 0.1f);
            }
        }
    }
}