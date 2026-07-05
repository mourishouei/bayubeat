/// <summary>
/// プレイ結果をシーンをまたいで受け渡すための入れ物（staticなので破棄されない）。
///
/// ScoreManagerはDontDestroyOnLoadしていない普通のシングルトンなので、
/// ResultSceneへ切り替えるとインスタンスごと消えてスコアも失われる。
/// そこで曲終了の瞬間にここへ値をコピーしておき、ResultManagerが読み出す。
///
/// MonoBehaviourではない（シーンに置く必要はない）。どこからでも
/// PlayResult.Score のように直接読み書きする。
/// </summary>
public static class PlayResult
{
    /// <summary>最終スコア</summary>
    public static int Score;

    /// <summary>今プレイの最大コンボ</summary>
    public static int MaxCombo;

    /// <summary>一度でもプレイ結果が入ったか（直接ResultSceneを開いた時の保険）</summary>
    public static bool HasResult;

    /// <summary>プレイ終了時に呼んで結果を確定させる。</summary>
    public static void Set(int score, int maxCombo)
    {
        Score = score;
        MaxCombo = maxCombo;
        HasResult = true;
    }
}
