using UnityEngine;

public static class GameRules
{
    [Header("Combate")]
    /// <summary>
    /// Determina si las entidades del mismo equipo pueden dañarse entre sí.
    /// </summary>
    public static bool friendlyFire = false;

    [Header("Daño y Balance")]
    /// <summary>
    /// Factor global que modifica todo el daño del juego.
    /// </summary>
    public static float globalDamageMultiplier = 1f;

    /// <summary>
    /// Aplica el modificador global de daño.
    /// </summary>
    public static float ApplyDamageRules(float baseDamage)
    {
        return baseDamage * globalDamageMultiplier;
    }

    /// <summary>
    /// Determina si un atacante puede dañar a un objetivo según las reglas actuales.
    /// </summary>
    public static bool CanDamage(Team attackerTeam, Team targetTeam)
    {
        // Si el fuego amigo está permitido o si los equipos son distintos
        if (friendlyFire || attackerTeam != targetTeam)
            return true;

        return false;
    }
}
