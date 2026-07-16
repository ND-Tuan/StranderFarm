using UnityEngine;
using UnityEngine.AI;

public class WalkState : MonsterState
{
    private const float WalkingThreshold = 0.01f;
    private const float DestinationUpdateThreshold = 0.5f;
    private const float PathUpdateInterval = 0.2f;

    private readonly NavMeshAgent navMeshAgent;
    private readonly int walkSpeedHash = Animator.StringToHash("IsWalking");
    private readonly int moveSpeedHash = Animator.StringToHash("MoveSpeed");
    private float nextPathUpdateTime;

    public WalkState(Monster monster) : base(monster)
    {
        navMeshAgent = monster.NavMeshAgent;
    }

    public override void Enter()
    {
        base.Enter();

        if (navMeshAgent != null)
        {
            if (!navMeshAgent.enabled)
            {
                navMeshAgent.enabled = true;
            }
            navMeshAgent.isStopped = false;
        }

        nextPathUpdateTime = 0f;

        if (animator != null)
        {
            animator.SetBool(walkSpeedHash, false);
            animator.SetFloat(moveSpeedHash, 0f);
        }
    }

    public override void Update()
    {
        base.Update();

        if (monster.IsDeadInstance)
        {
            monster.SetState(new DeadState(monster));
            return;
        }

        if (navMeshAgent == null || !navMeshAgent.enabled || !navMeshAgent.isOnNavMesh)
        {
            return;
        }

        Transform farmTarget = monster.GetFarmTarget();
        if (farmTarget == null)
        {
            monster.SetState(new RetreatState(monster));
            return;
        }

        navMeshAgent.isStopped = false;
        if (Time.time >= nextPathUpdateTime
            && (navMeshAgent.destination - farmTarget.position).sqrMagnitude
                > DestinationUpdateThreshold * DestinationUpdateThreshold)
        {
            navMeshAgent.SetDestination(farmTarget.position);
            nextPathUpdateTime = Time.time + PathUpdateInterval;
        }

        float speed = navMeshAgent.velocity.magnitude;
        bool isWalking = navMeshAgent.pathPending
            || navMeshAgent.desiredVelocity.sqrMagnitude > WalkingThreshold
            || speed > WalkingThreshold;

        if (animator != null)
        {
            animator.SetBool(walkSpeedHash, isWalking);
            animator.SetFloat(moveSpeedHash, isWalking ? speed : 0f);
        }

        if (navMeshAgent.velocity.sqrMagnitude > 0.01f)
        {
            monster.RotateTowards(navMeshAgent.velocity);
        }

        if (monster.HasFarmTargetInRange(monster.AttackRange))
        {
            monster.SetState(new AttackState(monster));
        }
    }

    public override void Exit()
    {
        base.Exit();

        if (animator != null)
        {
            animator.SetBool(walkSpeedHash, false);
            animator.SetFloat(moveSpeedHash, 0f);
        }
    }

}
