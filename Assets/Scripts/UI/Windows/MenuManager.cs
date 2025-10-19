using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject characterSelectPanel;
    public ScrollAnimator scrollAnimator;

    // ➤ 切換到訓練模式場景
    public void ShowCharacterSelect()
    {
        Invoke("ShowCharacterSelectDelayed", 0.15f); // 和 ShowSettings 一樣命名風格
    }

    private void ShowCharacterSelectDelayed()
    {
        mainMenuPanel.SetActive(false);
        characterSelectPanel.SetActive(true);

        scrollAnimator.PlayScrollAnimation();
    }

    // ➤ 顯示設定頁面
    public void ShowSettings()
    {
        Invoke("ShowSettingsDelayed", 0.15f); // 延遲 0.15 秒
    }

    private void ShowSettingsDelayed()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    // ➤ 回主選單
    public void BackToMainMenu()
    {
        Invoke("BackToMainMenuDelayed", 0.15f); // 延遲 0.15 秒
    }

    private void BackToMainMenuDelayed()
    {
        mainMenuPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    // ➤ 離開遊戲
    public void ExitGame()
    {
        Invoke("ExitGameDelayed", 0.15f); // 延遲 0.15 秒
    }

    private void ExitGameDelayed()
    {
        Debug.Log("遊戲結束！");
        Application.Quit();
    }
}
