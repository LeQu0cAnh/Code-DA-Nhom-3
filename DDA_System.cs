using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

public class DDA_System : MonoBehaviour
{
    [Header("Trọng số Hồi quy cho Tốc độ (Speed Regression Weights)")]
    public float w_Achievement = 0.05f;
    public float w_TimePenalty = -0.01f;
    public float w_MapPlay = 0.1f;
    public float w_PerfectRun = 0.5f;
    public float w_CompletionPct = 1.0f;

    [Header("Chỉ số cơ bản (Bias & Limits)")]
    public float bias_BaseSpeed = 3.5f;
    public float minSpeed = 3.0f;
    public float maxSpeed = 9.0f;

    void Start()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            ApplyDifficulty();
        }
    }

    private void ApplyDifficulty()
    {
        BossController boss = FindObjectOfType<BossController>();
        if (boss == null)
        {
            // Sử dụng UnityEngine.Debug để tránh lỗi CS0104
            UnityEngine.Debug.LogWarning("DDA System: Không tìm thấy BossController trong Scene!");
            return;
        }

        if (GameDataManager.Instance != null && GameDataManager.Instance.currentTeamData != null)
        {
            TeamHistoryData data = GameDataManager.Instance.currentTeamData;
            CalculateBossStats(data, boss);
            UnityEngine.Debug.Log("<color=green>DDA System: Đã cập nhật độ khó cho Boss thành công!</color>");
        }
        else
        {
            UnityEngine.Debug.LogError("DDA System: Thiếu dữ liệu TeamHistoryData! Dùng dữ liệu mặc định.");
            TeamHistoryData defaultData = new TeamHistoryData();
            CalculateBossStats(defaultData, boss);
        }
    }

    public void CalculateBossStats(TeamHistoryData teamData, BossController boss)
    {
        float initialSpeed = 0f;
        NavMeshAgent agent = boss.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            initialSpeed = agent.speed;
        }

        float predictedSpeed = bias_BaseSpeed
            + (teamData.totalAchievements * w_Achievement)
            + (teamData.avgCompletionTime * w_TimePenalty)
            + (teamData.mapPlayCount * w_MapPlay)
            + (teamData.perfectRunCount * w_PerfectRun)
            + (teamData.avgCompletionPercent * w_CompletionPct);

        float finalSpeed = Mathf.Clamp(predictedSpeed, minSpeed, maxSpeed);

        string statusColor = (finalSpeed > initialSpeed) ? "red" : (finalSpeed < initialSpeed ? "lime" : "white");
        string arrow = (finalSpeed > initialSpeed) ? "↑ (Tăng độ khó)" : (finalSpeed < initialSpeed ? "↓ (Giảm độ khó)" : "→ (Giữ nguyên)");
        float diff = finalSpeed - initialSpeed;

        
        UnityEngine.Debug.Log($"<color=cyan><b>[DDA STATS REPORT]</b></color>\n" +
                  $"-------------------------------------\n" +
                  $"Tốc độ Mặc định: {initialSpeed:F2}\n" +
                  $"Tốc độ Sau DDA: <color={statusColor}><b>{finalSpeed:F2}</b></color> {arrow}\n" +
                  $"Chênh lệch: {diff:+0.00;-0.00;0}\n" +
                  $"-------------------------------------\n" +
                  $"Dữ liệu Team sử dụng:\n" +
                  $"- Tổng Thành tựu: {teamData.totalAchievements}\n" +
                  $"- Trận đã chơi: {teamData.mapPlayCount}\n" +
                  $"- Số trận Perfect: {teamData.perfectRunCount}\n" +
                  $"- % Hoàn thành TB: {teamData.avgCompletionPercent * 100:F1}%\n" +
                  $"-------------------------------------");

        if (boss != null)
        {
            boss.SetSpeed(finalSpeed);
        }
    }
}