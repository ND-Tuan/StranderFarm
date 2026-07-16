using UnityEngine;
using UnityEngine.AI;

public class AttackState : MonsterState
{
    private readonly NavMeshAgent navMeshAgent;
    private readonly int walkSpeedHash = Animator.StringToHash("IsWalking");
    private readonly int attackHash = Animator.StringToHash("IsAttacking");
    private readonly int attackTrigger = Animator.StringToHash("Attack");

    private float attackTimer;

    public AttackState(Monster monster) : base(monster)
    {
        navMeshAgent = monster.NavMeshAgent;
    }

    public override void Enter()
    {
        base.Enter();

        if (navMeshAgent != null)
        {
            navMeshAgent.isStopped = true;
        }

        if (animator != null)
        {
            animator.SetBool(walkSpeedHash, false);
            animator.SetBool(attackHash, true);
        }

        attackTimer = monster.AttackCooldown * 0.35f;
    }

    public override void Update()
    {
        base.Update();

        if (monster.IsDeadInstance)
        {
            monster.SetState(new DeadState(monster));
            return;
        }

        Transform farmTarget = monster.GetFarmTarget();
        if (farmTarget == null)
        {
            monster.SetState(new RetreatState(monster));
            return;
        }

        if (!monster.HasFarmTargetInRange(monster.AttackExitRange))
        {
            monster.SetState(new WalkState(monster));
            return;
        }

        if (farmTarget != null)
        {
            monster.RotateTowards(farmTarget.position - monster.transform.position);
        }

        attackTimer += Time.deltaTime;
        if (attackTimer < monster.AttackCooldown)
        {
            return;
        }

        if (animator != null)
        {
            animator.SetTrigger(attackTrigger);
        }

        if (monster.HasFarmTargetInRange(monster.AttackRange))
        {
            monster.DealDamageToFarmTarget();
        }
        attackTimer = 0f;
    }

    public override void Exit()
    {
        base.Exit();

        if (animator != null)
        {
            animator.SetBool(attackHash, false);
            animator.SetBool(walkSpeedHash, false);
        }

        if (navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.isStopped = false;
        }
    }
}
