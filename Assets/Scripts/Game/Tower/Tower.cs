using UnityEngine;

/// <summary>
/// Class đại diện cho công trình (Tower) trong game thủ thành
/// </summary>
public class Tower : MonoBehaviour, IDamageable
{
    [Header("Tower Stats")]
    [SerializeField] private float maxHealth = 200f;
    [SerializeField] private float currentHealth;
    [SerializeField] private string towerName = "Tower";

    [Header("Destruction")]
    [SerializeField] private float destroyDelay = 1.5f;
    private float destroyTimer = 0f;
    private bool isDestroyed = false;

    private void Awake()
    {
        currentHealth = maxHealth;
        
        // Đảm bảo GameObject có tag "Tower"
        if (!CompareTag("Tower"))
        {
            gameObject.tag = "Tower";
        }
    }

    public void TakeDamage(float damage)
    {
        if (isDestroyed)
            return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth);

        Debug.Log($"{towerName} took {damage} damage! Health: {currentHealth}/{maxHealth}");

        // Nếu sức khỏe <= 0, công trình bị phá hủy
        if (currentHealth <= 0 && !isDestroyed)
        {
            DestroyTower();
        }
    }

    /// <summary>
    /// Phá hủy công trình
    /// </summary>
    private void DestroyTower()
    {
        isDestroyed = true;
        destroyTimer = 0f;

        Debug.Log($"{towerName} was destroyed!");

        // Có thể thêm effect phá hủy ở đây
        // PlayDestructionEffect();

        // Tắt collider để quái thú không tương tác
        Collider collider = GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
    }

    private void Update()
    {
        if (isDestroyed)
        {
            destroyTimer += Time.deltaTime;

            // Xóa object sau khoảng thời gian delay
            if (destroyTimer >= destroyDelay)
            {
                Destroy(gameObject);
            }
        }
    }

    public float GetHealth() => currentHealth;
    public float GetMaxHealth() => maxHealth;

    /// <summary>
    /// Phục hồi sức khỏe (tùy chọn)
    /// </summary>
    public void Repair(float amount)
    {
        if (isDestroyed)
            return;

        currentHealth += amount;
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        Debug.Log($"{towerName} repaired by {amount}! Health: {currentHealth}/{maxHealth}");
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        // Vẽ tên công trình
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 3, Vector3.one);
    }
#endif
}
