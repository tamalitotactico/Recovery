using UnityEngine;

public interface IDamageable
{
    int CurrentHealth { get; }
    int MaxHealth { get; }

    /// <summary>
    /// Recibe daño de una fuente (attacker).
    /// </summary>
    /// <param name="amount">Cantidad de daño.</param>
    /// <param name="attacker">Objeto que inflige el daño (jugador, enemigo, bala, etc.).</param>
    void TakeDamage(int amount, GameObject attacker);
    void Revive();

    void Heal(int amount);

    /// <summary>
    /// Evento cuando se recibe daño (no necesariamente muerte).
    /// </summary>
    event System.Action<int> OnDamageTaken;
}
