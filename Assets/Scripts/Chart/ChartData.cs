using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 1つのノーツのデータ。判定すべき時刻・場所・種類を持つ。
/// </summary>
[System.Serializable]
public class NoteData
{
    [Tooltip("曲の頭からの判定時刻（秒）。アバターに到達してほしい瞬間。")]
    public float time;

    [Tooltip("3x3グリッドのどのマスか。0=左上 … 4=中央 … 8=右下")]
    public int lane;

    [Tooltip("出すプレハブの種類（Spawner/ChartPlayerのprefabs配列のインデックス）")]
    public int type;

    public NoteData(float time, int lane, int type)
    {
        this.time = time;
        this.lane = lane;
        this.type = type;
    }
}

/// <summary>
/// 1曲分の譜面データ。曲・ノーツ列をまとめて1つの資産（アセット）として保存する。
/// プロジェクトウィンドウで「右クリック → Create → BayuBeat → Chart」で作成できる。
/// </summary>
[CreateAssetMenu(fileName = "NewChart", menuName = "BayuBeat/Chart", order = 0)]
public class ChartData : ScriptableObject
{
    [Header("曲情報")]
    public string songName = "Untitled";
    public AudioClip music;

    [Tooltip("曲のテンポ（小節線やスナップ表示に使う。任意）")]
    public float bpm = 120f;

    [Tooltip("曲が実際に鳴り始めるまでの無音などを補正する秒数。判定時刻に一律で足される。")]
    public float offset = 0f;

    [Tooltip("曲をここで終える秒数（フェードアウトして停止）。0なら最後まで再生。\n「1番まで」にしたいときは1番が終わる秒数を入れる。これ以降のノーツも出なくなる。")]
    public float endTime = 0f;

    [Header("ノーツ列（time順に並んでいるのが望ましい）")]
    public List<NoteData> notes = new List<NoteData>();

    /// <summary>time の昇順に並べ替える。録音後の整列に使う。</summary>
    public void SortByTime()
    {
        notes.Sort((a, b) => a.time.CompareTo(b.time));
    }
}
