using UnityEngine;
using System;

[System.Serializable]
public class PlayerData
{ // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
    public string playerName;
    public int playerLevel;
    public int currency;

    public PlayerData()
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        playerName = "Player_" + UnityEngine.Random.Range(1000, 9999); // Tạo tên ngẫu nhiên
        playerLevel = 1;
        currency = 100;
    }
}