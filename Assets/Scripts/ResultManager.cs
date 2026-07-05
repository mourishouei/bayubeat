using TMPro;
using UnityEngine;

/// <summary>
/// リザルト画面の表示担当。ResultSceneに空のGameObject（例「ResultManager」）を
/// 作って1個だけ付ける。
///
/// PlayResultに退避された最終スコア・最大コンボを読み出し、左右2画面
/// （裸眼立体視）の両方のテキストに書き込む。ScoreManagerと同じ
/// 「TMP_Text[]配列に同じ内容を流す」パターンで両画面対応する。
///
/// 「もう一度」「タイトルへ」ボタンは既存のGameControls.GoToScene()を
/// OnClickに割り当てるだけ（このクラスでは扱わない）。
/// </summary>
public class ResultManager : MonoBehaviour
{
    [Header("スコア表示（左右両画面ぶん入れる）")]
    public TMP_Text[] scoreTexts;
    [Header("最大コンボ表示（左右両画面ぶん入れる）")]
    public TMP_Text[] comboTexts;

    void Start()
    {
        // 直接ResultSceneを開いた等で結果が無ければ0にフォールバック
        int score = PlayResult.HasResult ? PlayResult.Score : 0;
        int maxCombo = PlayResult.HasResult ? PlayResult.MaxCombo : 0;

        SetTexts(scoreTexts, "Score: " + score);
        SetTexts(comboTexts, "Max Combo: " + maxCombo);
    }

    void SetTexts(TMP_Text[] targets, string text)
    {
        if (targets == null) return;
        foreach (TMP_Text t in targets)
        {
            if (t != null) t.text = text;
        }
    }
}
