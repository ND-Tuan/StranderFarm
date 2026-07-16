using UnityEngine;
using UnityEngine.AI;

public class RetreatState : MonsterState
{
    private const float WalkingThreshold = 0.01f;

    private readonly NavMeshAgent navMeshAgent;
    private readonly int walkSpeedHash = Animator.StringToHash("IsWalking");
    private readonly int moveSpeedHash = Animator.StringToHash("MoveSpeed");
    private readonly int attackHash = Animator.StringToHash("IsAttacking");

    private float retreatTimer;
    private bool hasDestination;

    public RetreatState(Monster monster) : base(monster)
    {
        navMeshAgent = monster.NavMeshAgent;
    }

    public override void Enter()
    {
        base.Enter();

        retreatTimer = 0f;
        hasDestination = false;

        if (animator != null)
        {
            animator.SetBool(attackHash, false);
            animator.SetBool(walkSpeedHash, false);
            animator.SetFloat(moveSpeedHash, 0f);
        }

        if (navMeshAgent == null || !navMeshAgent.enabled || !navMeshAgent.isOnNavMesh)
        {
            Object.Destroy(monster.gameObject);
            return;
        }

        if (monster.TryGetRetreatDestination(out Vector3 destination))
        {
            navMeshAgent.isStopped = false;
            navMeshAgent.SetDestination(destination);
            hasDestination = true;
        }
        else
        {
            Object.Destroy(monster.gameObject);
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

        if (navMeshAgent == null || !navMeshAgent.enabled || !navMeshAgent.isOnNavMesh || !hasDestination)
        {
            Object.Destroy(monster.gameObject);
            return;
        }

        retreatTimer += Time.deltaTime;
        UpdateAnimation();
        RotateTowardMovement();

        if (retreatTimer >= monster.RetreatTimeout)
        {
            Object.Destroy(monster.gameObject);
            return;
        }

        if (!navMeshAgent.pathPending && navMeshAgent.remainingDistance <= monster.RetreatArriveDistance)
        {
            Object.Destroy(monster.gameObject);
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

    private void UpdateAnimation()
    {
        if (animator == null)
        {
            return;
        }

        float speed = navMeshAgent.velocity.magnitude;
        bool isWalking = navMeshAgent.pathPending
            || navMeshAgent.desiredVelocity.sqrMagnitude > WalkingThreshold
            || speed > WalkingThreshold;

        animator.SetBool(walkSpeedHash, isWalking);
        animator.SetFloat(moveSpeedHash, isWalking ? speed : 0f);
    }

    private void RotateTowardMovement()
    {
        Vector3 velocity = navMeshAgent.velocity;
        velocity.y = 0f;

        if (velocity.sqrMagnitude > 0.01f)
        {
            monster.RotateTowards(velocity);
        }
    }
}
