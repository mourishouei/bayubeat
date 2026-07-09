using UnityEngine;

/// <summary>
/// 加算合成用の「柔らかい光点」テクスチャとマテリアルの共有キャッシュ。
/// DepthSceneryの塵・ノーツの床影(NoteShadow)・PERFECTの破片(PopOutBurst)で使い回す。
/// アセット不要（実行時に生成）。色は各利用側が頂点色やMaterialPropertyBlockで個別に付ける。
/// </summary>
public static class NeonDot
{
    static Texture2D texture;
    static Material sharedMaterial;

    /// <summary>中心が明るく縁へ柔らかく消える光点テクスチャ。</summary>
    public static Texture2D Texture
    {
        get
        {
            if (texture == null)
            {
                const int size = 32;
                texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "NeonDot",
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
                float center = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                        float a = Mathf.Clamp01(1f - d);
                        a *= a; // 2乗して中心の光を締め、縁を柔らかく
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                texture.Apply();
            }
            return texture;
        }
    }

    /// <summary>光点テクスチャ付きの加算マテリアル（共有）。パーティクルの色は頂点色が乗る。</summary>
    public static Material SharedMaterial
    {
        get
        {
            if (sharedMaterial == null)
            {
                sharedMaterial = new Material(Shader.Find("Legacy Shaders/Particles/Additive"))
                {
                    name = "NeonDotAdditive",
                    mainTexture = Texture,
                    hideFlags = HideFlags.DontSave,
                };
            }
            return sharedMaterial;
        }
    }
}
