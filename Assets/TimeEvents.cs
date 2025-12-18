using UnityEngine;

public class TimeEvents : MonoBehaviour
{
    /// <summary>
    /// Pausa el juego completamente.
    /// Usable por Animator Events.
    /// </summary>
    public void Pause()
    {
        TimeController.Instance.PauseGame();
    }

    /// <summary>
    /// Reanuda el juego completamente.
    /// </summary>
    public void Resume()
    {
        TimeController.Instance.ResumeGame();
    }

    /// <summary>
    /// Aplica cámara lenta por X segundos.
    /// Ejecutable desde Animation Events.
    /// </summary>
    public void SlowMotionFor(float scale)
    {
        // Default duration de 1 segundo si se llama sin especificar en Animator
        TimeController.Instance.SlowMotionForSeconds(scale, 1f);
    }

    /// <summary>
    /// Ralentiza por N segundos.
    /// Ideal para animaciones de impacto.
    /// </summary>
    public void SlowMotionTimed(float scale, float duration)
    {
        TimeController.Instance.SlowMotionForSeconds(scale, duration);
    }

    /// <summary>
    /// Pausa y reanuda suavemente en "duration".
    /// </summary>
    public void ProgressiveResume(float duration)
    {
        TimeController.Instance.ProgressiveResume(duration);
    }

    /// <summary>
    /// Setea un timeScale específico.
    /// </summary>
    public void SetTimeScale(float scale)
    {
        TimeController.Instance.SetTimeScale(scale);
    }
}
