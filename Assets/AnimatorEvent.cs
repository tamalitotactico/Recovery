using UnityEngine;
using System.Collections;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class AnimatorEvent : MonoBehaviour
{
    public Animator animator;
    public bool playOnStart = false;
    public float initialDelay = 0f;

    private Coroutine runningDelay;

    void Start()
    {
        if (playOnStart)
            runningDelay = StartCoroutine(RealtimeDelayRespectEditor(initialDelay));
    }

    public void PlayNow() => Trigger();

    private IEnumerator RealtimeDelayRespectEditor(float delay)
    {
        float remaining = delay;

        while (remaining > 0f)
        {
#if UNITY_EDITOR
            // Si el editor está pausado → no avanzar el tiempo ni un milisegundo
            if (EditorApplication.isPaused)
            {
                yield return null;
                continue;
            }
#endif

            // Avanzar en tiempo REAL (independiente de timeScale)
            remaining -= Time.unscaledDeltaTime;

            // Esperar siguiente frame
            yield return null;
        }

        Trigger();
    }

    private void Trigger()
    {
        if (animator != null)
            animator.SetTrigger("Start");
    }
}
