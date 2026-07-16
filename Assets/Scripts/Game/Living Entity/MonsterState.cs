using UnityEngine;

/// <summary>
/// Base class cho tất cả trạng thái của quái thú
/// </summary>
public abstract class MonsterState
{
    protected Monster monster;
    protected Animator animator;

    public MonsterState(Monster monster)
    {
        this.monster = monster;
        // Tìm Animator ở chính object hoặc child objects
        this.animator = monster.Animator;
        if (this.animator == null)
        {
            Debug.LogError("Animator not found on Monster or its children!");
        }
    }

    /// <summary>
    /// Được gọi khi vào trạng thái này
    /// </summary>
    public virtual void Enter()
    {
    }

    /// <summary>
    /// Được gọi mỗi frame khi trạng thái này đang chạy
    /// </summary>
    public virtual void Update()
    {
    }

    /// <summary>
    /// Được gọi khi rời khỏi trạng thái này
    /// </summary>
    public virtual void Exit()
    {
    }
}
