using UnityEngine;
using UnityEngine.InputSystem; // 新しいInput Systemを使うために追加

public class EffectTester : MonoBehaviour
{
    [Header("テストしたいエフェクトのプレハブ")]
    public GameObject effectPrefab;

    void Update()
    {
        // 新しいInput Systemでスペースキーが押された瞬間を判定
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (effectPrefab != null)
            {
                // エフェクトを生成（場所はこのスクリプトが付いているオブジェクトの位置）
                GameObject effect = Instantiate(effectPrefab, transform.position, Quaternion.identity);
                
                // 1秒後にエフェクトを自動削除（パーティクルの長さに合わせて調整してください）
                Destroy(effect, 1.0f);
                
                Debug.Log("エフェクトを生成しました！");
            }
            else
            {
                Debug.LogWarning("エフェクトのプレハブがInspectorで設定されていません。");
            }
        }
    }
}