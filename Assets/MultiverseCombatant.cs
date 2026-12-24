using UnityEngine;

/// <summary>
/// Runtime combat actor for Enemy, Boss and Alien scene objects.
/// Keeps health and pursuit behaviour out of the player controller.
/// </summary>
[DisallowMultipleComponent]
public sealed class MultiverseCombatant : MonoBehaviour
{
    [Header("Combat")]
    [SerializeField] private int maximumHealth = 100;
    [SerializeField] private int currentHealth = 100;
    [SerializeField] private float movementSpeed = 2.8f;
    [SerializeField] private float stoppingDistance = 2.4f;
    [SerializeField] private bool boss;
    [SerializeField] private bool hostile = true;

    private Transform target;
    private bool initialized;

    public int MaximumHealth => maximumHealth;
    public int CurrentHealth => currentHealth;
    public bool IsDead => currentHealth <= 0;

    public void Configure(bool isBoss, bool isHostile, Transform player)
    {
        boss = isBoss;
        hostile = isHostile;
        target = player;
        if (!initialized)
        {
            maximumHealth = boss ? 520 : 140;
            currentHealth = maximumHealth;
            movementSpeed = boss ? 2.1f : 3.2f;
            stoppingDistance = boss ? 3.2f : 2.0f;
            initialized = true;
        }
    }

    public bool ApplyDamage(int amount)
    {
        if (!initialized)
        {
            maximumHealth = boss ? 520 : 140;
            currentHealth = maximumHealth;
            initialized = true;
        }

        if (IsDead) return true;
        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, amount));
        return IsDead;
    }

    private void Update()
    {
        if (!hostile || IsDead || target == null) return;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        if (distance <= stoppingDistance || distance < 0.001f) return;

        Vector3 direction = toTarget / distance;
        transform.position += direction * movementSpeed * Time.deltaTime;
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(direction),
            8f * Time.deltaTime);
    }
}
