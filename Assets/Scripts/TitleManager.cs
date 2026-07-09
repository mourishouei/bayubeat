using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TitleManager : MonoBehaviour
{
    [Header("遷移先のシーン名")]
    [SerializeField] private string nextSceneName = "MainScene";

    [Header("キーボードでもスタートできるようにする")]
    [Tooltip("SpaceかEnterでスタート（立体視ディスプレイではマウスカーソルが2重に見えて押しにくいため）")]
    [SerializeField] private bool startWithKeyboard = true;

    void Update()
    {
        if (!startWithKeyboard || Keyboard.current == null) return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame ||
            Keyboard.current.enterKey.wasPressedThisFrame)
        {
            OnStartButtonClicked();
        }
    }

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