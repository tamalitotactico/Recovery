using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class AnnouncerManager : MonoBehaviour
{
    public static AnnouncerManager Instance;

    [Header("Ajustes de audio")]
    public AudioMixerGroup voiceMixerGroup; // asignar el grupo 'Voice' del mixer
    [Tooltip("Si true, interrumpe el clip en reproducción; si false, usa PlayOneShot.")]
    public bool interruptIfPlaying = false;

    [Header("Clips general")]
    public AudioClip matchStartClip;
    public AudioClip matchEndClip;
    public AudioClip firstKillClip;
    public AudioClip streakBrokenClip;

    [Header("Multi-kill clips (mapear por índice)")]
    // indices: 2=>double,3=>triple,4=>ultra,5=>rampage, etc.
    public int[] multiKillCounts;       // ejemplo [2,3,4,5,6,7,8,9,10]
    public AudioClip[] multiKillClips;  // longitud debe ser igual a multiKillCounts

    [Header("Kill-streak clips (mapear por racha)")]
    public int[] streakThresholds;     // ejemplo [3,4,5,6,7,8,9,10] (racha)
    public AudioClip[] streakClips;    // paralelo a streakThresholds

    private AudioSource audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        if (voiceMixerGroup != null) audioSource.outputAudioMixerGroup = voiceMixerGroup;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        GameManager.OnMatchStart += HandleMatchStart;
        GameManager.OnMatchEnd += HandleMatchEnd;
        StatsManager.OnMultiKill += HandleMultiKill;
        StatsManager.OnKillStreakUpdated += HandleStreakUpdated;
        StatsManager.OnStreakBroken += HandleStreakBroken;
        StatsManager.OnFirstKill += HandleFirstKill;
    }

    private void OnDisable()
    {
        GameManager.OnMatchStart -= HandleMatchStart;
        GameManager.OnMatchEnd -= HandleMatchEnd;
        StatsManager.OnMultiKill -= HandleMultiKill;
        StatsManager.OnKillStreakUpdated -= HandleStreakUpdated;
        StatsManager.OnStreakBroken -= HandleStreakBroken;
        StatsManager.OnFirstKill -= HandleFirstKill;
    }

    private void HandleMatchStart() => PlayClip(matchStartClip);
    private void HandleMatchEnd() => PlayClip(matchEndClip);
    private void HandleFirstKill(GameObject killer) => PlayClip(firstKillClip);
    private void HandleStreakBroken(GameObject killer, GameObject victim, int brokenStreak)
    {
        if (streakBrokenClip != null && brokenStreak >= 3)
            PlayClip(streakBrokenClip);
    }

    private void HandleMultiKill(GameObject player, int comboCount)
    {
        var clip = GetClipForMultiKill(comboCount);
        if (clip != null) PlayClip(clip);
    }

    private void HandleStreakUpdated(GameObject player, int streak)
    {
        var clip = GetClipForStreak(streak);
        if (clip != null) PlayClip(clip);
    }

    private AudioClip GetClipForMultiKill(int count)
    {
        if (multiKillCounts == null || multiKillClips == null) return null;
        for (int i = 0; i < multiKillCounts.Length; i++)
        {
            if (multiKillCounts[i] == count)
            {
                if (i < multiKillClips.Length) return multiKillClips[i];
            }
        }
        // Si pides >= max mapeado, intenta devolver el mayor disponible
        int maxIdx = -1;
        int maxVal = int.MinValue;
        for (int i = 0; i < multiKillCounts.Length; i++)
        {
            if (multiKillCounts[i] > maxVal) { maxVal = multiKillCounts[i]; maxIdx = i; }
        }
        if (maxIdx >= 0 && count >= maxVal && maxIdx < multiKillClips.Length) return multiKillClips[maxIdx];
        return null;
    }

    private AudioClip GetClipForStreak(int streak)
    {
        if (streakThresholds == null || streakClips == null) return null;
        // buscar exacto o el mayor umbral no mayor que streak
        int bestIdx = -1;
        int bestVal = int.MinValue;
        for (int i = 0; i < streakThresholds.Length; i++)
        {
            int val = streakThresholds[i];
            if (val <= streak && val > bestVal)
            {
                bestVal = val;
                bestIdx = i;
            }
        }
        if (bestIdx >= 0 && bestIdx < streakClips.Length) return streakClips[bestIdx];
        return null;
    }

    private void PlayClip(AudioClip clip)
    {
        if (clip == null) return;

        if (interruptIfPlaying)
        {
            audioSource.Stop();
            audioSource.clip = clip;
            audioSource.Play();
        }
        else
        {
            audioSource.PlayOneShot(clip);
        }
    }
}
