/// <summary>
/// Interface cho các object có thể nhận sát thương
/// </summary>
public interface IDamageable
{
    /// <summary>
    /// Nhận sát thương
    /// </summary>
    /// <param name="damage">Lượng sát thương</param>
    void TakeDamage(float damage);

    /// <summary>
    /// Lấy sức khỏe hiện tại
    /// </summary>
    float GetHealth();

    /// <summary>
    /// Lấy sức khỏe tối đa
    /// </summary>
    float GetMaxHealth();
}
