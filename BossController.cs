using System;
using System.Collections.Generic;
using UnityEngine;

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

        public float survivalTime;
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

    [Tooltip("Thời lượng tối đa Phase 2 (giây). Công thức trọng số dùng mốc 300s (5 phút).")]
    public float phase2MaxDuration = 300f;

    [Tooltip("Thời lượng tối thiểu Phase 2 (giây), để gameplay không quá ngắn.")]
    public float phase2MinDuration = 120f;

    [Header("Players & Notes")]
    public List<PlayerRuntimeData> players = new List<PlayerRuntimeData>();

    [Tooltip("Tổng số Note có trong màn chơi (100% = tất cả).")]
    public int totalNotes = 0;

    [Tooltip("Số Note thuộc nhóm khám phá (chiếm khoảng 50% tổng số Note).")]
    public int explorationNotesTarget = 0;

    private int collectedNotes = 0;
    private int collectedExplorationNotes = 0;

    [Header("Scoring Settings")]
    [Tooltip("Điểm/5s trong 2 phút đầu Phase 2.")]
    public int earlyPhasePointsPerTick = 10;

    [Tooltip("Điểm/5s trong 3 phút cuối Phase 2.")]
    public int latePhasePointsPerTick = 20;

    [Tooltip("Điểm mỗi mục tiêu bị lây bởi một người chơi.")]
    public int infectionPerTarget = 300;

    [Tooltip("Điểm cộng cho mỗi thành viên phe lây nhiễm khi có thêm một mục tiêu bị lây.")]
    public int infectionTeamBonusPerTarget = 100;

    private float phase2Timer = 0f;
    private bool phase2ForcedStarted = false;

    public event Action<BossPhase> OnPhaseChanged;
    public event Action OnScoresUpdated;

    void Update()
    {
        if (currentPhase == BossPhase.Phase2_Chase)
        {
            UpdatePhase2(Time.deltaTime);
        }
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
            WeightScore = 0f
        };
        players.Add(data);
    }

    public void UnregisterPlayer(PlayerMovement player)
    {
        if (player == null) return;
        players.RemoveAll(p => p.player == player);
    }

    public void OnNoteCollected(PlayerMovement player, bool isExplorationNote, bool isTriggerNote)
    {
        collectedNotes++;
        if (isExplorationNote)
        {
            collectedExplorationNotes++;
        }

        if (currentPhase == BossPhase.Phase1_Exploration && isTriggerNote)
        {
            AllowPlayerToTriggerPhase2(player);
        }
    }

    private void AllowPlayerToTriggerPhase2(PlayerMovement player)
    {
        ForceStartPhase2();
    }

    public void ForceStartPhase2()
    {
        if (currentPhase != BossPhase.Phase1_Exploration)
            return;

        currentPhase = BossPhase.Phase2_Chase;
        phase2Timer = 0f;
        phase2ForcedStarted = true;
        OnPhaseChanged?.Invoke(currentPhase);
    }

    public void AutoStartPhase2IfNeeded()
    {
        if (currentPhase != BossPhase.Phase1_Exploration)
            return;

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
        victimData.survivalScore = 0;
        victimData.infectionScore = 0;
        victimData.teamInfectionBonus = 0;

        if (infectorData != null)
        {
            infectorData.infectionCount++;
            infectorData.infectionScore += infectionPerTarget;
        }

        foreach (var data in players)
        {
            if (data.isInfected)
            {
                data.teamInfectionBonus += infectionTeamBonusPerTarget;
            }
        }

        OnScoresUpdated?.Invoke();
    }

    public void EndPhase2AndComputeWeights()
    {
        if (currentPhase != BossPhase.Phase2_Chase)
            return;

        currentPhase = BossPhase.End;

        int totalPlayers = players.Count;
        int totalInfectedPlayers = 0;
        foreach (var data in players)
        {
            if (data.isInfected) totalInfectedPlayers++;
        }

        foreach (var data in players)
        {
            float cappedSurvival = Mathf.Min(data.survivalTime, 300f);
            float survivalTerm = (cappedSurvival / 300f) * 0.3f;

            float infectionTerm = 0f;
            if (totalInfectedPlayers > 1 && totalPlayers > 0 && data.infectionCount > 0)
            {
                float partA = (float)data.infectionCount / (totalInfectedPlayers - 1);
                float partB = (float)totalInfectedPlayers / totalPlayers;
                infectionTerm = partA * partB * 0.2f;
            }

            data.WeightScore = survivalTerm + infectionTerm;
        }

        OnPhaseChanged?.Invoke(currentPhase);
        OnScoresUpdated?.Invoke();
    }
}
