using UnityEngine;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Configuración de partida")]
    [Tooltip("Duración total del Deathmatch en segundos")]
    public float matchDuration = 180f; // 3 minutos

    [Tooltip("Se termina la partida automáticamente cuando el tiempo llega a 0.")]
    public bool autoEnd = true;

    private float remainingTime;
    private bool matchRunning = false;
    private GameObject localPlayer;

    public enum MatchState { Waiting, Running, Ended }
    public MatchState CurrentState { get; private set; } = MatchState.Waiting;

    public delegate void MatchEvent();
    public static event MatchEvent OnMatchStart;
    public static event MatchEvent OnMatchEnd;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        StartMatch();
    }

    public void StartMatch()
    {
        remainingTime = matchDuration;
        matchRunning = true;
        CurrentState = MatchState.Running;

        StatsManager.Instance.ResetAllStats();
        OnMatchStart?.Invoke();

        StartCoroutine(MatchTimer());
    }

    private IEnumerator MatchTimer()
    {
        while (remainingTime > 0f)
        {
            yield return new WaitForSeconds(1f);
            remainingTime -= 1f;
        }

        if (autoEnd)
            EndMatch();
    }

    public void EndMatch()
    {
        if (!matchRunning) return;

        matchRunning = false;
        CurrentState = MatchState.Ended;

        OnMatchEnd?.Invoke();
        StatsManager.Instance.PrintScoreboard();

        Debug.Log("[GameManager] Fin de la partida.");
    }

    public void RestartMatch()
    {
        StopAllCoroutines();
        StartMatch();
    }

    public float GetRemainingTime()
    {
        return Mathf.Max(remainingTime, 0f);
    }

    public bool IsMatchRunning()
    {
        return matchRunning;
    }

    public void SetLocalPlayer(GameObject player)
    {
        localPlayer = player;
    }

    public GameObject GetLocalPlayer()
    {
        return localPlayer;
    }

    public void RegisterPlayer(GameObject player)
    {
        if (StatsManager.Instance != null)
            StatsManager.Instance.RegisterPlayer(player);
    }
}
