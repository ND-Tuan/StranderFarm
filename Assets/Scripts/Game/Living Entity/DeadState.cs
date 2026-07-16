using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Trạng thái chết của quái thú - Vô hiệu hóa NavMesh và tắt collider
/// </summary>
public class DeadState : MonsterState
{
    private NavMeshAgent navMeshAgent;
    private int walkSpeedHash = Animator.StringToHash("IsWalking");
    private int attackHash = Animator.StringToHash("IsAttacking");
    private int deadHash = Animator.StringToHash("IsDead");
    private float destroyDelay = 2f;
    private float destroyTimer = 0f;

    public DeadState(Monster monster) : base(monster)
    {
        navMeshAgent = monster.NavMeshAgent;
    }

    public override void Enter()
    {
        base.Enter();
        
        // Tắt NavMeshAgent
        if (navMeshAgent != null)
        {
            navMeshAgent.enabled = false;
        }

        if (animator != null)
        {
            // Tắt tất cả animation flags trước
            animator.SetBool(walkSpeedHash, false);
            animator.SetBool(attackHash, false);
            // Bật IsDead
            animator.SetBool(deadHash, true);
        }
        
        // Tắt collider khi chết
        foreach (Collider collider in monster.GetComponentsInChildren<Collider>())
        {
            collider.enabled = false;
        }

        destroyTimer = 0f;
    }

    public override void Update()
    {
        base.Update();

        // Tăng timer
        destroyTimer += Time.deltaTime;

        // Xóa object sau khoảng thời gian delay
        if (destroyTimer >= destroyDelay)
        {
            Object.Destroy(monster.gameObject);
        }
    }

    public override void Exit()
    {
        base.Exit();
        // Không cần exit vì object sẽ bị xóa
    }
}
