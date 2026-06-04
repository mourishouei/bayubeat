using UnityEngine;

public class prog : MonoBehaviour
{
    public float speed = 5.0f;
    public float destroyDistance = 30.0f; // 少し長めに設定しておくのがおすすめ
    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
        // ※ LookAtを削除して、出現した向きのまま飛ぶようにしました
    }

    void Update()
    {
        // 前にまっすぐ飛ぶ
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        float distance = Vector3.Distance(startPosition, transform.position);

        if (distance > destroyDistance)
        {
            Destroy(gameObject);
        }
    }
}