using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 曲が終わったら結果を退避してリザルト画面へ遷移させる橋渡し役。
/// PlaySceneに空のGameObject（例「ResultLoader」）を作って1個だけ付ける。
///
/// Conductorの曲終了イベント(OnSongFinished)を購読し、発火したら
/// ScoreManagerの最終スコア・最大コンボをPlayResultにコピーしてから、
/// 少し余韻をおいてResultSceneをロードする。
/// </summary>
public class ResultLoader : MonoBehaviour
{
    [Tooltip("曲終了後に遷移するシーン名。Build Settingsに登録しておくこと")]
    public string resultSceneName = "ResultScene";

    [Tooltip("曲が終わってからリザルトへ移るまでの余韻（秒）。0で即時")]
    public float delaySeconds = 0.6f;

    private bool triggered; // 二重遷移の防止

    void Start()
    {
        if (Conductor.Instance != null)
        {
            Conductor.Instance.OnSongFinished += OnFinished;
        }
        else
        {
            Debug.LogWarning("[ResultLoader] Conductorが見つかりません。曲終了を検知できません。");
        }
    }

    void OnDestroy()
    {
        // シーンを抜けるときに購読を外す（多重購読・破棄後呼び出しの防止）
        if (Conductor.Instance != null)
        {
            Conductor.Instance.OnSongFinished -= OnFinished;
        }
    }

    void OnFinished()
    {
        if (triggered) return;
        triggered = true;

        // ScoreManagerが生きているうちに結果を退避する
        if (ScoreManager.Instance != null)
        {
            PlayResult.Set(ScoreManager.Instance.Score, ScoreManager.Instance.MaxCombo);
        }
        else
        {
            Debug.LogWarning("[ResultLoader] ScoreManagerが見つかりません。スコアを引き継げません。");
        }

        StartCoroutine(LoadAfterDelay());
    }

    IEnumerator LoadAfterDelay()
    {
        // 一時停止(timeScale=0)に左右されないようRealtimeで待つ
        if (delaySeconds > 0f)
        {
            yield return new WaitForSecondsRealtime(delaySeconds);
        }
        SceneManager.LoadScene(resultSceneName);
    }
}
