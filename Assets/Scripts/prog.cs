using UnityEngine;

public class prog : MonoBehaviour
{
    public float speed = 5.0f;
    public float destroyDistance = 30.0f;
    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;

        // ▼▼▼ 色をランダムに変える処理（ここを追加） ▼▼▼
        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            // 彩度と明度が高め（鮮やか）な色をランダムに出して塗る
            rend.material.color = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
        }
        // ▲▲▲ ここまで ▲▲▲
    }

    void Update()
    {
        // 前に飛ぶ
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // 飛んだ距離を計算
        float distance = Vector3.Distance(startPosition, transform.position);

        // 一定距離を過ぎたら削除
        if (distance > destroyDistance)
        {
            Destroy(gameObject);
        }
    }
}