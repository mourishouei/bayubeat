using UnityEngine;

public class prog : MonoBehaviour
{
    public float speed = 5.0f;
    public float destroyDistance = 30.0f;

    [Tooltip("自己発光の強さ。暗い背景でネオンのように光らせる。0で発光なし。Bloomを入れるとさらに光る")]
    public float emissionIntensity = 1.5f;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;

        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            // 彩度・明度が高め（鮮やか）な色をランダムに出して塗る
            Color c = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
            rend.material.color = c;

            // 同じ色で自己発光させてネオン風に（暗い背景で映える）
            if (emissionIntensity > 0f)
            {
                rend.material.EnableKeyword("_EMISSION");
                rend.material.SetColor("_EmissionColor", c * emissionIntensity);
            }
        }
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