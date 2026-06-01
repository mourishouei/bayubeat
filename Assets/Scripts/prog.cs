using UnityEngine;

public class prog : MonoBehaviour
{
    public float speed = 5.0f;
    public float destroyDistance = 20.0f; // 消えるまでの距離
    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            transform.LookAt(mainCamera.transform);
        }
    }

    void Update()
    {
        // 前に飛ぶ
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // 飛んだ距離を計算
        float distance = Vector3.Distance(startPosition, transform.position);

        // 一定距離を過ぎたら、この物体(gameObject)をゲームの世界から削除する
        if (distance > destroyDistance)
        {
            Destroy(gameObject);
        }
    }
}