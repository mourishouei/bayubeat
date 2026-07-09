using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// ESCキーと終了ボタンの共通処理。各シーンに1個置く。
///
/// ・escapeSceneName にシーン名を入れる → ESCでそのシーンへ戻る（例: PlaySceneに置いてTitleSceneへ）
/// ・空にする → ESCでゲーム終了（例: TitleSceneに置く）
/// ・UIボタンからは QuitApplication / GoToScene を呼べる（終了ボタン用）
/// </summary>
public class GameControls : MonoBehaviour
{
    [Header("ESCキーの挙動")]
    [Tooltip("ESCで移動するシーン名。空ならゲーム終了(Application.Quit)")]
    public string escapeSceneName = "";

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (string.IsNullOrEmpty(escapeSceneName))
            {
                QuitApplication();
            }
            else
            {
                GoToScene(escapeSceneName);
            }
        }
    }

    /// <summary>終了ボタンのOnClickに割り当てる用。</summary>
    public void QuitApplication()
    {
        Debug.Log("[GameControls] ゲームを終了します。");
        Application.Quit();
#if UNITY_EDITOR
        // エディタではApplication.Quit()が効かないのでPlayモードを止める
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    /// <summary>ボタンからシーン移動したいとき用。</summary>
    public void GoToScene(string sceneName)
    {
        Debug.Log($"[GameControls] シーン移動: {sceneName}");
        SceneManager.LoadScene(sceneName);
    }
}
