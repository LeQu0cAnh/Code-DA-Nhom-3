/* --- File: DDA_Agent.cs (Hàm Reward phức tạp) --- */

using Unity.MLAgents.Actuators;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using UnityEngine;
using System.Collections; // (Dòng này có thể không cần nữa, nhưng giữ lại cũng không sao)

public class DDA_Agent : Agent
{
    [Header("Kết nối")]
    [Tooltip("Script điều khiển Boss để áp dụng Output")]
    public DDABossController boss;

    [Tooltip("Script cung cấp 6 Input (đã giả lập)")]
    public DDAPlayerStatsManager statsManager;

    [Tooltip("Kéo DDATrainingGameManager của bạn vào đây")]
    public DDATrainingGameManager trainingManager;

    private float baseBossSpeed;
    private float baseBossDamage;

    /// <summary>
    /// Được gọi một lần khi Agent khởi tạo
    /// </summary>
    public override void Initialize()
    {
        if (boss != null)
        {
            this.baseBossSpeed = boss.GetBaseSpeed();
            this.baseBossDamage = boss.GetBaseDamage();
        }
        else
            UnityEngine.Debug.LogError("DDABossController chưa được gán vào DDA_Agent!");

        if (trainingManager == null)
            UnityEngine.Debug.LogError("DDATrainingGameManager chưa được gán vào DDA_Agent!");
    }

    /// <summary>
    /// Được gọi mỗi khi bắt đầu một vòng huấn luyện (episode) mới
    /// </summary>
    public override void OnEpisodeBegin()
    {
        // Yêu cầu Stats Manager tạo một profile người chơi "giả"
        if (statsManager != null)
            statsManager.SimulateNewPlayerProfile();

        // Agent sẽ tự động gọi CollectObservations() tiếp theo
    }

    /// <summary>
    /// Agent "quan sát" 6 chỉ số Input
    /// </summary>
    public override void CollectObservations(VectorSensor sensor)
    {
        if (statsManager == null) return;
        sensor.AddObservation(statsManager.GetAverageTeamLevel());
        sensor.AddObservation(statsManager.GetTotalTeamMapPlays());
        sensor.AddObservation(statsManager.GetTeamAverageWinRate());
        sensor.AddObservation(statsManager.GetTotalTeam100Percent());
        sensor.AddObservation(statsManager.GetTeamAverageTime());
        sensor.AddObservation(statsManager.GetTotalTeamAchievement());

        // Agent sẽ tự động gọi OnActionReceived() tiếp theo (khi Decision Requester cho phép)
    }

    /// <summary>
    /// Agent ra quyết định (Output) dựa trên 6 chỉ số Input
    /// </summary>
    public override void OnActionReceived(ActionBuffers actions)
    {
        // Hàm này được gọi bởi Decision Requester (ví dụ: mỗi 20 frame)
        if (boss == null || trainingManager == null) return;

        // 1. Agent ra quyết định
        var continuousActions = actions.ContinuousActions;
        float speedModifier = continuousActions[0];
        float damageModifier = continuousActions[1];

        float maxChangePercent = 0.5f;
        float speedChange = speedModifier * (baseBossSpeed * maxChangePercent);
        float damageChange = damageModifier * (baseBossDamage * maxChangePercent);
        float newSpeed = Mathf.Max(baseBossSpeed + speedChange, baseBossSpeed * 0.2f);
        float newDamage = Mathf.Max(baseBossDamage + damageChange, baseBossDamage * 0.2f);

        // 2. Áp dụng quyết định vào Boss
        boss.SetNewStats(newSpeed, newDamage);

        // 3. Ra lệnh cho GameManager mô phỏng trận đấu
        trainingManager.SimulateMatch();
    }

    /// <summary>
    /// GameManager gọi hàm này để báo cáo kết quả trận đấu
    /// (Phiên bản phức tạp, đa biến)
    /// </summary>
    public void ReportGameResult(bool didWin, float timeTakenInSeconds, float averageTeamHealthPercent)
    {
        // --- 1. XỬ LÝ KHI TEAM THUA ---
        if (!didWin)
        {
            // 😡 THUA ỨC CHẾ (Phạt nặng nhất)
            // Thua quá nhanh (< 3 phút)
            if (timeTakenInSeconds < 180f)
            {
                SetReward(-1.0f);
            }
            // 💪 THUA NHƯNG ĐÁNG
            // Thua nhưng có cố gắng
            else
            {
                // Phạt nhẹ
                SetReward(-0.2f);
            }
        }
        // --- 2. XỬ LÝ KHI TEAM THẮNG (PHỨC TẠP) ---
        else
        {
            // === BIẾN SỐ A: TÍNH ĐIỂM THỜI GIAN (Time Score) ===
            // Mục tiêu: 600 giây (10 phút)
            // Lỗi tối đa (xa nhất): 420 giây (tức là trận đấu 3 phút hoặc 17 phút)
            float idealTime = 600.0f;
            float maxTimeError = 420.0f; // 600 - 180 (3 phút)

            float timeError = Mathf.Abs(timeTakenInSeconds - idealTime);

            // Tính điểm: 1.0 là hoàn hảo (600s), 0.0 là rất tệ (<180s)
            float timeScore = Mathf.Clamp01(1.0f - (timeError / maxTimeError));

            // === BIẾN SỐ B: TÍNH ĐIỂM MÁU (Health Score) ===
            // Mục tiêu: 20% máu (0.2f)
            // Lỗi tối đa (xa nhất): 0.8 (khi team còn 100% máu)
            float idealHealth = 0.2f;
            float maxHealthError = 0.8f; // 1.0 - 0.2

            float healthError = Mathf.Abs(averageTeamHealthPercent - idealHealth);

            // Tính điểm: 1.0 là hoàn hảo (20% máu), 0.0 là rất tệ (100% máu)
            float healthScore = Mathf.Clamp01(1.0f - (healthError / maxHealthError));

            // === KẾT HỢP ĐIỂM (Phép nhân) ===
            // finalScore chỉ cao khi CẢ HAI timeScore VÀ healthScore đều cao.
            float finalScore = timeScore * healthScore; // Thang điểm 0.0 -> 1.0

            // === CHUẨN HÓA VỀ THANG -1.0 -> +1.0 ===
            // Ánh xạ (Lerp) thang [0.0 , 1.0] về thang [-0.8 , +1.0]
            // Thắng Dễ (finalScore ~ 0.0) sẽ bị điểm ~ -0.8
            float scaledReward = Mathf.Lerp(-0.8f, 1.0f, finalScore);

            SetReward(scaledReward);
        }

        // 3. Kết thúc episode
        EndEpisode();
    }
}