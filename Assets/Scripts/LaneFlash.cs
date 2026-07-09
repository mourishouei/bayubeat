using UnityEngine;

/// <summary>
/// ノーツ出現時にそのレーンの軌道を一瞬照らす光の筋。
/// 9レーン全部に常設レールを張ると画面がうるさく、細かい繰り返しは
/// 壁紙効果（左右の目が隣のパターンを誤融合）も起こすので、
/// 「ノーツが飛ぶレーンだけ・湧いた瞬間だけ」淡く光らせて道筋を予告する。
///
/// ChartPlayerがSpawnNoteのタイミングでSpawnを呼ぶ。duration秒かけて消える。
/// </summary>
public class LaneFlash : MonoBehaviour
{
    static readonly int TintColorId = Shader.PropertyToID("_TintColor");

    float duration;
    float age;
    Color baseColor;
    MeshRenderer meshRenderer;
    MaterialPropertyBlock block;

    /// <summary>fromからdirectionへlengthぶん伸びる光の筋を出す。colorのアルファが明るさになる。</summary>
    public static void Spawn(Vector3 from, Vector3 direction, float length, Color color, float duration, float thickness = 0.05f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "LaneFlash";
        Destroy(go.GetComponent<Collider>()); // 判定に干渉させない

        go.transform.position = from + direction.normalized * (length * 0.5f);
        go.transform.rotation = Quaternion.LookRotation(direction);
        go.transform.localScale = new Vector3(thickness, thickness, length);

        LaneFlash flash = go.AddComponent<LaneFlash>();
        flash.duration = Mathf.Max(0.05f, duration);
        flash.baseColor = color;
        flash.meshRenderer = go.GetComponent<MeshRenderer>();
        flash.meshRenderer.sharedMaterial = NeonDot.SharedMaterial; // 加算合成の柔らかい光
        flash.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        flash.meshRenderer.receiveShadows = false;
        flash.block = new MaterialPropertyBlock();
        flash.SetAlpha(1f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = Mathf.Clamp01(age / duration);
        if (k >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        SetAlpha(1f - k); // 直線的にスッと消える
    }

    void SetAlpha(float alpha)
    {
        // 共有マテリアルを汚さないよう、色はMaterialPropertyBlockで個別に付ける
        Color c = baseColor;
        c.a = baseColor.a * alpha;
        block.SetColor(TintColorId, c);
        meshRenderer.SetPropertyBlock(block);
    }
}
