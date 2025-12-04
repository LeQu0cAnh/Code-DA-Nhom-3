/* --- File: DDATrainingGameManager.cs (Chuẩn) --- */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DDATrainingGameManager : MonoBehaviour
{
    [Header("Kết nối bắt buộc")]
    public DDA_Agent ddaAgent;
    public DDAPlayerStatsManager statsManager;
    public DDABossController bossController;

    [Header("Tuỳ chọn Giả lập")]
    public float maxMatchTime = 600f; // 10 phút
    public float baseWinChance = 0.5f;

    // (KHÔNG CÓ HÀM START)

    /// <summary>
    /// Được DDA_Agent gọi sau khi nhận Action
    /// </summary>
    public void SimulateMatch()
    {
        float newBossSpeed = bossController.GetCurrentSpeed();
        float newBossDamage = bossController.GetCurrentDamage();

        float playerPower = GetSimulatedPlayerPower();

        // Tính "Sức mạnh" của Boss dựa trên độ chênh lệch so với gốc
        float bossPower = (newBossSpeed - bossController.baseSpeed) * 5f;
        bossPower += (newBossDamage - bossController.baseDamage) * 2f;

        bool didWin;
        float timeTaken;
        float healthPercent;

        float powerDiff = playerPower - bossPower;
        float winChance = baseWinChance + (powerDiff * 0.01f);
        winChance = Mathf.Clamp(winChance, 0.05f, 0.95f); // Giới hạn 5% - 95%

        if (UnityEngine.Random.value < winChance)
        {
            // === TEAM THẮNG ===
            didWin = true;
            // Thắng càng dễ -> thời gian càng nhanh
            timeTaken = Mathf.Lerp(maxMatchTime, 300f, winChance);
            // Thắng càng dễ -> máu còn càng nhiều
            healthPercent = Mathf.Lerp(0.1f, 0.9f, winChance);
        }
        else
        {
            // === TEAM THUA ===
            didWin = false;
            // Thua càng dễ -> thời gian càng nhanh
            timeTaken = Mathf.Lerp(60f, maxMatchTime * 0.8f, winChance);
            healthPercent = 0f;
        }

        // Báo cáo kết quả
        ddaAgent.ReportGameResult(didWin, timeTaken, healthPercent);
    }

    /// <summary>
    /// Tính toán sức mạnh "giả" của team
    /// </summary>
    private float GetSimulatedPlayerPower()
    {
        float power = 0;
        power += statsManager.GetAverageTeamLevel() * 1.5f;
        power += statsManager.GetTeamAverageWinRate() * 50f;
        power += statsManager.GetTotalTeam100Percent() * 2f;
        // Thời gian trung bình càng thấp (chơi càng nhanh) -> power càng cao
        power -= (statsManager.GetTeamAverageTime() - 600f) * 0.1f;
        power += statsManager.GetTotalTeamAchievement() * 0.01f;
        return power;
    }
}