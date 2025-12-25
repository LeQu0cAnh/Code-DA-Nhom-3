using System;
using System.Collections.Generic;
using System.IO;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using static System.Net.Mime.MediaTypeNames;

public class GameDataManager : MonoBehaviourPunCallbacks
{
    public static GameDataManager Instance; // Singleton

    public TeamHistoryData currentTeamData; // Dữ liệu dùng để chuyển sang Scene game

    private string saveFilePath;

    // Cache dữ liệu của tất cả người chơi trong phòng (Chỉ Host mới có đủ)
    private Dictionary<Player, PlayerData> clientDataCache;

    void Awake()
    {
        // Setup Singleton và DontDestroyOnLoad
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        saveFilePath = Path.Combine(UnityEngine.Application.persistentDataPath, "player_data.json");

        if (PhotonNetwork.IsMasterClient)
        {
            clientDataCache = new Dictionary<Player, PlayerData>();
        }
    }

    // Hàm này được gọi bởi nút "Start Game" ở Waiting Room trước khi LoadScene
    public void PrepareGameData()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            CalculateTeamStats();
        }
    }

    // Tổng hợp dữ liệu từ clientDataCache thành currentTeamData
    private void CalculateTeamStats()
    {
        if (clientDataCache == null || clientDataCache.Count == 0) return;

        currentTeamData = new TeamHistoryData();
        float totalTimeAllPlayers = 0;
        int playerCount = clientDataCache.Count;
        float totalEstimatedPercent = 0f; // Biến tạm để tính % trung bình

        foreach (var data in clientDataCache.Values)
        {
            currentTeamData.totalAchievements += data.totalAchievements;
            currentTeamData.mapPlayCount += data.matchesPlayed; // Cộng dồn kinh nghiệm
            currentTeamData.perfectRunCount += data.perfectRuns;
            totalTimeAllPlayers += data.totalPlayTime;

            // --- TÍNH TOÁN % HOÀN THÀNH (ƯỚC LƯỢNG) ---
            // Nếu người chơi chưa có dữ liệu % cụ thể, ta ước lượng:
            // (Số lần Perfect / Số trận) sẽ ra tỷ lệ thắng hoàn hảo. 
            // Ta cộng thêm 0.5f (50%) làm nền tảng.
            if (data.matchesPlayed > 0)
            {
                float ratio = (float)data.perfectRuns / data.matchesPlayed;
                // Công thức ước lượng: Tối thiểu 30%, tối đa 100% dựa trên Perfect Runs
                float estimatedPct = Mathf.Clamp(0.3f + (ratio * 0.7f), 0.3f, 1.0f);
                totalEstimatedPercent += estimatedPct;
            }
            else
            {
                totalEstimatedPercent += 0f; // Mặc định người mới là 0%
            }
        }

        // 1. Tính trung bình thời gian hoàn thành
        if (currentTeamData.mapPlayCount > 0)
        {
            currentTeamData.avgCompletionTime = totalTimeAllPlayers / currentTeamData.mapPlayCount;
        }
        else
        {
            currentTeamData.avgCompletionTime = 0f; // Mặc định 2 phút nếu chưa chơi
        }

        // 2. Tính trung bình % hoàn thành
        if (playerCount > 0)
        {
            currentTeamData.avgCompletionPercent = totalEstimatedPercent / playerCount;
        }
        else
        {
            currentTeamData.avgCompletionPercent = 0f;
        }

        // 3. LOG ĐẦY ĐỦ 5 YẾU TỐ RA CONSOLE
        UnityEngine.Debug.Log($"<color=yellow>[GameDataManager] TỔNG HỢP DỮ LIỆU TEAM:</color>\n" +
                              $"- Tổng Thành tựu: {currentTeamData.totalAchievements}\n" +
                              $"- Tổng Số trận chơi: {currentTeamData.mapPlayCount}\n" +
                              $"- Tổng Perfect Runs: {currentTeamData.perfectRunCount}\n" +
                              $"- Thời gian TB: {currentTeamData.avgCompletionTime:F1}s\n" +
                              $"- % Hoàn thành TB: {currentTeamData.avgCompletionPercent * 100:F1}%");
    }

    public override void OnJoinedRoom()
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            SendMyDataToHost();
        }
        else
        {
            if (clientDataCache == null) clientDataCache = new Dictionary<Player, PlayerData>();

            PlayerData myData = LoadDataFromFile();
            clientDataCache[PhotonNetwork.LocalPlayer] = myData;

            UnityEngine.Debug.Log("Host đã tải dữ liệu của chính mình.");
        }
    }

    void SendMyDataToHost()
    {
        PlayerData myData = LoadDataFromFile();
        string jsonData = JsonUtility.ToJson(myData);
        photonView.RPC("ReceiveClientData", RpcTarget.MasterClient, jsonData);
    }

    [PunRPC]
    public void ReceiveClientData(string jsonData, PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        Player sender = info.Sender;
        PlayerData data = JsonUtility.FromJson<PlayerData>(jsonData);

        if (clientDataCache == null) clientDataCache = new Dictionary<Player, PlayerData>();

        clientDataCache[sender] = data;

        UnityEngine.Debug.Log($"Host: Đã nhận dữ liệu từ {sender.NickName}");
    }

    public void EndGameAndSendDataBack(float timeElapsed, bool isPerfectRun, int achievementsEarned)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        UnityEngine.Debug.Log("Host: Đang gửi trả dữ liệu sau trận đấu...");

        foreach (var entry in clientDataCache)
        {
            Player clientPlayer = entry.Key;
            PlayerData clientData = entry.Value;

            // --- 1. CẬP NHẬT CÁC CHỈ SỐ DDA ĐẦU VÀO ---
            clientData.matchesPlayed += 1;
            clientData.totalPlayTime += timeElapsed; // Cập nhật tổng thời gian chơi
            clientData.totalAchievements += achievementsEarned; // Cập nhật tổng thành tựu

            if (isPerfectRun)
            {
                clientData.perfectRuns += 1; // Tăng số lần Perfect Run
            }

            // --- 2. CẬP NHẬT CÁC CHỈ SỐ KHÁC ---
            clientData.currency += 50; // Ví dụ cộng thưởng cố định

            string updatedJson = JsonUtility.ToJson(clientData);

            if (clientPlayer.IsLocal)
            {
                // Host tự lưu dữ liệu của mình
                File.WriteAllText(saveFilePath, updatedJson);
            }
            else
            {
                // Gửi RPC đến Client khác để họ tự lưu
                photonView.RPC("ReceiveUpdatedData", clientPlayer, updatedJson);
            }
        }
    }

    [PunRPC]
    public void ReceiveUpdatedData(string updatedJsonData)
    {
        UnityEngine.Debug.Log("Client: Đã nhận dữ liệu cập nhật. Đang lưu...");
        File.WriteAllText(saveFilePath, updatedJsonData);
    }

    PlayerData LoadDataFromFile()
    {
        if (File.Exists(saveFilePath))
        {
            string jsonData = File.ReadAllText(saveFilePath);
            return JsonUtility.FromJson<PlayerData>(jsonData);
        }
        else
        {
            PlayerData newData = new PlayerData();
            newData.playerName = "Player_" + UnityEngine.Random.Range(1000, 9999);
            File.WriteAllText(saveFilePath, JsonUtility.ToJson(newData));
            return newData;
        }
    }
}