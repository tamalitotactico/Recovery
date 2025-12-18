using System;
using System.Collections.Generic;
using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Tooltip(
        "Tiempo máximo (en segundos) entre kills consecutivas para contarlas como multi-kill."
    )]
    public float multiKillWindow = 3f;

    private Dictionary<GameObject, PlayerMatchStats> playerStats = new();

    public static event Action<GameObject, GameObject> OnKillRegistered;
    public static event Action<GameObject, int> OnKillStreakUpdated;
    public static event Action<GameObject, GameObject, int> OnStreakBroken;
    public static event Action<GameObject, int> OnMultiKill;
    public static event Action<GameObject> OnFirstKill;

    private bool firstKillDone = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void RegisterPlayer(GameObject player)
    {
        if (!playerStats.ContainsKey(player))
            playerStats[player] = new PlayerMatchStats(player.name);
    }

    public void RegisterKill(GameObject killer, GameObject victim)
    {
        if (killer == null || victim == null || killer == victim)
            return;

        RegisterPlayer(killer);
        RegisterPlayer(victim);

        var killerStats = playerStats[killer];
        var victimStats = playerStats[victim];

        // --- Primer kill de la partida ---
        if (!firstKillDone)
        {
            firstKillDone = true;
            OnFirstKill?.Invoke(killer);
        }

        // --- Multi-kill tracking ---
        float currentTime = Time.time;
        if (currentTime - killerStats.lastKillTime <= multiKillWindow)
            killerStats.multiKillCount++;
        else
            killerStats.multiKillCount = 1;
        killerStats.lastKillTime = currentTime;

        // --- Actualiza estadísticas ---
        killerStats.kills++;
        killerStats.killStreak++;
        killerStats.score += 100 + (killerStats.killStreak * 25);

        if (victimStats.killStreak >= 3)
            OnStreakBroken?.Invoke(killer, victim, victimStats.killStreak);

        victimStats.deaths++;
        victimStats.killStreak = 0;

        // --- Eventos ---
        OnKillRegistered?.Invoke(killer, victim);
        OnKillStreakUpdated?.Invoke(killer, killerStats.killStreak);

        if (killerStats.multiKillCount > 1)
            OnMultiKill?.Invoke(killer, killerStats.multiKillCount);

        Debug.Log(
            $"[StatsManager] {killerStats.playerName} mató a {victimStats.playerName} | Racha {killerStats.killStreak} | MultiKill {killerStats.multiKillCount}"
        );
    }

    // ✅ Restaurado para compatibilidad
    public void ResetAllStats()
    {
        playerStats.Clear();
        firstKillDone = false;
        Debug.Log("[StatsManager] Estadísticas reseteadas.");
    }

    // ✅ Restaurado para compatibilidad
    public void PrintScoreboard()
    {
        Debug.Log("=== TABLA FINAL ===");
        foreach (var kvp in playerStats)
        {
            var s = kvp.Value;
            Debug.Log(
                $"{s.playerName}: {s.kills}K / {s.deaths}D / {s.killStreak}KS / {s.score}PTS"
            );
        }
    }

    public IReadOnlyDictionary<GameObject, PlayerMatchStats> GetAllStats() => playerStats;

    // --- Clase interna ---
    public class PlayerMatchStats
    {
        public string playerName;
        public int kills;
        public int deaths;
        public int killStreak;
        public int score;

        public int multiKillCount;
        public float lastKillTime;

        public PlayerMatchStats(string name)
        {
            playerName = name;
            kills = deaths = killStreak = score = 0;
            multiKillCount = 0;
            lastKillTime = 0f;
        }
    }

    public PlayerMatchStats GetPlayerStats(GameObject player)
    {
        if (player == null)
            return null;

        if (playerStats.TryGetValue(player, out var stats))
            return stats;

        return null;
    }
}
