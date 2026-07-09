using UnityEngine;

/// <summary>
/// ノーツの真下の床に落とす光の目印（ブロブシャドウ）。
/// 床のレール・リングが「奥行きの物差し」になっているので、
/// 影がその物差しのどこにあるかでノーツの距離がひと目で分かる。
/// 宙に浮くノーツを床につなぎ留める、立体視を補強する単眼の奥行き手がかり。
///
/// progが出現時にCreateで生成し、ノーツが消える（ヒット/通過）と自動で消える。
/// 暗い床の上なので「暗い影」ではなく「ノーツと同色の光だまり」として描く。
/// </summary>
public class NoteShadow : MonoBehaviour
{
    static readonly int TintColorId = Shader.PropertyToID("_TintColor");

    Transform target;
    float floorY;
    Color baseColor;
    MeshRenderer meshRenderer;
    MaterialPropertyBlock block;

    /// <summary>ノーツを追いかける床影を作る。colorのアルファが影の濃さになる。</summary>
    public static NoteShadow Create(Transform target, Color color, float floorY, float size)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "NoteShadow";
        Destroy(go.GetComponent<Collider>()); // 判定に干渉させない

        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // 床に寝かせる
        go.transform.localScale = new Vector3(size, size, 1f);

        NoteShadow shadow = go.AddComponent<NoteShadow>();
        shadow.target = target;
        shadow.floorY = floorY;
        shadow.baseColor = color;
        shadow.meshRenderer = go.GetComponent<MeshRenderer>();
        shadow.meshRenderer.sharedMaterial = NeonDot.SharedMaterial;
        shadow.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        shadow.meshRenderer.receiveShadows = false;
        shadow.block = new MaterialPropertyBlock();
        shadow.SetAlpha(1f);
        shadow.Follow();
        return shadow;
    }

    /// <summary>ノーツ側のフェードに合わせて影も薄くする（0〜1）。</summary>
    public void SetAlpha(float alpha)
    {
        // 共有マテリアルを汚さないよう、色はMaterialPropertyBlockで個別に付ける
        Color c = baseColor;
        c.a = baseColor.a * alpha;
        block.SetColor(TintColorId, c);
        meshRenderer.SetPropertyBlock(block);
    }

    void LateUpdate()
    {
        // 追いかける相手（ノーツ）が消えたら自分も消える
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }
        Follow();
    }

    void Follow()
    {
        Vector3 p = target.position;
        transform.position = new Vector3(p.x, floorY + 0.01f, p.z);
    }
}
