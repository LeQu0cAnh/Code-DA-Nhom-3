using UnityEngine;

public enum NoteEventType { None, TriggerPhase2, UnlockHiddenNote, TriggerTrueEnding }

public class NoteItem : MonoBehaviour
{
    [Header("Cấu hình Logic")]
    public int scoreValue = 10;
    public NoteEventType eventType = NoteEventType.None;
    public bool isExplorationNote = true;
    public AudioClip collectSound;

    [Header("Kết nối UI")]
    [Tooltip("Kéo cái UI Image tương ứng vào đây")]
    public GameObject uiImageToShow;

    private bool isCollected = false; // Biến cờ để đảm bảo chỉ ăn 1 lần

    // 1. KHI ĐI VÀO VÙNG: BẬT UI
    private void OnTriggerEnter(Collider other)
    {
        if (isCollected) return; // Nếu đã ăn rồi thì thôi

        if (other.CompareTag("Player"))
        {
            if (uiImageToShow != null)
            {
                uiImageToShow.SetActive(true); // Hiện UI lên
                UnityEngine.Debug.Log("Đã vào vùng Note -> Hiện UI");
            }
        }
    }

    // 2. KHI ĐI RA KHỎI VÙNG: TẮT UI & THỰC HIỆN "NHẶT"
    private void OnTriggerExit(Collider other)
    {
        if (isCollected) return;

        if (other.CompareTag("Player"))
        {
            // Tắt UI đi
            if (uiImageToShow != null)
            {
                uiImageToShow.SetActive(false);
            }

            // Thực hiện logic nhặt đồ (Cộng điểm, Trigger sự kiện)
            CollectNote(other.GetComponent<PlayerMovement>());

            UnityEngine.Debug.Log("Đã ra khỏi vùng Note -> Tắt UI & Xử lý xong");
        }
    }

    private void CollectNote(PlayerMovement player)
    {
        if (player == null) return;

        isCollected = true; // Đánh dấu là đã xử lý xong

        // Gửi dữ liệu về BossController
        BossController boss = UnityEngine.Object.FindFirstObjectByType<BossController>();
        if (boss != null)
        {
            boss.OnNoteCollected(player, scoreValue, isExplorationNote, eventType);
        }

        // Phát âm thanh
        if (collectSound != null) AudioSource.PlayClipAtPoint(collectSound, transform.position);

        // TẮT VẬT THỂ NOTE 3D (Biến mất khỏi thế giới)
        gameObject.SetActive(false);
    }
}