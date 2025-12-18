using UnityEngine;

public class PlayerStats : MonoBehaviour, IDamageable
{
    [Header("Atributos")]
    public int maxHealth = 100;
    public int currentHealth;

    // Último atacante que infligió daño
    private GameObject lastAttacker;

    // Evento de daño (no muerte)
    public event System.Action<int> OnDamageTaken;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    public void TakeDamage(int amount, GameObject attacker)
    {
        lastAttacker = attacker;
        amount = Mathf.Max(0, amount);
        int previous = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth - amount);

        OnDamageTaken?.Invoke(amount);

        if (currentHealth <= 0)
            Die();
    }

    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
    }

    private void Die()
    {
        if (StatsManager.Instance != null && lastAttacker != null && lastAttacker != gameObject)
        {
            StatsManager.Instance.RegisterKill(lastAttacker, gameObject);
        }

        currentHealth = maxHealth;
        gameObject.SetActive(false);

        // Notifica al sistema de UI o respawn
        if (DeathController.Instance != null)
            DeathController.Instance.TriggerDeath();
    }

    public void Revive()
    {
        currentHealth = maxHealth;
        gameObject.SetActive(true);
    }
}
