using System.Collections.Generic;
using System.IO;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
// using System.Diagnostics; // Nếu bạn có dòng này, nó sẽ gây lỗi Debug, code dưới đã xử lý.
using static System.Net.Mime.MediaTypeNames; // Giữ nguyên theo ý bạn

public class GameDataManager : MonoBehaviourPunCallbacks
{ // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
    private new PhotonView photonView;
    private string saveFilePath;

    private Dictionary<Player, PlayerData> clientDataCache;

    void Awake()
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        photonView = GetComponent<PhotonView>();

        // SỬA: UnityEngine.Application.persistentDataPath
        saveFilePath = Path.Combine(UnityEngine.Application.persistentDataPath, "player_data.json");

        if (PhotonNetwork.IsMasterClient)
        { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
            clientDataCache = new Dictionary<Player, PlayerData>();
        }
    }

    public override void OnJoinedRoom()
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        if (!PhotonNetwork.IsMasterClient)
        { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
            SendMyDataToHost();
        }
        else
        { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
            if (clientDataCache == null) clientDataCache = new Dictionary<Player, PlayerData>();

            PlayerData myData = LoadDataFromFile();
            clientDataCache[PhotonNetwork.LocalPlayer] = myData;

            // SỬA: UnityEngine.Debug
            UnityEngine.Debug.Log("Host đã tải dữ liệu của chính mình.");
        }
    }

    void SendMyDataToHost()
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        PlayerData myData = LoadDataFromFile();
        string jsonData = JsonUtility.ToJson(myData);
        photonView.RPC("ReceiveClientData", RpcTarget.MasterClient, jsonData);
    }

    [PunRPC]
    public void ReceiveClientData(string jsonData, PhotonMessageInfo info)
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        if (!PhotonNetwork.IsMasterClient) return;

        Player sender = info.Sender;
        PlayerData data = JsonUtility.FromJson<PlayerData>(jsonData);

        if (clientDataCache == null) clientDataCache = new Dictionary<Player, PlayerData>();

        clientDataCache[sender] = data;

        // SỬA: UnityEngine.Debug
        UnityEngine.Debug.Log($"Host: Đã nhận dữ liệu từ {sender.NickName}");
    }

    public void EndGameAndSendDataBack()
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        if (!PhotonNetwork.IsMasterClient) return;

        // SỬA: UnityEngine.Debug
        UnityEngine.Debug.Log("Host: Đang gửi trả dữ liệu sau trận đấu...");

        foreach (var entry in clientDataCache)
        { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
            Player clientPlayer = entry.Key;
            PlayerData clientData = entry.Value;

            clientData.currency += 50;

            string updatedJson = JsonUtility.ToJson(clientData);

            if (clientPlayer.IsLocal)
            { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
                File.WriteAllText(saveFilePath, updatedJson);
            }
            else
            { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
                photonView.RPC("ReceiveUpdatedData", clientPlayer, updatedJson);
            }
        }
    }

    [PunRPC]
    public void ReceiveUpdatedData(string updatedJsonData)
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        // SỬA: UnityEngine.Debug
        UnityEngine.Debug.Log("Client: Đã nhận dữ liệu cập nhật. Đang lưu...");
        File.WriteAllText(saveFilePath, updatedJsonData);
    }

    PlayerData LoadDataFromFile()
    { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
        if (File.Exists(saveFilePath))
        { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
            string jsonData = File.ReadAllText(saveFilePath);
            return JsonUtility.FromJson<PlayerData>(jsonData);
        }
        else
        { // dấu ngoặc mở xin hãy xuống hàng và để riêng dưới đây
            PlayerData newData = new PlayerData();
            File.WriteAllText(saveFilePath, JsonUtility.ToJson(newData));
            return newData;
        }
    }
}