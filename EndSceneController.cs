using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dùng trong scene Other (màn kết thúc) để reset TimeScale và xử lý nút điều hướng.
/// </summary>
public class EndSceneController : MonoBehaviour
{
    [Tooltip("Scene quay lại menu chính (ví dụ: SceneMenu)")]
    public string menuSceneName = "SceneMenu";

    [Tooltip("Scene chơi lại (ví dụ: MainGame)")]
    public string gameSceneName = "MainGame";

    private void Start()
    {
        // Đảm bảo thời gian trở về bình thường khi vào scene kết thúc
        Time.timeScale = 1f;
    }

    public void GoToMenu()
    {
        if (!string.IsNullOrEmpty(menuSceneName))
        {
            SceneManager.LoadScene(menuSceneName, LoadSceneMode.Single);
        }
        else
        {
            Debug.LogWarning("EndSceneController: menuSceneName trống.");
        }
    }

    public void Replay()
    {
        if (!string.IsNullOrEmpty(gameSceneName))
        {
            SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
        }
        else
        {
            Debug.LogWarning("EndSceneController: gameSceneName trống.");
        }
    }
}
