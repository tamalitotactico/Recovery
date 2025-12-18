using UnityEngine;

public class EnemyStats : MonoBehaviour, IDamageable
{
    public int maxHealth = 50;
    public int currentHealth;

    public event System.Action<int> OnDamageTaken;

    [Header("Audio")]
    public AudioClip deathSFX;

    [Range(0f, 1f)]
    public float volume = 1f;

    private GameObject lastAttacker; // Guarda referencia del atacante

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    public void TakeDamage(int amount, GameObject attacker)
    {
        lastAttacker = attacker;
        currentHealth -= amount;
        currentHealth = Mathf.Max(currentHealth, 0);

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
        AudioManager.Instance.PlayTemporary(deathSFX, volume);

        if (StatsManager.Instance != null && lastAttacker != null)
        {
            StatsManager.Instance.RegisterKill(lastAttacker, gameObject);
        }

        gameObject.SetActive(false);
    }

    public void Revive()
    {
        currentHealth = maxHealth;
        gameObject.SetActive(true);
    }
}
