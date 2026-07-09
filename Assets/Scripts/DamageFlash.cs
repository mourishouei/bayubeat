using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ダメージ（ボム接触など）のとき、画面全体を一瞬赤くフラッシュさせる。
/// 文字が無くても「ミスした」ことが直感的に伝わるようにするためのもの。
///
/// フルスクリーンのオーバーレイをコードで自動生成するので、シーンに手で
/// UIを置く必要はない。ScoreManagerがInstance経由で Flash() を呼ぶ。
/// （ScoreManager側が起動時に自動でこのコンポーネントを付けるので、
/// 　通常はシーンに手で追加する必要もない）
/// </summary>
public class DamageFlash : MonoBehaviour
{
    public static DamageFlash Instance { get; private set; }

    [Tooltip("フラッシュの最大の濃さ（0〜1）")]
    public float maxAlpha = 0.45f;
    [Tooltip("フラッシュが消えるまでの秒数")]
    public float fadeSeconds = 0.4f;

    private Image flashImage;
    private Coroutine routine;

    void Awake()
    {
        Instance = this;
        CreateOverlay();
    }

    /// <summary>両目にまたがる全画面の赤い板をコードで作る。</summary>
    void CreateOverlay()
    {
        GameObject canvasGo = new GameObject("DamageFlashCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // 何より前面に

        GameObject imgGo = new GameObject("FlashImage");
        imgGo.transform.SetParent(canvasGo.transform, false);
        flashImage = imgGo.AddComponent<Image>();
        flashImage.raycastTarget = false; // クリックを邪魔しない

        RectTransform rt = flashImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        flashImage.color = new Color(1f, 0f, 0f, 0f); // 最初は透明
    }

    /// <summary>指定色で一瞬フラッシュして、すっと消える。</summary>
    public void Flash(Color color)
    {
        if (flashImage == null) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(FlashRoutine(color));
    }

    IEnumerator FlashRoutine(Color color)
    {
        float e = 0f;
        while (e < fadeSeconds)
        {
            e += Time.unscaledDeltaTime; // 一時停止中でも動くように
            float a = maxAlpha * (1f - e / fadeSeconds);
            flashImage.color = new Color(color.r, color.g, color.b, a);
            yield return null;
        }
        flashImage.color = new Color(color.r, color.g, color.b, 0f);
    }
}
