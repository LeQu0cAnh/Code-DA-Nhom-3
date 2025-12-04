/* --- File: DDABossController.cs (Phiên bản NHẸ để Huấn luyện) --- */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class DDABossController : MonoBehaviour
{
    [Header("References")]
    public Animator animator;
    private NavMeshAgent navAgent;

    [Header("Base Stats (Chỉ số gốc)")]
    public float baseSpeed = 5.0f;
    public float baseDamage = 20.0f;
    public float baseChaseDistance = 20f;
    public float baseAttackRange = 3f;
    public float baseAttackCooldown = 2f;
    public float baseVisionRange = 25f;

    [Header("Current Stats (Chỉ số thực tế)")]
    private float currentSpeed;
    private float currentDamage;

    void Start()
    {
        navAgent = GetComponent<NavMeshAgent>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // KHỞI TẠO: Đặt chỉ số thực tế = chỉ số gốc
        currentSpeed = baseSpeed;
        currentDamage = baseDamage;

        // Tắt NavMeshAgent để nó không cố di chuyển
        if (navAgent != null)
        {
            navAgent.enabled = false;
        }
    }

    // --- KHÔNG CÓ HÀM UPDATE() ---

    // === CÁC HÀM CHO DDA_AGENT GỌI ===

    public float GetBaseSpeed() { return this.baseSpeed; }
    public float GetBaseDamage() { return this.baseDamage; }

    public void SetNewStats(float newSpeed, float newDamage)
    {
        this.currentSpeed = newSpeed;
        this.currentDamage = newDamage;

        // Không cần set navAgent.speed vì nó đã bị tắt
    }

    public float GetCurrentSpeed()
    {
        return this.currentSpeed;
    }

    public float GetCurrentDamage()
    {
        return this.currentDamage;
    }
}