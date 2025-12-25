using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

// Class lưu trữ dữ liệu để tính toán
[System.Serializable]
public class PlayerMatchStats
{
    public string playerName;
    public float searchScoreWeighted;  // Điểm Note (Phase 1)
    public float survivalTimeSeconds;  // Thời gian sống (Phase 2)
    public float finalTotalScore;      // Tổng kết
}

public class MVPManager : MonoBehaviour
{
    // --- SINGLETON ---
    public static MVPManager Instance;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    // -----------------

    [Header("Cân bằng Game (Balancing)")]
    [Tooltip("Hệ số nhân cho điểm tìm kiếm (Phase 1). Thường là 1 vì Note đã có trọng số.")]
    public float multiplier_Search = 1.0f;

    [Tooltip("Hệ số nhân cho thời gian sống (Phase 2). Ví dụ: 1 giây = 2 điểm.")]
    public float multiplier_Survival = 2.0f;

    public PlayerMatchStats SelectMVP(List<PlayerMatchStats> players)
    {
        if (players == null || players.Count == 0) return null;

        PlayerMatchStats bestPlayer = null;
        float highestScore = -1f;

        UnityEngine.Debug.Log("<color=yellow>--- TỔNG KẾT MVP TRẬN ĐẤU ---</color>");

        foreach (var p in players)
        {
            // CÔNG THỨC: (Điểm Note * Hệ số) + (Giây sống sót * Hệ số)
            float scorePhase1 = p.searchScoreWeighted * multiplier_Search;
            float scorePhase2 = p.survivalTimeSeconds * multiplier_Survival;

            p.finalTotalScore = scorePhase1 + scorePhase2;

            UnityEngine.Debug.Log($"Người chơi: {p.playerName} | Phase 1 (Note): {scorePhase1} | Phase 2 (Time): {scorePhase2:F1} | >> TỔNG: {p.finalTotalScore:F1}");

            if (p.finalTotalScore > highestScore)
            {
                highestScore = p.finalTotalScore;
                bestPlayer = p;
            }
        }

        if (bestPlayer != null)
        {
            UnityEngine.Debug.Log($"<color=green>🏆 MVP LÀ: {bestPlayer.playerName} với {bestPlayer.finalTotalScore:F1} điểm!</color>");
        }

        return bestPlayer;
    }
}