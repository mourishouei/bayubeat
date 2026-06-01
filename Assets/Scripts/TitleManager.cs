using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleManager : MonoBehaviour
{
    [Header("遷移先のシーン名")]
    [SerializeField] private string nextSceneName = "MainScene";

    // スタートボタンが押された時に呼び出すメソッド
    public void OnStartButtonClicked()
    {
        Debug.Log("ゲームスタート！ " + nextSceneName + " を読み込みます。");
        SceneManager.LoadScene(nextSceneName);
    }

    // 終了ボタン用のメソッド（オプション）
    public void OnQuitButtonClicked()
    {
        Debug.Log("ゲームを終了します。");
        Application.Quit();
    }
}