using System;
using System.Collections.Generic;
using System.IO;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class BossAgent : Agent
{
    [Header("Agent Settings")]
    public int maxPlayersToTrack = 4;

    [Header("Boss Stats (Trainable)")]
    public float moveSpeed = 3.5f;
    public float chaseDistance = 15f;
    public float attackRange = 3f;
    public float attackCooldown = 2f;
    public float visionRange = 20f;
    public float reactionTime = 0.5f;

    [Header("Rewards")]
    public float catchReward = 1.0f;
    public float timePenalty = -0.001f;
    public float statPenalty = -0.002f;
    public float optimalStatBonus = 0.005f;

    [Header("Environment")]
    public List<PlayerMovement> allPlayers;
    public Transform bossSpawnArea;
    public Transform playerSpawnArea;
    public float spawnAreaRange = 10f;
    public float spawnHeightOffset = 0f; // visual offset thêm nếu model pivot nằm dưới chân
    public Transform visualRoot;

    public bool useVisualRootOffset = false;

    public float agentBaseOffset = 0f;

    [Header("Height Control")]
    public bool useFixedWorldHeight = false;
    public float fixedWorldHeight = 0f;

    private NavMeshAgent navAgent;
    private int currentTargetIndex;
    private float attackTimer;

    private int episodeIndex = 0;
    private bool hasReceivedDecision = false;
    private BossController bossController;

    private bool visualSetupDone = false;

    void Awake()
    {
        Debug.Log("BossAgent: Awake() được gọi!");

        // Đảm bảo navAgent luôn được gán sớm
        navAgent = GetComponent<NavMeshAgent>();
        if (navAgent == null)
        {
            Debug.LogError("BossAgent: THIẾU NavMeshAgent component!");
        }

        // Thử tìm BossController trong scene nếu có
        bossController = FindObjectOfType<BossController>();
        if (bossController == null)
        {
            Debug.LogWarning("BossAgent: Không tìm thấy BossController trong scene. Heuristic sẽ dùng logic mặc định.");
        }
    }

    private void LateUpdate()
    {
        // Kiểm tra NavMeshAgent có tồn tại và đang bật không
        if (navAgent == null || !navAgent.enabled)
            return;

        // Đặt lại baseOffset về 0 trước
        navAgent.baseOffset = 0f;

        if (useFixedWorldHeight)
        {
            // Sử dụng chiều cao cố định
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 1f, NavMesh.AllAreas))
            {
                navAgent.baseOffset = fixedWorldHeight - hit.position.y;
            }
        }
        else
        {
            // Sử dụng offset thủ công
            navAgent.baseOffset = agentBaseOffset;
        }

        //// Xử lý offset của visual root nếu cần
        //if (useVisualRootOffset || spawnHeightOffset >= 3f)
        //{
        //    useVisualRootOffset = true;
        //    EnsureVisualRoot();
        //}
    }

    protected override void OnEnable()
    {
        // Gọi base.OnEnable để Agent được đăng ký, tạo sensor/actuator; tránh NullReference ở CleanupSensors
        base.OnEnable();
        Debug.Log("BossAgent: OnEnable() được gọi!");
    }

    public override void Initialize()
    {
        // Quan trọng: gọi base.Initialize() để ML-Agents khởi tạo sensor/actuator manager
        // nếu không sẽ lỗi NullReference trong Agent.CleanupSensors/Agent.cs
        base.Initialize();
            
        Debug.Log("BossAgent: Initialize() được gọi!");
        navAgent = GetComponent<NavMeshAgent>();
        navAgent.speed = moveSpeed;
        navAgent.angularSpeed = 120f;
        navAgent.acceleration = 8f;
        // Giữ nguyên height/baseOffset đã đặt trong Inspector; chỉ đặt mặc định nếu thiếu
        //if (navAgent.height <= 0.01f)
        //    navAgent.height = 2f;
        //if (Mathf.Approximately(navAgent.baseOffset, 0f))
        //    navAgent.baseOffset = navAgent.height * 0.5f;
        navAgent.updateUpAxis = true;
        navAgent.updateRotation = true;

        if (!useFixedWorldHeight)
        {
            navAgent.baseOffset = agentBaseOffset;
        }

        if (useVisualRootOffset)
        {
            EnsureVisualRoot();
        }

        // Rigidbody setup nếu có
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Tự động tìm spawn areas nếu chưa được gán
        if (bossSpawnArea == null)
        {
            GameObject bossSpawn = GameObject.Find("BossSpawnArea") ?? GameObject.Find("BossSpawn");
            if (bossSpawn != null)
            {
                bossSpawnArea = bossSpawn.transform;
                Debug.LogWarning("BossAgent: Tự động tìm thấy BossSpawnArea. Nên gán trong Inspector để tránh lỗi.");
            }
            else
            {
                Debug.LogError("BossAgent: Không tìm thấy BossSpawnArea! Vui lòng tạo GameObject và gán vào Inspector.");
            }
        }

        if (playerSpawnArea == null)
        {
            GameObject playerSpawn = GameObject.Find("PlayerSpawnArea") ?? GameObject.Find("PlayerSpawn");
            if (playerSpawn != null)
            {
                playerSpawnArea = playerSpawn.transform;
                Debug.LogWarning("BossAgent: Tự động tìm thấy PlayerSpawnArea. Nên gán trong Inspector để tránh lỗi.");
            }
            else
            {
                Debug.LogError("BossAgent: Không tìm thấy PlayerSpawnArea! Vui lòng tạo GameObject và gán vào Inspector.");
            }
        }

        // Tự động tìm players nếu allPlayers list rỗng
        if (allPlayers == null || allPlayers.Count == 0)
        {
            Debug.LogWarning("BossAgent: allPlayers list rỗng! Đang tự động tìm PlayerMovement components trong scene...");
            PlayerMovement[] foundPlayers = FindObjectsOfType<PlayerMovement>();
            if (foundPlayers.Length > 0)
            {
                allPlayers = new List<PlayerMovement>(foundPlayers);
                Debug.Log($"BossAgent: Đã tự động tìm thấy {allPlayers.Count} player(s). Nên gán trong Inspector để tránh lỗi.");
            }
            else
            {
                Debug.LogError("BossAgent: Không tìm thấy PlayerMovement nào trong scene! Boss sẽ không thể đuổi theo player.");
            }
        }

        // Đảm bảo có Behavior Parameters với cấu hình đúng
        var behaviorParams = GetComponent<BehaviorParameters>();
        if (behaviorParams == null)
        {
            Debug.LogError("BossAgent: THIẾU Behavior Parameters component! Vui lòng thêm component này.");
        }
        else
        {
            // Đảm bảo Behavior Name đúng
            if (behaviorParams.BehaviorName != "BossAgent")
            {
                Debug.LogWarning($"BossAgent: Behavior Name = '{behaviorParams.BehaviorName}', nên là 'BossAgent'!");
            }

            // Kiểm tra Behavior Type - QUAN TRỌNG cho kết nối training
            if (behaviorParams.BehaviorType != BehaviorType.Default)
            {
                Debug.LogError($"BossAgent: Behavior Type = {behaviorParams.BehaviorType}!");
                Debug.LogError("   → Phải là 'Default' để training! Vui lòng đổi trong Inspector.");
            }
        }

        // Đảm bảo có Decision Requester để kết nối training
        var decisionRequester = GetComponent<DecisionRequester>();
        if (decisionRequester == null)
        {
            try
            {
                decisionRequester = gameObject.AddComponent<DecisionRequester>();
                Debug.Log("BossAgent: Đã tự động thêm Decision Requester component");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"BossAgent: Không thể thêm Decision Requester: {e.Message}");
            }
        }
    }
    
    void Start()
    {
        // Đảm bảo Episode bắt đầu ngay cả khi không có ML-Agents
        if (Academy.Instance == null || !Academy.Instance.IsCommunicatorOn)
        {
            Debug.Log("BossAgent: Không có ML-Agents, bắt đầu Episode thủ công");
            // Không gọi EndEpisode() vì sẽ lặp lại, chỉ cần Initialize
        }
    }

    public override void OnEpisodeBegin()
    {
        episodeIndex++;
        hasReceivedDecision = false;
        Debug.Log("BossAgent: OnEpisodeBegin() được gọi!");
        // Spawn Boss trên NavMesh
        Vector3 bossSpawnPosition = Vector3.zero;
        if (bossSpawnArea != null)
        {
            bossSpawnPosition = bossSpawnArea.position;
        }
        else
        {
            Debug.LogWarning("BossAgent: bossSpawnArea chưa được gán, sử dụng vị trí mặc định (0,0,0)");
        }

        Vector3 spawnPos = bossSpawnPosition + new Vector3(
            UnityEngine.Random.Range(-spawnAreaRange, spawnAreaRange),
            0,
            UnityEngine.Random.Range(-spawnAreaRange, spawnAreaRange)
        );
        NavMeshHit hit;
        if (NavMesh.SamplePosition(spawnPos, out hit, 5f, NavMesh.AllAreas))
        {
            Vector3 adjusted = hit.position;
            navAgent.Warp(adjusted);
        }
        else
        {
            // Nếu không tìm thấy NavMesh, spawn tại vị trí spawn area
            transform.position = bossSpawnPosition;
        }

        EnsureVisualRoot();

        // Spawn Players
        Vector3 playerSpawnPosition = Vector3.zero;
        if (playerSpawnArea != null)
        {
            playerSpawnPosition = playerSpawnArea.position;
        }
        else
        {
            Debug.LogWarning("BossAgent: playerSpawnArea chưa được gán, sử dụng vị trí mặc định (0,0,0)");
        }

        foreach (var player in allPlayers)
        {
            if (player != null)
            {
                Vector3 pPos = playerSpawnPosition + new Vector3(
                    UnityEngine.Random.Range(-spawnAreaRange, spawnAreaRange),
                    0,
                    UnityEngine.Random.Range(-spawnAreaRange, spawnAreaRange)
                );
                if (NavMesh.SamplePosition(pPos, out hit, 5f, NavMesh.AllAreas))
                {
                    player.ResetForTraining(hit.position);
                }
                else
                {
                    // Nếu không tìm thấy NavMesh, spawn tại vị trí spawn area
                    player.ResetForTraining(playerSpawnPosition);
                }
            }
        }

        currentTargetIndex = -1;
        attackTimer = 0f;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(transform.position.normalized);
        sensor.AddObservation(navAgent.velocity.normalized);

        sensor.AddObservation(moveSpeed / 10f);
        sensor.AddObservation(chaseDistance / 50f);
        sensor.AddObservation(attackRange / 10f);
        sensor.AddObservation(attackCooldown / 10f);
        sensor.AddObservation(visionRange / 50f);
        sensor.AddObservation(reactionTime / 5f);

        for (int i = 0; i < maxPlayersToTrack; i++)
        {
            if (i < allPlayers.Count && allPlayers[i] != null)
            {
                PlayerMovement player = allPlayers[i];
                sensor.AddObservation(1.0f);
                sensor.AddObservation(player.transform.position.normalized);
                sensor.AddObservation(player.GetCurrentVelocity().normalized);
                sensor.AddObservation(player.GetStaminaPercent());
                sensor.AddObservation(GetPathCost(player.transform.position));
            }
            else
            {
                sensor.AddObservation(0.0f);
                sensor.AddObservation(Vector3.zero);
                sensor.AddObservation(Vector3.zero);
                sensor.AddObservation(0.0f);
                sensor.AddObservation(0.0f);
            }
        }

        // Debug: Log để xác nhận CollectObservations được gọi trong training
        Debug.Log($"BossAgent: CollectObservations() được gọi - episode {episodeIndex}");
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        hasReceivedDecision = true;
        Debug.Log($"BossAgent: OnActionReceived() - nhận action ở episode {episodeIndex}");
        var discrete = actions.DiscreteActions;
        var continuous = actions.ContinuousActions;

        // Chọn mục tiêu - kiểm tra bounds
        if (discrete.Length > 0)
        {
            currentTargetIndex = discrete[0];
            // Đảm bảo index hợp lệ
            if (allPlayers != null && allPlayers.Count > 0)
            {
                currentTargetIndex = Mathf.Clamp(currentTargetIndex, 0, Mathf.Min(allPlayers.Count - 1, maxPlayersToTrack - 1));
            }
            else
            {
                currentTargetIndex = -1;
            }
        }
        else
        {
            currentTargetIndex = -1;
        }

        // Điều chỉnh stats - kiểm tra bounds cho continuous actions
        if (continuous.Length >= 6)
        {
            moveSpeed = Mathf.Clamp(3f + continuous[0] * 2f, 2f, 6f);
            chaseDistance = Mathf.Clamp(10f + continuous[1] * 10f, 5f, 20f);
            attackRange = Mathf.Clamp(2f + continuous[2] * 2f, 1f, 5f);
            attackCooldown = Mathf.Clamp(1f + continuous[3] * 3f, 0.5f, 4f);
            visionRange = Mathf.Clamp(10f + continuous[4] * 15f, 5f, 25f);
            reactionTime = Mathf.Clamp(0.3f + continuous[5] * 0.7f, 0.2f, 1f);
        }
        else
        {
            // Nếu không đủ 6 continuous actions, sử dụng giá trị mặc định hoặc giá trị có sẵn
            if (continuous.Length > 0) moveSpeed = Mathf.Clamp(3f + continuous[0] * 2f, 2f, 6f);
            if (continuous.Length > 1) chaseDistance = Mathf.Clamp(10f + continuous[1] * 10f, 5f, 20f);
            if (continuous.Length > 2) attackRange = Mathf.Clamp(2f + continuous[2] * 2f, 1f, 5f);
            if (continuous.Length > 3) attackCooldown = Mathf.Clamp(1f + continuous[3] * 3f, 0.5f, 4f);
            if (continuous.Length > 4) visionRange = Mathf.Clamp(10f + continuous[4] * 15f, 5f, 25f);
            if (continuous.Length > 5) reactionTime = Mathf.Clamp(0.3f + continuous[5] * 0.7f, 0.2f, 1f);
        }

        navAgent.speed = moveSpeed;

        AddReward(timePenalty);
        if (attackRange < chaseDistance && moveSpeed > 2f && visionRange > 10f)
            AddReward(optimalStatBonus);
        else
            AddReward(statPenalty);
    }

    void FixedUpdate()
    {
        // Debug: Kiểm tra FixedUpdate có được gọi không
        // Debug.Log("BossAgent: FixedUpdate() được gọi");

        if (navAgent == null)
        {
            Debug.LogError("BossAgent: navAgent NULL trong FixedUpdate!");
            return;
        }

        if (navAgent.enabled && !navAgent.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 5f, NavMesh.AllAreas))
            {
                navAgent.Warp(hit.position);
            }
        }

        // Debug: Kiểm tra allPlayers
        if (allPlayers == null || allPlayers.Count == 0)
        {
            Debug.LogError("BossAgent: allPlayers list RỖNG! Boss không thể tìm player để đuổi theo.");
            return;
        }
        
        // Debug.Log($"BossAgent: FixedUpdate - allPlayers.Count = {allPlayers.Count}, currentTargetIndex = {currentTargetIndex}");
        
        // Tự động chọn target nếu currentTargetIndex không hợp lệ
        // (xảy ra khi không có ML-Agents hoặc khi chưa nhận được action)
        if (currentTargetIndex == -1 || currentTargetIndex >= allPlayers.Count || 
            (currentTargetIndex < allPlayers.Count && allPlayers[currentTargetIndex] == null))
        {
            // Debug.Log($"BossAgent: Đang tìm player gần nhất... (allPlayers.Count = {allPlayers.Count})");
            // Tìm player gần nhất trong tầm nhìn
            currentTargetIndex = FindNearestPlayerIndex();
            // Debug.Log($"BossAgent: FindNearestPlayerIndex() trả về: {currentTargetIndex}");
            if (currentTargetIndex == -1)
            {
                // Debug.LogWarning("BossAgent: Không tìm thấy player nào trong tầm nhìn!");
                // Không có player nào trong tầm nhìn, không làm gì
                return;
            }
            // Debug.Log($"BossAgent: Đã chọn player index {currentTargetIndex}");
        }

        PlayerMovement targetPlayer = allPlayers[currentTargetIndex];
        if (targetPlayer == null)
        {
            Debug.LogWarning($"BossAgent: Target player tại index {currentTargetIndex} bị NULL!");
            // Target đã bị destroy, reset và tìm lại
            currentTargetIndex = -1;
            return;
        }

        float distance = Vector3.Distance(transform.position, targetPlayer.transform.position);
        
        // Đảm bảo NavMeshAgent không bị stopped (chỉ khi agent đang active trên NavMesh)
        if (navAgent.enabled && navAgent.isOnNavMesh)
        {
            if (navAgent.isStopped)
            {
                navAgent.isStopped = false;
            }

            // Chỉ di chuyển khi agent đang ở trên NavMesh
            navAgent.SetDestination(targetPlayer.transform.position);
        }

        // Khi chơi thực tế (không training), hasReceivedDecision có thể không được set.
        // Kích hoạt bắt người chơi khi đủ điều kiện khoảng cách và cooldown.
        if (distance <= attackRange && attackTimer <= 0f)
        {
            AddReward(catchReward);
            attackTimer = attackCooldown;
            TrainingXmlLogger.LogEpisode(this, episodeIndex);
            // Thông báo cho hệ thống end-game nếu Boss bắt được người chơi
            NotifyPlayerCaught(targetPlayer);
            EndEpisode();
        }

        attackTimer -= Time.fixedDeltaTime;
    }

    /// <summary>
    /// Gửi sự kiện Boss bắt được người chơi cho BossEndController (nếu có).
    /// </summary>
    private void NotifyPlayerCaught(PlayerMovement player)
    {
        var endController = FindObjectOfType<BossEndController>();
        if (endController != null)
        {
            endController.RegisterPlayerCaught(player);
        }
    }

    /// <summary>
    /// Tìm index của player gần nhất trong tầm nhìn
    /// </summary>
    private int FindNearestPlayerIndex()
    {
        float closestDistance = visionRange;
        int nearestIndex = -1;

        for (int i = 0; i < allPlayers.Count; i++)
        {
            if (allPlayers[i] == null) continue;

            float distance = Vector3.Distance(transform.position, allPlayers[i].transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearestIndex = i;
            }
        }

        return nearestIndex;
    }

    private float GetPathCost(Vector3 targetPosition)
    {
        if (navAgent == null || !navAgent.isActiveAndEnabled || !navAgent.isOnNavMesh)
        {
            return 1f;
        }
        float straightDistance = Vector3.Distance(transform.position, targetPosition);
        if (straightDistance < 0.1f) return 1f;

        NavMeshPath path = new NavMeshPath();
        if (navAgent.CalculatePath(targetPosition, path))
        {
            if (path.status == NavMeshPathStatus.PathComplete)
            {
                float pathLength = GetPathLength(path);
                return (pathLength > 0.01f) ? (straightDistance / pathLength) : 1f;
            }
        }
        return 0f;
    }

    private float GetPathLength(NavMeshPath path)
    {
        float length = 0.0f;
        if (path.corners.Length < 2) return length;
        for (int i = 0; i < path.corners.Length - 1; i++)
            length += Vector3.Distance(path.corners[i], path.corners[i + 1]);
        return length;
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discrete = actionsOut.DiscreteActions;
        var continuous = actionsOut.ContinuousActions;
        
        // Xác định phase dựa trên BossController nếu có
        bool isPhase2 = false;
        bool isEndPhase = false;

        if (bossController != null)
        {
            if (bossController.currentPhase == BossController.BossPhase.Phase2_Chase)
            {
                isPhase2 = true;
            }
            else if (bossController.currentPhase == BossController.BossPhase.End)
            {
                isEndPhase = true;
            }
        }

        // Kiểm tra bounds trước khi gán giá trị
        if (discrete.Length > 0)
        {
            if (isEndPhase)
            {
                // Phase End: hành vi trung lập, không chọn target đặc biệt
                discrete[0] = 0;
            }
            else if (!isPhase2)
            {
                // Phase 1: điều khiển đơn giản bằng phím số hoặc tự chọn gần nhất
                if (Input.GetKey(KeyCode.Alpha1)) discrete[0] = 0;
                else if (Input.GetKey(KeyCode.Alpha2)) discrete[0] = 1;
                else if (Input.GetKey(KeyCode.Alpha3)) discrete[0] = 2;
                else if (Input.GetKey(KeyCode.Alpha4)) discrete[0] = 3;
                else if (allPlayers != null && allPlayers.Count > 0)
                {
                    // Tự động chọn player gần nhất nếu không nhấn phím
                    int nearestIndex = FindNearestPlayerIndex();
                    if (nearestIndex >= 0 && nearestIndex < allPlayers.Count)
                    {
                        discrete[0] = Mathf.Clamp(nearestIndex, 0, Mathf.Min(allPlayers.Count - 1, maxPlayersToTrack - 1));
                    }
                    else
                    {
                        discrete[0] = 0;
                    }
                }
                else
                {
                    discrete[0] = 0;
                }
            }
            else
            {
                // Phase 2: ưu tiên target "ngon ăn" hơn (ví dụ stamina thấp nhất, nếu không có thì gần nhất)
                int targetIndex = -1;
                float bestScore = float.NegativeInfinity;

                if (allPlayers != null && allPlayers.Count > 0)
                {
                    for (int i = 0; i < allPlayers.Count; i++)
                    {
                        if (allPlayers[i] == null) continue;

                        float distance = Vector3.Distance(transform.position, allPlayers[i].transform.position);
                        float stamina = allPlayers[i].GetStaminaPercent();

                        // Score đơn giản: càng gần và stamina càng thấp thì càng ưu tiên
                        float score = -distance + (1f - stamina) * 5f;

                        if (score > bestScore)
                        {
                            bestScore = score;
                            targetIndex = i;
                        }
                    }
                }

                if (targetIndex >= 0)
                {
                    discrete[0] = Mathf.Clamp(targetIndex, 0, Mathf.Min(allPlayers.Count - 1, maxPlayersToTrack - 1));
                }
                else
                {
                    discrete[0] = 0;
                }
            }
        }

        // Gán giá trị cho continuous actions (6 actions)
        if (continuous.Length >= 6)
        {
            if (isEndPhase)
            {
                // Phase End: stat trung tính, cho boss về trạng thái an toàn
                for (int i = 0; i < 6; i++)
                {
                    continuous[i] = 0f;
                }
            }
            else if (!isPhase2)
            {
                // Phase 1: dùng bộ stat trung bình (0f tương ứng với giá trị default trong OnActionReceived)
                continuous[0] = 0f; // moveSpeed trung bình
                continuous[1] = 0f; // chaseDistance trung bình
                continuous[2] = 0f; // attackRange trung bình
                continuous[3] = 0f; // attackCooldown trung bình
                continuous[4] = 0f; // visionRange trung bình
                continuous[5] = 0f; // reactionTime trung bình
            }
            else
            {
                //Phase 2: đẩy boss sang trạng thái hung hãn
                //continuous được map trong OnActionReceived:
                // moveSpeed = 3f + continuous[0] * 2f(2-> 6)
                // chaseDistance = 10f + continuous[1] * 10f(5-> 20)
                // attackRange = 2f + continuous[2] * 2f(1-> 5)
                // attackCooldown = 1f + continuous[3] * 3f(0.5-> 4)
                // visionRange = 10f + continuous[4] * 15f(5-> 25)
                // reactionTime = 0.3f + continuous[5] * 0.7f(0.2-> 1)

                continuous[0] = 1f;   // tốc độ cao
                continuous[1] = 1f;   // chaseDistance xa
                continuous[2] = 1f;   // tầm đánh rộng
                continuous[3] = -1f;  // cooldown thấp
                continuous[4] = 1f;   // tầm nhìn rộng
                continuous[5] = -1f;  // reaction time nhỏ (phản ứng nhanh)
            }
        }
        else
        {
            // Nếu không đủ 6 actions, chỉ gán những gì có
            for (int i = 0; i < continuous.Length; i++)
            {
                continuous[i] = 0f;
            }
        }
    }

    private void EnsureVisualRoot()
    {
        if (visualRoot == null)
        {
            var existing = transform.Find("VisualRoot");
            if (existing != null)
            {
                visualRoot = existing;
            }
            else
            {
                var go = new GameObject("VisualRoot");
                go.transform.SetParent(transform, false);
                visualRoot = go.transform;
            }
        }

        if (visualRoot != null)
        {
            var lp = visualRoot.localPosition;
            lp.x = 0f;
            lp.z = 0f;
            lp.y = 0f;//useFixedWorldHeight ? 0f : spawnHeightOffset;
            visualRoot.localPosition = lp;
        }

        if (visualRoot == null || visualSetupDone)
            return;

        // Ưu tiên nâng cả "cụm model" (Animator/SkinnedMeshRenderer root) để không phá hierarchy animation.
        Transform modelRoot = null;

        var childAnimator = GetComponentInChildren<Animator>(true);
        if (childAnimator != null && childAnimator.transform != transform)
        {
            modelRoot = childAnimator.transform;
        }
        else
        {
            var smr = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr != null && smr.transform != transform)
            {
                modelRoot = smr.transform;
            }
        }

        if (modelRoot != null && visualRoot != null && !modelRoot.IsChildOf(visualRoot))
        {
            modelRoot.SetParent(visualRoot, true);
            visualSetupDone = true;
            return;
        }

        // Fallback: nếu mesh nằm ngay trên root (cùng GameObject với BossAgent)
        var rootMeshFilter = GetComponent<MeshFilter>();
        var rootMeshRenderer = GetComponent<MeshRenderer>();

        if (rootMeshFilter != null && rootMeshRenderer != null && visualRoot != null)
        {
            var childMeshFilter = visualRoot.GetComponent<MeshFilter>();
            var childMeshRenderer = visualRoot.GetComponent<MeshRenderer>();

            if (childMeshFilter == null) childMeshFilter = visualRoot.gameObject.AddComponent<MeshFilter>();
            if (childMeshRenderer == null) childMeshRenderer = visualRoot.gameObject.AddComponent<MeshRenderer>();

            childMeshFilter.sharedMesh = rootMeshFilter.sharedMesh;
            childMeshRenderer.sharedMaterials = rootMeshRenderer.sharedMaterials;
            rootMeshRenderer.enabled = false;
        }

        visualSetupDone = true;
    }

}

public static class TrainingXmlLogger
{
        [Serializable]
        private class BossEpisodeLog
        {
            public int episodeIndex;
            public float moveSpeed;
            public float chaseDistance;
            public float attackRange;
            public float attackCooldown;
            public float visionRange;
            public float reactionTime;
        }

        public static void LogEpisode(BossAgent agent, int episodeIndex)
        {
            if (agent == null)
                return;

            // Tạo object log từ trạng thái hiện tại của BossAgent
            var log = new BossEpisodeLog
            {
                episodeIndex = episodeIndex,
                moveSpeed = agent.moveSpeed,
                chaseDistance = agent.chaseDistance,
                attackRange = agent.attackRange,
                attackCooldown = agent.attackCooldown,
                visionRange = agent.visionRange,
                reactionTime = agent.reactionTime
            };

            // Chuyển sang JSON
            string json = JsonUtility.ToJson(log);

            // Đường dẫn thư mục log trong project: ../ToS3D-Training (cùng cấp với Assets)
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string logFolder = Path.Combine(projectRoot, "ToS3D-Training");

            try
            {
                // Đảm bảo thư mục tồn tại
                if (!Directory.Exists(logFolder))
                {
                    Directory.CreateDirectory(logFolder);
                }

                // Đường dẫn file log (một dòng JSON cho mỗi episode)
                string path = Path.Combine(logFolder, "BossTrainingLog.jsonl");
                File.AppendAllText(path, json + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"TrainingXmlLogger: Lỗi khi ghi log episode {episodeIndex}: {e.Message}");
            }
        }
    }
