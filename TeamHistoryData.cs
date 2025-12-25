using System;

[System.Serializable]
public class TeamHistoryData
{ 
    public int totalAchievements;           // tổng số thành tựu của tất cả người chơi
    public float avgCompletionTime;         // thời gian hoàn thành trung bình (giây)
    public int mapPlayCount;                // số lần chơi bản đồ
    public int perfectRunCount;             // số lần hoàn hảo
    public float avgCompletionPercent;      // % hoàn thành trung bình
}