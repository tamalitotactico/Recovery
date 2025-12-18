using UnityEngine;
using System.Collections;

public class TimeController : MonoBehaviour
{
    public static TimeController Instance { get; private set; }

    [Header("Debug")]
    public float currentTimeScale = 1f;

    private Coroutine slowMotionRoutine;
    private Coroutine progressiveResumeRoutine;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        currentTimeScale = Time.timeScale;
    }

    // ======================================================
    // ==================  FUNCIONES PÚBLICAS  ===============
    // ======================================================

    /// <summary>
    /// Pausa total del juego (timeScale = 0).
    /// </summary>
    public void PauseGame()
    {
        CancelAllCoroutines();
        Time.timeScale = 0f;
    }

    /// <summary>
    /// Reanuda el juego al timeScale normal.
    /// </summary>
    public void ResumeGame()
    {
        CancelAllCoroutines();
        Time.timeScale = 1f;
    }

    /// <summary>
    /// Ralentiza el tiempo a timeScale por N segundos.
    /// </summary>
    public void SlowMotionForSeconds(float newScale, float duration)
    {
        CancelAllCoroutines();
        slowMotionRoutine = StartCoroutine(SlowMotionRoutine(newScale, duration));
    }

    /// <summary>
    /// Pausa y luego reanuda progresivamente en “duration” segundos.
    /// </summary>
    public void ProgressiveResume(float duration)
    {
        CancelAllCoroutines();
        progressiveResumeRoutine = StartCoroutine(ProgressiveResumeRoutine(duration));
    }

    /// <summary>
    /// Establece un timeScale directo.
    /// </summary>
    public void SetTimeScale(float scale)
    {
        CancelAllCoroutines();
        Time.timeScale = scale;
    }

    // ======================================================
    // ==================  COROUTINAS INTERNAS  ==============
    // ======================================================

    private IEnumerator SlowMotionRoutine(float newScale, float duration)
    {
        Time.timeScale = newScale;
        yield return new WaitForSecondsRealtime(duration); // tiempo real, no afectado
        Time.timeScale = 1f;
    }

    private IEnumerator ProgressiveResumeRoutine(float duration)
    {
        Time.timeScale = 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(0f, 1f, elapsed / duration);
            yield return null;
        }

        Time.timeScale = 1f;
    }

    private void CancelAllCoroutines()
    {
        if (slowMotionRoutine != null) StopCoroutine(slowMotionRoutine);
        if (progressiveResumeRoutine != null) StopCoroutine(progressiveResumeRoutine);

        slowMotionRoutine = null;
        progressiveResumeRoutine = null;
    }
}
