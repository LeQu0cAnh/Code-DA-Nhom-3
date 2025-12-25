using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class BossController : MonoBehaviour
{
    public enum BossPhase
    {
        Phase1_Exploration,
        Phase2_Chase,
        End
    }

    [Serializable]
    public class PlayerRuntimeData
    {
        public PlayerMovement player;
        public bool isInfected;

        // --- ĐIỂM TÌM KIẾM (PHASE 1) ---
        public int totalSearchScore; // Tổng điểm Note (đã nhân trọng số)
        public int notesCount;       // Số lượng Note đã nhặt
        // -------------------------------

        public float survivalTime;   // Thời gian sống (Phase 2)
        public int survivalScore;

        public int infectionCount;
        public int infectionScore;
        public int teamInfectionBonus;

        public int survivalTicksGiven;

        public int TotalScore => survivalScore + infectionScore + teamInfectionBonus;
        public float WeightScore;
    }

    [Header("Phase Settings")]
    public BossPhase currentPhase = BossPhase.Phase1_Exploration;

    [Tooltip("Thời lượng tối đa Phase 2 (giây).")]
    public float phase2MaxDuration = 300f;

    [Tooltip("Thời lượng tối thiểu Phase 2 (giây).")]
    public float phase2MinDuration = 120f;

    [Header("Boss Stats")]
    public float baseSpeed = 3.5f;
    public float baseDamage = 20.0f;
    [SerializeField] private float currentDamage;

    [Header("Players & Notes")]
    public List<PlayerRuntimeData> players = new List<PlayerRuntimeData>();

    [Tooltip("Tổng số Note có trong màn chơi.")]
    public int totalNotes = 0;

    [Tooltip("Số Note thuộc nhóm khám phá.")]
    public int explorationNotesTarget = 0;

    // --- CẤU HÌNH NOTE ẨN (Dùng List thay vì Tag để tránh lỗi) ---
    [Header("Hidden Notes Setup")]
    [Tooltip("Kéo thả các Note ẩn (đang bị tắt) vào danh sách này")]
    public List<GameObject> hiddenNoteObjects;
    // ------------------------------------------------------------

    private int collectedNotes = 0;
    private int collectedExplorationNotes = 0;

    [Header("Scoring Settings")]
    public int earlyPhasePointsPerTick = 10;
    public int latePhasePointsPerTick = 20;
    public int infectionPerTarget = 300;
    public int infectionTeamBonusPerTarget = 100;

    private float phase2Timer = 0f;
#pragma warning disable CS0414
    private bool phase2ForcedStarted = false;
#pragma warning restore CS0414

    public event Action<BossPhase> OnPhaseChanged;
    public event Action OnScoresUpdated;

    private NavMeshAgent navAgent;
    private Animator animator;
    void Awake()
    {
        currentDamage = baseDamage;
        navAgent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        UpdateAnimation();
        if (currentPhase == BossPhase.Phase2_Chase)
        {
            UpdatePhase2(Time.deltaTime);
        }
    }
    private void UpdateAnimation()
    {
        if (animator == null || navAgent == null) return;

        // Lấy độ lớn vận tốc hiện tại của NavMeshAgent
        float speed = navAgent.velocity.magnitude;

        // Gửi giá trị speed vào Animator
        // Giả sử trong Animator bạn đặt tên tham số là "Speed"
        animator.SetFloat("Speed", speed);
    }
    public void RegisterPlayer(PlayerMovement player)
    {
        if (player == null) return;
        if (players.Exists(p => p.player == player)) return;

        var data = new PlayerRuntimeData
        {
            player = player,
            isInfected = false,
            survivalTime = 0f,
            survivalScore = 0,
            infectionCount = 0,
            infectionScore = 0,
            teamInfectionBonus = 0,
            survivalTicksGiven = 0,
            WeightScore = 0f,
            totalSearchScore = 0,
            notesCount = 0
        };
        players.Add(data);
    }

    public void UnregisterPlayer(PlayerMovement player)
    {
        if (player == null) return;
        players.RemoveAll(p => p.player == player);
    }

    // --- XỬ LÝ NHẶT NOTE & SỰ KIỆN ---
    public void OnNoteCollected(PlayerMovement player, int noteValue, bool isExplorationNote, NoteEventType eventType)
    {
        collectedNotes++;
        if (isExplorationNote) collectedExplorationNotes++;

        var data = players.Find(p => p.player == player);
        if (data != null)
        {
            data.notesCount++;
            data.totalSearchScore += noteValue;
            UnityEngine.Debug.Log($"Player {player.name} nhặt Note (+{noteValue}).");
        }

        // Xử lý sự kiện dựa trên Enum
        switch (eventType)
        {
            case NoteEventType.TriggerPhase2:
                if (currentPhase == BossPhase.Phase1_Exploration)
                {
                    UnityEngine.Debug.Log("SỰ KIỆN: Kích hoạt Phase 2!");
                    ForceStartPhase2();
                }
                break;

            case NoteEventType.UnlockHiddenNote:
                UnityEngine.Debug.Log("SỰ KIỆN: Đã mở khóa Note ẩn!");
                RevealHiddenNotes();
                break;

            case NoteEventType.TriggerTrueEnding:
                UnityEngine.Debug.Log("SỰ KIỆN: Kiểm tra True Ending!");
                UnlockTrueEnding();
                break;

            case NoteEventType.None:
            default:
                break;
        }
    }

    // --- HÀM MỞ KHÓA NOTE ẨN (Dùng List an toàn) ---
    private void RevealHiddenNotes()
    {
        if (hiddenNoteObjects != null)
        {
            foreach (var note in hiddenNoteObjects)
            {
                if (note != null)
                {
                    note.SetActive(true); // Bật note lên
                }
            }
            UnityEngine.Debug.Log($"Đã hiện {hiddenNoteObjects.Count} Note ẩn.");
        }
    }

    // --- HÀM TRUE ENDING ---
    private void UnlockTrueEnding()
    {
        // Kiểm tra xem đã nhặt đủ 100% số Note chưa
        if (collectedNotes >= totalNotes)
        {
            UnityEngine.Debug.Log($"<color=magenta>★ TRUE ENDING UNLOCKED! ({collectedNotes}/{totalNotes} Notes) ★</color>");

            // Tìm BossEndController (hỗ trợ cả Unity mới và cũ)
#if UNITY_2023_1_OR_NEWER
            BossEndController endController = UnityEngine.Object.FindFirstObjectByType<BossEndController>();
#else
            BossEndController endController = UnityEngine.Object.FindObjectOfType<BossEndController>();
#endif

            if (endController != null)
            {
                endController.ShowTrueEnding();
            }
        }
        else
        {
            UnityEngine.Debug.Log($"Đã tìm thấy Note cuối nhưng chưa đủ 100% ({collectedNotes}/{totalNotes}). True Ending thất bại.");
            // Tùy chọn: ForceStartPhase2(); // Nếu thất bại thì chuyển sang đánh Boss tiếp
        }
    }

    private void AllowPlayerToTriggerPhase2(PlayerMovement player)
    {
        ForceStartPhase2();
    }

    public void ForceStartPhase2()
    {
        if (currentPhase != BossPhase.Phase1_Exploration) return;

        currentPhase = BossPhase.Phase2_Chase;
        phase2Timer = 0f;
        phase2ForcedStarted = true;
        OnPhaseChanged?.Invoke(currentPhase);
    }

    public void AutoStartPhase2IfNeeded()
    {
        if (currentPhase != BossPhase.Phase1_Exploration) return;

        if (totalNotes > 0 && collectedNotes >= totalNotes)
        {
            ForceStartPhase2();
        }
    }

    private void UpdatePhase2(float deltaTime)
    {
        phase2Timer += deltaTime;

        foreach (var data in players)
        {
            if (data.player == null) continue;

            if (!data.isInfected)
            {
                data.survivalTime += deltaTime;
                int ticks = Mathf.FloorToInt(data.survivalTime / 5f);
                if (ticks > data.survivalTicksGiven)
                {
                    int newTicks = ticks - data.survivalTicksGiven;
                    for (int i = 0; i < newTicks; i++)
                    {
                        float timeAtTick = (data.survivalTicksGiven + 1 + i) * 5f;
                        int points = timeAtTick <= 120f ? earlyPhasePointsPerTick : latePhasePointsPerTick;
                        data.survivalScore += points;
                    }
                    data.survivalTicksGiven = ticks;
                }
            }
        }

        if (phase2Timer >= phase2MaxDuration)
        {
            EndPhase2AndComputeWeights();
        }

        OnScoresUpdated?.Invoke();
    }

    public void OnPlayerInfected(PlayerMovement infector, PlayerMovement victim)
    {
        if (infector == null || victim == null) return;
        var infectorData = players.Find(p => p.player == infector);
        var victimData = players.Find(p => p.player == victim);
        if (victimData == null) return;

        victimData.isInfected = true;

        if (infectorData != null) infectorData.infectionCount++;
        OnScoresUpdated?.Invoke();
    }

    public void EndPhase2AndComputeWeights()
    {
        if (currentPhase != BossPhase.Phase2_Chase) return;
        currentPhase = BossPhase.End;
        OnPhaseChanged?.Invoke(currentPhase);
        OnScoresUpdated?.Invoke();
    }

    // --- GETTERS / SETTERS STATS ---
    public void SetSpeed(float newSpeed)
    {
        if (navAgent == null) navAgent = GetComponent<NavMeshAgent>();
        if (navAgent != null) navAgent.speed = newSpeed;
    }

    public void SetDamage(float newDamage)
    {
        currentDamage = newDamage;
    }

    public float GetDamage()
    {
        return currentDamage;
    }
}