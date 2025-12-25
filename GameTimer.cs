
using Photon.Pun; // Thư viện mạng
using Photon.Realtime;
using TMPro; // Thư viện chữ
using UnityEngine;

public class GameTimer : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Cài đặt thời gian")]
    public float timeRemaining = 300f; // 5 phút = 300 giây
    public bool timerIsRunning = false;

    [Header("UI References")]
    public TextMeshProUGUI timerText;

    // Sự kiện kết thúc game (để gọi từ bên ngoài nếu cần)
    public static System.Action OnTimeExpired;

    private void Start()
    {
        // SỬA: Cho phép chạy nếu là Master Client HOẶC nếu chưa kết nối mạng (đang test một mình)
        if (PhotonNetwork.IsMasterClient || !PhotonNetwork.IsConnected)
        {
            timerIsRunning = true;
        }
    }

    void Update()
    {
        // SỬA: Tương tự như trên
        if ((PhotonNetwork.IsMasterClient || !PhotonNetwork.IsConnected) && timerIsRunning)
        {
            // ... (Giữ nguyên logic trừ thời gian) ...
            if (timeRemaining > 0)
            {
                timeRemaining -= Time.deltaTime;
            }
            else
            {
                timeRemaining = 0;
                timerIsRunning = false;
                FinishGame();
            }
        }

        DisplayTime(timeRemaining);
    }

    void DisplayTime(float timeToDisplay)
    {
        // Chuyển đổi giây sang định dạng MM:SS
        timeToDisplay += 1; // Cộng 1 để hiển thị đẹp hơn (vd 4:59 thay vì 4:59.9)
        float minutes = Mathf.FloorToInt(timeToDisplay / 60);
        float seconds = Mathf.FloorToInt(timeToDisplay % 60);

        // Cập nhật text: Ví dụ "04:35"
        if (timerText != null)
        {
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);

            // Đổi màu đỏ khi còn dưới 30 giây (tạo kịch tính)
            if (timeToDisplay < 31)
                timerText.color = Color.red;
            else
                timerText.color = Color.white;
        }
    }

    // Xử lý khi hết giờ
    void FinishGame()
    {
        UnityEngine.Debug.Log("HẾT GIỜ! NGƯỜI CHƠI THẮNG!");

        if (PhotonNetwork.IsConnected)
        {
            // Nếu có mạng: Gửi tin cho mọi người
            photonView.RPC("EndGameRPC", RpcTarget.All);
        }
        else
        {
            // Nếu chơi Offline (Test một mình): Tự gọi luôn!
            EndGameRPC();
        }
    }

    [PunRPC]
    void EndGameRPC()
    {
        // Kích hoạt sự kiện để GameManager hoặc UI Manager biết mà hiện bảng thắng
        OnTimeExpired?.Invoke();

        // Ví dụ: Gọi hàm hiện bảng Win
        // UIManager.Instance.ShowWinPanel(); (Nếu bạn có UIManager)
    }

    // --- PHẦN ĐỒNG BỘ DỮ LIỆU QUA MẠNG (QUAN TRỌNG) ---
    // Hàm này giúp đồng bộ biến timeRemaining từ Host sang Client
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Nếu là Master Client: Gửi thời gian hiện tại cho mọi người
            stream.SendNext(timeRemaining);
        }
        else
        {
            // Nếu là Client thường: Nhận thời gian từ Master và cập nhật
            timeRemaining = (float)stream.ReceiveNext();
        }
    }
}