using UnityEngine;

/// <summary>
/// カメラに付ける軽量ブルーム（ネオン発光の「にじみ」を作る）。
/// StereoRigがPlay時に左右カメラへ自動で付けるので、手動で付ける必要はない。
///
/// 仕組み：しきい値より明るい部分を半解像度バッファに抜き出し、
/// ガウスぼかしを数回かけて元画像に加算する（Hidden/BayuBeat/Bloomの4パスを使用）。
/// 左右のカメラそれぞれで独立に掛かるため、立体視でも破綻しない。
///
/// 発光(_EmissionColor)の強いノーツ・リング・塵だけが光ってにじみ、
/// 暗い背景とのコントラストでネオン感が大きく増す。
/// </summary>
[RequireComponent(typeof(Camera))]
public class StereoBloom : MonoBehaviour
{
    [Tooltip("この明るさを超えた部分だけが光る。下げるほど全体がにじむ")]
    [Range(0f, 2f)]
    public float threshold = 0.9f;

    [Tooltip("にじみの強さ")]
    [Range(0f, 3f)]
    public float intensity = 0.8f;

    [Tooltip("ぼかしの回数。増やすほど光が大きく柔らかく広がる（負荷も少し増える）")]
    [Range(1, 4)]
    public int blurIterations = 2;

    [Tooltip("ブルームを処理する解像度の縮小率。4なら縦横1/4（画素数1/16）で処理する。\nぼかしはどうせボケるので大きく縮めても見た目がほぼ変わらず、GPU負荷が激減する。\n2=高品質・重い / 4=推奨 / 8=最軽量（細い光がちらつく場合あり）")]
    [Range(2, 8)]
    public int downsample = 4;

    private Material mat;

    void OnEnable()
    {
        // Resourcesフォルダに置いたシェーダなのでビルドにも必ず含まれる
        Shader shader = Shader.Find("Hidden/BayuBeat/Bloom");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning("[StereoBloom] ブルーム用シェーダが見つからないため無効化します。");
            enabled = false;
            return;
        }
        mat = new Material(shader) { hideFlags = HideFlags.DontSave };
    }

    void OnDisable()
    {
        if (mat != null)
        {
            DestroyImmediate(mat);
            mat = null;
        }
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null)
        {
            Graphics.Blit(src, dst);
            return;
        }

        // 縮小バッファで処理する（ぼかしは低解像度の方が速く、むしろ柔らかく広がる）
        int w = Mathf.Max(1, src.width / downsample);
        int h = Mathf.Max(1, src.height / downsample);

        // 明部抽出
        RenderTexture cur = RenderTexture.GetTemporary(w, h, 0, src.format);
        mat.SetFloat("_Threshold", threshold);
        Graphics.Blit(src, cur, mat, 0);

        // 横→縦のぼかしを繰り返す。回を追うごとに幅を広げて滑らかな減衰を作る
        for (int i = 0; i < blurIterations; i++)
        {
            mat.SetFloat("_BlurSize", 1f + i);

            RenderTexture tmp = RenderTexture.GetTemporary(w, h, 0, src.format);
            Graphics.Blit(cur, tmp, mat, 1);
            RenderTexture.ReleaseTemporary(cur);

            cur = RenderTexture.GetTemporary(w, h, 0, src.format);
            Graphics.Blit(tmp, cur, mat, 2);
            RenderTexture.ReleaseTemporary(tmp);
        }

        // 元画像に加算合成
        mat.SetTexture("_BloomTex", cur);
        mat.SetFloat("_Intensity", intensity);
        Graphics.Blit(src, dst, mat, 3);
        RenderTexture.ReleaseTemporary(cur);
    }
}
