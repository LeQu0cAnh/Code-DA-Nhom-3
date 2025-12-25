using UnityEngine;
using System;

[System.Serializable]
public class PlayerData
{ 
    // --- Thông tin cơ bản ---
    public string playerName;
    public int playerLevel;
    public int currency;

    // --- Các chỉ số phục vụ hệ thống DDA (Cân bằng độ khó) ---
    // Những biến này cần thiết để GameDataManager tính toán ra TeamHistoryData
    public int totalAchievements;   // Tổng số thành tựu đạt được
    public int matchesPlayed;       // Số trận đã chơi
    public int perfectRuns;         // Số lần hoàn thành xuất sắc (100%)
    public float totalPlayTime;     // Tổng thời gian chơi (giây) - dùng tính trung bình

    public PlayerData()
    { 
        // Khởi tạo thông tin mặc định
        playerName = "Player_" + UnityEngine.Random.Range(1000, 9999);
        playerLevel = 1;
        currency = 100;

        // Khởi tạo các chỉ số DDA bằng 0 cho người chơi mới
        totalAchievements = 0;
        matchesPlayed = 0;
        perfectRuns = 0;
        totalPlayTime = 0f;
    }
}