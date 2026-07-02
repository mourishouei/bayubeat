using UnityEngine;

/// <summary>
/// 「触ると減点」のとげとげボール用マーカー。
/// このコンポーネントが付いているノーツはボム扱い。
/// 判定側(HitDetector)は GetComponentInParent&lt;BombNote&gt;() の有無で通常ノーツと区別する。
///
/// 減点量・エフェクト・音はボム自身が持つ。
/// （HitDetectorは体の部位ごとに大量に付いているため、そちらに設定を増やすと
/// 　全部位への割り当てが必要になる。ボム側に持たせればプレハブ1か所で済む）
/// </summary>
public class BombNote : MonoBehaviour
{
    [Tooltip("触ったときに引く点数（正の数で書く）")]
    public int penalty = 300;

    [Tooltip("触れたときに出すエフェクト（任意。未設定なら何も出ない）")]
    public GameObject explodeEffectPrefab;

    [Tooltip("触れたときに鳴らす音（任意。未設定なら鳴らない）")]
    public AudioClip explodeSound;
}
