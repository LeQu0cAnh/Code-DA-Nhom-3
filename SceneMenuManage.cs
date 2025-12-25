using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Net;
using System.Net.Sockets;
using Photon.Pun;
using Photon.Realtime;
using TMPro; // Dùng TextMeshPro
using static System.Net.Mime.MediaTypeNames;

public class SceneMenuManage : MonoBehaviourPunCallbacks
{
    [Header("UI References")]
    public TMP_InputField joinRoomInput;
    public UnityEngine.UI.Text ipAddressText; // Nếu bạn dùng Text thường
    public UnityEngine.UI.Text statusText;    // Nếu bạn dùng Text thường

    // --- CÁC BIẾN UI CHO DDA STATS (5 CHỈ SỐ) ---
    [Header("DDA Stats UI")]
    [Tooltip("Hiển thị Tổng số lần chơi/hoàn thành (TimesCompleted)")]
    public TextMeshProUGUI timesCompletedText; 

    [Tooltip("Hiển thị Số lần hoàn hảo (TotalPerfect)")]
    public TextMeshProUGUI totalPerfectText; 

    [Tooltip("Hiển thị Điểm thành tựu (AchievementPoints)")]
    public TextMeshProUGUI achievementPointsText; 

    [Tooltip("Hiển thị % Hoàn thành trung bình (AverageCompletionPercentage)")]
    public TextMeshProUGUI avgCompletionPercentText; 

    [Tooltip("Hiển thị Thời gian hoàn thành trung bình (AverageCompletionTime)")]
    public TextMeshProUGUI avgCompletionTimeText; 
    // ----------------------------------------------

    [Header("UI Panels")]
    public GameObject settingPanel;

    [Header("Scene Settings")]
    public string waitingRoomScene = "WaitingRoomScreen";

    private string myIPAddress;

    private void Start()
    {
        if (settingPanel != null)
        {
            settingPanel.SetActive(false);
        }

        myIPAddress = GetLocalIPAddress();
        if (ipAddressText != null)
        {
            ipAddressText.text = "IP: " + myIPAddress;
        }

        UpdateStatus("Connecting to Server...");
        PhotonNetwork.ConnectUsingSettings();

        // Kiểm tra và hiển thị ngay nếu đã có dữ liệu Team từ trước (ví dụ load lại scene)
        if (GameDataManager.Instance != null && GameDataManager.Instance.currentTeamData != null)
        {
            DisplayTeamStats();
        }
        else
        {
            // Nếu chưa có dữ liệu, hiển thị mặc định là 0 hoặc "..."
            ResetStatsUI();
        }
    }

    public void ToggleSettingPanel(bool isActive)
    {
        if (settingPanel != null)
        {
            settingPanel.SetActive(isActive);
        }
    }

    public override void OnConnectedToMaster()
    {
        PhotonNetwork.JoinLobby();
        UpdateStatus("Connected! Ready.");
    }

    public void CreateRoomByIP()
    {
        // THÊM ĐOẠN NÀY: Kiểm tra xem đã kết nối xong chưa
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            UpdateStatus("Chưa kết nối xong! Vui lòng chờ...");
            UnityEngine.Debug.LogError("Chưa kết nối xong! Vui lòng chờ dòng chữ 'Connected! Ready.' hiện lên.");
            return;
        }

        if (string.IsNullOrEmpty(myIPAddress))
        {
            UpdateStatus("Error: No IP Found");
            return;
        }

        RoomOptions roomOptions = new RoomOptions();
        roomOptions.MaxPlayers = 10;

        PhotonNetwork.JoinOrCreateRoom(myIPAddress, roomOptions, null);

        UpdateStatus("Connecting to Room: " + myIPAddress);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        UpdateStatus("Create Failed: " + message);
        UnityEngine.Debug.LogError("Lỗi tạo phòng: " + message);
    }

    public void JoinRoomByIP()
    {
        // THÊM ĐOẠN NÀY
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            UpdateStatus("Chưa kết nối xong! Vui lòng chờ...");
            return;
        }

        if (joinRoomInput == null)
        {
            UpdateStatus("Error: InputField not assigned!");
            return;
        }

        string roomName = joinRoomInput.text;

        if (string.IsNullOrEmpty(roomName))
        {
            UpdateStatus("Please enter IP");
            return;
        }

        PhotonNetwork.JoinRoom(roomName);
        UpdateStatus("Joining: " + roomName);
    }

    public override void OnJoinedRoom()
    {
        UpdateStatus("Success!");

        // Host phải gọi PrepareGameData() để tính toán DDA từ dữ liệu các player vừa join
        if (PhotonNetwork.IsMasterClient && GameDataManager.Instance != null)
        {
            GameDataManager.Instance.PrepareGameData();
        }

        // Hiển thị chỉ số Team sau khi tính toán
        DisplayTeamStats();

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel(waitingRoomScene);
        }
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        UpdateStatus("Failed: " + message);
    }

    // --- HÀM CẬP NHẬT UI ĐẦY ĐỦ CHO 5 CHỈ SỐ ---
    public void DisplayTeamStats()
    {
        if (GameDataManager.Instance != null && GameDataManager.Instance.currentTeamData != null)
        {
            TeamHistoryData data = GameDataManager.Instance.currentTeamData;

            // 1. Times Completed
            if (timesCompletedText != null)
            {
                timesCompletedText.text = $"Số lần hoàn thành: {data.mapPlayCount}";
            }

            // 2. Total Perfect (Số lần hoàn hảo)
            if (totalPerfectText != null)
            {
                totalPerfectText.text = $"Hoàn hảo: {data.perfectRunCount}";
            }

            // 3. Achievement Points (Điểm thành tựu)
            if (achievementPointsText != null)
            {
                // Giả sử achievementPoints lưu trong teamTotalScore hoặc một biến riêng.
                // Ở đây tôi dùng teamTotalScore làm ví dụ, bạn đổi lại nếu biến trong TeamHistoryData khác tên.
                achievementPointsText.text = $"Điểm thành tựu: {data.totalAchievements}"; 
            }

            // 4. Average Completion Percentage (% Hoàn thành trung bình)
            if (avgCompletionPercentText != null)
            {
                // Format "F1" để lấy 1 số thập phân (vd: 85.5%)
                avgCompletionPercentText.text = $"% Hoàn thành TB: {data.avgCompletionPercent:F1}%";
            }

            // 5. Average Completion Time (Thời gian hoàn thành trung bình)
            if (avgCompletionTimeText != null)
            {
                // Format "F1" để lấy 1 số thập phân (vd: 120.5s)
                avgCompletionTimeText.text = $"Thời gian TB: {data.avgCompletionTime:F1}s";
            }
        }
        else
        {
            ResetStatsUI();
        }
    }

    // Hàm phụ để reset UI về trạng thái chờ
    private void ResetStatsUI()
    {
        string waitingMsg = "...";
        if (timesCompletedText != null) timesCompletedText.text = $"Số lần hoàn thành: {waitingMsg}";
        if (totalPerfectText != null) totalPerfectText.text = $"Hoàn hảo: {waitingMsg}";
        if (achievementPointsText != null) achievementPointsText.text = $"Điểm thành tựu: {waitingMsg}";
        if (avgCompletionPercentText != null) avgCompletionPercentText.text = $"% Hoàn thành TB: {waitingMsg}";
        if (avgCompletionTimeText != null) avgCompletionTimeText.text = $"Thời gian TB: {waitingMsg}";
    }

    public string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        return "UnknownIP";
    }

    void UpdateStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        UnityEngine.Debug.Log(msg);
    }

    public void LoadScene(string sceneName)
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        UnityEngine.Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}