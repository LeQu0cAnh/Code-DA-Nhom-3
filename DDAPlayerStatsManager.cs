/* --- File: PlayerStatsManager.cs (Đã sửa lỗi CS0104) --- */

using UnityEngine;
// Dù bạn có "using System;" hay không, code này vẫn sẽ chạy đúng

public class DDAPlayerStatsManager : MonoBehaviour
{
    // Các biến này sẽ lưu trữ chỉ số "giả" cho màn chơi HIỆN TẠI
    private float sim_AvgLevel;
    private float sim_TotalPlays;
    private float sim_WinRate;
    private float sim_Total100Percent;
    private float sim_AvgTime;
    private float sim_TotalAchievement;

    public void SimulateNewPlayerProfile()
    {
        // SỬA LỖI: Chỉ định rõ là dùng UnityEngine.Random
        int profileType = UnityEngine.Random.Range(0, 4);

        switch (profileType)
        {
            case 0: // Profile 1: "Team Thấp" (Mới chơi)
                sim_AvgLevel = UnityEngine.Random.Range(1, 5);
                sim_TotalPlays = UnityEngine.Random.Range(1, 10);
                sim_WinRate = UnityEngine.Random.Range(0.0f, 0.2f); // Thắng 0-20%
                sim_Total100Percent = 0;
                sim_AvgTime = 600; // Chơi chậm (550-700s)
                sim_TotalAchievement = UnityEngine.Random.Range(0, 200);
                break;

            case 1: // Profile 2: "Team Bình thường" (Đã quen game)
                sim_AvgLevel = UnityEngine.Random.Range(5, 15);
                sim_TotalPlays = UnityEngine.Random.Range(20, 50);
                sim_WinRate = UnityEngine.Random.Range(0.3f, 0.6f); // Thắng 30-60%
                sim_Total100Percent = UnityEngine.Random.Range(0, 5);
                sim_AvgTime = UnityEngine.Random.Range(480f, 600f); // Chơi chuẩn (480-600s)
                sim_TotalAchievement = UnityEngine.Random.Range(200, 600);
                break;

            case 2: // Profile 3: "Team Cao" (Chơi giỏi)
                sim_AvgLevel = UnityEngine.Random.Range(15, 25);
                sim_TotalPlays = UnityEngine.Random.Range(60, 150);
                sim_WinRate = UnityEngine.Random.Range(0.6f, 0.85f); // Thắng 60-85%
                sim_Total100Percent = UnityEngine.Random.Range(5, 20);
                sim_AvgTime = UnityEngine.Random.Range(420f, 540f); // Chơi nhanh (420-540s)
                sim_TotalAchievement = UnityEngine.Random.Range(600, 2500);
                break;

            case 3: // Profile 4: "Team Rất Cao" (Chuyên nghiệp)
                sim_AvgLevel = UnityEngine.Random.Range(25, 40);
                sim_TotalPlays = UnityEngine.Random.Range(200, 500);
                sim_WinRate = UnityEngine.Random.Range(0.85f, 1.0f); // Thắng 85-100%
                sim_Total100Percent = UnityEngine.Random.Range(30, 100);
                sim_AvgTime = UnityEngine.Random.Range(300f, 420f); // Chơi cực nhanh (300-420s)
                sim_TotalAchievement = UnityEngine.Random.Range(2500, 4150);
                break;
        }
    }

    // --- CÁC HÀM GET() ĐỂ AGENT GỌI ---
    public float GetAverageTeamLevel() { return sim_AvgLevel; }
    public float GetTotalTeamMapPlays() { return sim_TotalPlays; }
    public float GetTeamAverageWinRate() { return sim_WinRate; }
    public float GetTotalTeam100Percent() { return sim_Total100Percent; }
    public float GetTeamAverageTime() { return sim_AvgTime; }
    public float GetTotalTeamAchievement() { return sim_TotalAchievement; }
}