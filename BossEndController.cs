
using System.Collections; // Cần thiết cho Coroutine (IEnumerator)
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BossEndController : MonoBehaviour
{
    [Header("References")]
    public GameTimer gameTimer;

    // Đã xóa dòng list players cũ gây lỗi
    // Tham chiếu đến BossController để lấy dữ liệu chuẩn
    public BossController bossController;

    [Header("UI Panels")]
    public GameObject defeatPanel;
    public GameObject survivePanel;

    [Header("True Ending UI")]
    public GameObject trueEndingPanel;

    [Header("End Scene")]
    public string endSceneName = "Other";
    public bool loadEndSceneOnFinish = true;
    public float delayBeforeLoadEndScene = 5f; // Thời gian chờ 5s để xem kết quả

    private HashSet<PlayerMovement> caughtPlayers = new HashSet<PlayerMovement>();
    private bool gameEnded;
    private bool isLoadingEndScene;

    private void Start()
    {
        if (bossController == null)
        {
            // --- SỬA LỖI TẠI ĐÂY: Thêm 'UnityEngine.' vào trước Object ---
            // Để máy tính biết đây là Object của Unity Engine
        #if UNITY_2023_1_OR_NEWER
                    bossController = UnityEngine.Object.FindFirstObjectByType<BossController>();
        #else
                    bossController = UnityEngine.Object.FindObjectOfType<BossController>();
        #endif
        }
    }

    private void OnEnable()
    {
        GameTimer.OnTimeExpired += HandleTimeExpired;
    }

    private void OnDisable()
    {
        GameTimer.OnTimeExpired -= HandleTimeExpired;
    }

    public void RegisterPlayerCaught(PlayerMovement player)
    {
        if (gameEnded || player == null) return;

        caughtPlayers.Add(player);

        // --- SỬA LỖI QUAN TRỌNG: Lấy số lượng người từ BossController ---
        int totalPlayers = 0;
        if (bossController != null && bossController.players != null)
        {
            totalPlayers = bossController.players.Count;
        }

        // Logic kiểm tra thua cuộc:
        // 1. Nếu đang test (total=0) mà bị bắt -> Thua
        // 2. Nếu chơi thật (total>0) mà số người bị bắt >= Tổng số người -> Thua
        if ((totalPlayers == 0 && caughtPlayers.Count > 0) ||
            (totalPlayers > 0 && caughtPlayers.Count >= totalPlayers))
        {
            ShowDefeat();
        }
    }

    private void HandleTimeExpired()
    {
        if (gameEnded) return;

        // --- SỬA LỖI LOGIC ---
        int totalPlayers = 0;
        if (bossController != null)
        {
            totalPlayers = bossController.players.Count;
        }

        // Nếu số người bị bắt ít hơn tổng số người -> Thắng (Sống sót)
        // (Trường hợp total=0 là đang test 1 mình, cũng cho thắng để xem UI)
        if (totalPlayers == 0 || caughtPlayers.Count < totalPlayers)
        {
            ShowSurvive();
        }
        else
        {
            ShowDefeat();
        }
    }

    // --- LOGIC HIỂN THỊ KẾT QUẢ & TÍNH MVP ---

    private void ShowDefeat()
    {
        CalculateAndShowMVP();
        gameEnded = true;

        if (defeatPanel != null) defeatPanel.SetActive(true);
        if (survivePanel != null) survivePanel.SetActive(false);
        if (trueEndingPanel != null) trueEndingPanel.SetActive(false);

        Time.timeScale = 0f; // Dừng game
        UnityEngine.Debug.Log("BossEndController: THUA CUỘC (DEFEAT).");
        LoadEndSceneIfNeeded();
    }

    private void ShowSurvive()
    {
        CalculateAndShowMVP();
        gameEnded = true;

        if (survivePanel != null) survivePanel.SetActive(true);
        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (trueEndingPanel != null) trueEndingPanel.SetActive(false);

        Time.timeScale = 0f; // Dừng game
        UnityEngine.Debug.Log("BossEndController: SỐNG SÓT (SURVIVED).");
        LoadEndSceneIfNeeded();
    }

    public void ShowTrueEnding()
    {
        gameEnded = true;
        Time.timeScale = 0f;

        if (defeatPanel != null) defeatPanel.SetActive(false);
        if (survivePanel != null) survivePanel.SetActive(false);
        if (trueEndingPanel != null) trueEndingPanel.SetActive(true);

        UnityEngine.Debug.Log("GAME OVER: TRUE ENDING (PERFECT RUN)!");
        CalculateAndShowMVP();

        // Lưu dữ liệu Perfect Run
        if (GameDataManager.Instance != null && bossController != null)
        {
            GameDataManager.Instance.EndGameAndSendDataBack(Time.timeSinceLevelLoad, true, bossController.totalNotes);
        }

        LoadEndSceneIfNeeded();
    }

    // HÀM TÍNH MVP
    private void CalculateAndShowMVP()
    {
        if (bossController == null) return;
        if (MVPManager.Instance == null)
        {
            // Debug.LogWarning("Chưa có MVPManager!"); 
            return;
        }

        // Chuyển đổi dữ liệu sang format MVP
        List<PlayerMatchStats> statsList = new List<PlayerMatchStats>();

        foreach (var data in bossController.players)
        {
            if (data.player == null) continue;

            PlayerMatchStats s = new PlayerMatchStats();
            s.playerName = data.player.name; // Hoặc dùng Photon NickName nếu có
            s.searchScoreWeighted = data.totalSearchScore;
            s.survivalTimeSeconds = Mathf.Min(data.survivalTime, 300f);

            statsList.Add(s);
        }

        MVPManager.Instance.SelectMVP(statsList);
    }

    private void LoadEndSceneIfNeeded()
    {
        if (!loadEndSceneOnFinish || isLoadingEndScene) return;
        if (string.IsNullOrEmpty(endSceneName)) return;

        // Gọi Coroutine đếm ngược
        StartCoroutine(WaitAndLoadScene());
    }

    // Coroutine chờ 5 giây rồi mới chuyển scene
    private IEnumerator WaitAndLoadScene()
    {
        isLoadingEndScene = true;

        // Dùng WaitForSecondsRealtime vì Time.timeScale đang bằng 0
        yield return new WaitForSecondsRealtime(delayBeforeLoadEndScene);

        SceneManager.LoadScene(endSceneName, LoadSceneMode.Single);
    }
}