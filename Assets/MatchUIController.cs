using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchUIController : MonoBehaviour
{
    [Header("Referencias UI")]
    [SerializeField]
    private TextMeshProUGUI timerText;

    [SerializeField]
    private TextMeshProUGUI scoreboardText;

    [SerializeField]
    private TextMeshProUGUI playerStatsText;

    [SerializeField]
    private TextMeshProUGUI eventText;

    [Header("Opciones")]
    [SerializeField]
    private bool showMilliseconds = false;

    [SerializeField]
    private float updateInterval = 0.5f;

    [SerializeField]
    private float eventDisplayTime = 2f;

    [SerializeField]
    private float fadeDuration = 0.5f;

    private float updateTimer;
    private Coroutine currentFadeRoutine;

    [Header("Animator")]
    [SerializeField]
    private Animator animator;

    private void OnEnable()
    {
        StatsManager.OnKillRegistered += OnKillEvent;
        StatsManager.OnMultiKill += OnMultiKill;
        StatsManager.OnKillStreakUpdated += OnKillStreakUpdated;
        StatsManager.OnStreakBroken += OnStreakBroken;
        StatsManager.OnFirstKill += OnFirstKill;
        GameManager.OnMatchStart += OnMatchStart;
        GameManager.OnMatchEnd += OnMatchEnd;
    }

    private void OnDisable()
    {
        StatsManager.OnKillRegistered -= OnKillEvent;
        StatsManager.OnMultiKill -= OnMultiKill;
        StatsManager.OnKillStreakUpdated -= OnKillStreakUpdated;
        StatsManager.OnStreakBroken -= OnStreakBroken;
        StatsManager.OnFirstKill -= OnFirstKill;
        GameManager.OnMatchStart -= OnMatchStart;
        GameManager.OnMatchEnd -= OnMatchEnd;
    }

    private void Update()
    {
        UpdateTimerDisplay();
        updateTimer -= Time.deltaTime;

        if (updateTimer <= 0f)
        {
            UpdateScoreboard();
            UpdatePlayerStats();
            updateTimer = updateInterval;
        }
    }

    private void UpdateTimerDisplay()
    {
        if (timerText == null || GameManager.Instance == null)
            return;

        float time = GameManager.Instance.GetRemainingTime();
        if (time < 0)
            time = 0;

        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        int milliseconds = Mathf.FloorToInt((time * 1000f) % 1000);

        timerText.text = showMilliseconds
            ? $"{minutes:00}:{seconds:00}:{milliseconds:000}"
            : $"{minutes:00}:{seconds:00}";
    }

    private void UpdateScoreboard()
    {
        if (scoreboardText == null || StatsManager.Instance == null)
            return;

        var stats = StatsManager.Instance.GetAllStats();
        StringBuilder sb = new();

        sb.AppendLine("<b>=== TABLA DE PARTIDA ===</b>");
        foreach (var kvp in stats)
        {
            var s = kvp.Value;
            sb.AppendLine(
                $"{s.playerName, -10} | K:{s.kills} | D:{s.deaths} | KS:{s.killStreak} | {s.score} pts"
            );
        }

        scoreboardText.text = sb.ToString();
    }

    private void UpdatePlayerStats()
    {
        if (playerStatsText == null || GameManager.Instance == null)
            return;

        GameObject localPlayer = GameManager.Instance.GetLocalPlayer();
        if (localPlayer == null || !StatsManager.Instance.GetAllStats().ContainsKey(localPlayer))
        {
            playerStatsText.text = "";
            return;
        }

        var stats = StatsManager.Instance.GetPlayerStats(localPlayer);
        if (stats == null)
            return;

        playerStatsText.text =
            $"Kills: {stats.kills}\n"
            + $"Muertes: {stats.deaths}\n"
            + $"Racha: {stats.killStreak}\n"
            + $"Puntos: {stats.score}";
    }

    // =============================
    // EVENTOS DE STATS / MATCH
    // =============================

    private void OnKillEvent(GameObject killer, GameObject victim)
    {
        Debug.Log($"[UI] {killer.name} eliminó a {victim.name}");
    }

    private void OnMultiKill(GameObject killer, int count)
    {
        switch (count)
        {
            case 2:
                animator.SetTrigger("DoubleKill");
                break;
            case 3:
                animator.SetTrigger("TripleKill");
                break;
            case 4:
                animator.SetTrigger("Ultrakill");
                break;
            case >= 5:
                animator.SetTrigger("Rampage");
                break;
        }
        
        string msg = count switch
        {
            2 => $"¡{killer.name} logró una DOBLE KILL!",
            3 => $"¡{killer.name} consiguió una TRIPLE KILL!",
            4 => $"¡{killer.name} desató una ULTRA KILL!",
            >= 5 => $"¡{killer.name} está en MASACRE!",
            _ => null,
        };

        if (msg != null)
            ShowEventMessage(msg);
    }

    private void OnKillStreakUpdated(GameObject killer, int streak)
    {
        switch (streak)
        {
            case 3:
                animator.SetTrigger("3K");
                break;
            case 4:
                animator.SetTrigger("4K");
                break;
            case 5:
                animator.SetTrigger("5K");
                break;
            case 6:
                animator.SetTrigger("6K");
                break;
            case 7:
                animator.SetTrigger("7K");
                break;
            case 8:
                animator.SetTrigger("8K");
                break;
            case 9:
                animator.SetTrigger("9K");
                break;
            case >= 10:
                animator.SetTrigger("10K");
                break;
        }

        string msg = streak switch
        {
            3 => $"¡{killer.name} está en RACHA ASESINA!",
            4 => $"¡{killer.name} está DOMINANDO!",
            5 => $"¡{killer.name} está ENFERMO!",
            6 => $"¡{killer.name} es DESTRUCTIVO!",
            7 => $"¡{killer.name} está IMPARABLE!",
            8 => $"¡{killer.name} es EXTREMADAMENTE LETAL!",
            9 => $"¡{killer.name} se ha convertido en un DIOS DE LA MUERTE!",
            >= 10 => $"¡QUE ALGUIEN DETENGA A {killer.name}!",
            _ => null,
        };

        if (msg != null)
            ShowEventMessage(msg);
    }

    private void OnStreakBroken(GameObject killer, GameObject victim, int brokenStreak)
    {
        if (brokenStreak >= 3)
            ShowEventMessage(
                $"¡{killer.name} DETUVO LA RACHA DE {victim.name} ({brokenStreak})!"
            );
    }

    private void OnFirstKill(GameObject killer)
    {
        ShowEventMessage($"¡{killer.name} consiguió la PRIMER SANGRE!");
        animator.SetTrigger("FirstBlood");
    }

    private void OnMatchStart()
    {
        ShowEventMessage("¡LA PARTIDA COMIENZA!");
    }

    private void OnMatchEnd()
    {
        ShowEventMessage("¡PARTIDA FINALIZADA!");
    }

    // =============================
    // SISTEMA DE MENSAJE CON FADE
    // =============================

    private void ShowEventMessage(string message)
    {
        if (eventText == null)
            return;

        if (currentFadeRoutine != null)
            StopCoroutine(currentFadeRoutine);

        eventText.text = message;
        eventText.alpha = 1f;
        eventText.gameObject.SetActive(true);

        currentFadeRoutine = StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator FadeOutRoutine()
    {
        yield return new WaitForSeconds(eventDisplayTime);

        float elapsed = 0f;
        Color c = eventText.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            eventText.color = c;
            yield return null;
        }

        eventText.text = "";
        eventText.gameObject.SetActive(false);
        currentFadeRoutine = null;
    }
}
