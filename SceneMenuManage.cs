using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Net;
using System.Net.Sockets;
using Photon.Pun;
using Photon.Realtime;
using TMPro; // <--- THÊM THƯ VIỆN NÀY ĐỂ DÙNG TMP
using static System.Net.Mime.MediaTypeNames;

public class SceneMenuManage : MonoBehaviourPunCallbacks
{
    [Header("UI References")]
    // SỬA: Đổi từ InputField thường sang TMP_InputField
    public TMP_InputField joinRoomInput;
    public UnityEngine.UI.Text ipAddressText;
    public UnityEngine.UI.Text statusText;

    [Header("UI Panels")]
    public GameObject settingPanel;

    [Header("Scene Settings")]
    public string waitingRoomScene = "WaitingRoomScreen";

    private string myIPAddress;

    private void Start()
    {
        if (settingPanel != null)
        {
            settingPanel.SetActive(false);
        }

        myIPAddress = GetLocalIPAddress();
        if (ipAddressText != null)
        {
            ipAddressText.text = "IP: " + myIPAddress;
        }

        UpdateStatus("Connecting to Server...");
        PhotonNetwork.ConnectUsingSettings();
    }

    public void ToggleSettingPanel(bool isActive)
    {
        if (settingPanel != null)
        {
            settingPanel.SetActive(isActive);
        }
    }

    public override void OnConnectedToMaster()
    {
        PhotonNetwork.JoinLobby();
        UpdateStatus("Connected! Ready.");
    }

    public void CreateRoomByIP()
    {
        if (string.IsNullOrEmpty(myIPAddress))
        {
            UpdateStatus("Error: No IP Found");
            return;
        }

        RoomOptions roomOptions = new RoomOptions();
        roomOptions.MaxPlayers = 10;

        PhotonNetwork.JoinOrCreateRoom(myIPAddress, roomOptions, null);

        UpdateStatus("Connecting to Room: " + myIPAddress);
    }
    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        UpdateStatus("Create Failed: " + message);
        UnityEngine.Debug.LogError("Lỗi tạo phòng: " + message);
    }

    public void JoinRoomByIP()
    {
        if (joinRoomInput == null)
        {
            UpdateStatus("Error: InputField not assigned!");
            return;
        }

        string roomName = joinRoomInput.text;

        if (string.IsNullOrEmpty(roomName))
        {
            UpdateStatus("Please enter IP");
            return;
        }

        PhotonNetwork.JoinRoom(roomName);
        UpdateStatus("Joining: " + roomName);
    }

    public override void OnJoinedRoom()
    {
        UpdateStatus("Success!");
        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel(waitingRoomScene);
        }
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        UpdateStatus("Failed: " + message);
    }

    public string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        return "UnknownIP";
    }

    void UpdateStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        UnityEngine.Debug.Log(msg);
    }

    public void LoadScene(string sceneName)
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        UnityEngine.Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}