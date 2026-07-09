using UnityEngine;

/// <summary>
/// ノーツ1個が持つ「いつ叩かれるべきか」の情報。
/// ChartPlayerが出現時に付けて targetTime を書き込む。
///
/// 判定側(HitDetector)はこれを読んで
/// 「実際に触った時刻 − targetTime」のズレから PERFECT/GREAT/GOOD を決める。
/// 触られないまま判定時刻を過ぎたら、自分で MISS を報告する（時間超過）。
/// </summary>
public class NoteInfo : MonoBehaviour
{
    [Tooltip("このノーツが判定点に届くべき曲内時刻（秒）。ChartPlayerが設定する")]
    public double targetTime;

    /// <summary>すでに判定済みか（二重判定・二重MISSを防ぐ）</summary>
    public bool Judged { get; private set; }

    public void MarkJudged() => Judged = true;

    void Update()
    {
        if (Judged) return;

        Conductor c = Conductor.Instance;
        if (c == null || !c.IsPlaying) return;

        // GOODの許容幅＋余裕を過ぎても触られていない → 時間超過MISS
        // mocopiの入力遅延ぶんは締切を延ばす（遅れて届く正しい接触を先にMISSにしないため）
        float goodWindow = (ScoreManager.Instance != null) ? ScoreManager.Instance.GoodWindow : 0.1f;
        double inputLatency = (ScoreManager.Instance != null) ? ScoreManager.Instance.inputLatency : 0.0;
        if (c.SongPosition > targetTime + inputLatency + goodWindow + 0.05)
        {
            Judged = true;
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.RegisterMiss();
            }
            // ノーツ自体はそのまま飛び去る（progが距離で消す）
        }
    }
}
