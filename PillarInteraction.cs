using UnityEngine;
using TMPro; // Dùng nếu Prompt Text là TextMeshPro

public class PillarInteraction : MonoBehaviour
{
    // === 1. KÉO VÀO TRONG INSPECTOR ===

    // Kéo Panel chọn map (đang bị tắt) vào đây
    public GameObject mapPanel;

    // Kéo UI Text "Nhấn F" (đang bị tắt) vào đây
    public GameObject promptText;

    // Biến nội bộ để theo dõi xem người chơi có ở gần không
    private bool playerIsNearby = false;

    // === 2. XỬ LÝ KHI NGƯỜI CHƠI ĐẾN GẦN ===

    private void OnTriggerEnter(Collider other)
    {
        // Chỉ kích hoạt nếu là Player
        if (other.CompareTag("Player"))
        {
            playerIsNearby = true;
            promptText.SetActive(true); // Hiện chữ "Nhấn F"
        }
    }

    // === 3. XỬ LÝ KHI NGƯỜI CHƠI ĐI RA XA ===

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerIsNearby = false;
            promptText.SetActive(false); // Ẩn chữ "Nhấn F"

            // Tự động đóng Panel khi đi xa
            mapPanel.SetActive(false);

            // Và khóa chuột lại
            LockCursor();
        }
    }

    // === 4. XỬ LÝ KHI NHẤN PHÍM "F" ===

    void Update()
    {
        // Nếu người chơi không ở gần, không làm gì cả
        if (!playerIsNearby) return;

        // Nếu người chơi ở gần VÀ nhấn F
        if (Input.GetKeyDown(KeyCode.F))
        {
            // Nếu panel đang không mở, thì mở nó ra
            if (!mapPanel.activeSelf)
            {
                mapPanel.SetActive(true);   // Hiện Panel
                promptText.SetActive(false); // Ẩn chữ "Nhấn F"
                UnlockCursor();             // Mở khóa chuột
            }
        }
    }

    // === 5. HÀM CHO NÚT "CANCEL" TRÊN UI ===

    // Hàm này sẽ được gọi bởi nút "Cancel" hoặc "Close" trên Panel
    // Đừng quên kết nối OnClick() của nút với hàm này!
    public void ClosePanelAndLockCursor()
    {
        mapPanel.SetActive(false);
        LockCursor();
    }

    // === 6. CÁC HÀM TIỆN ÍCH ĐỂ QUẢN LÝ CHUỘT ===

    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}