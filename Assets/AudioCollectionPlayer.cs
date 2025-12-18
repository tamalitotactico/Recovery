using UnityEngine;

public class AudioCollectionPlayer : MonoBehaviour
{
    [Header("Configuración de audio")]
    [Tooltip("Canal a usar: 'Music', 'SFX' o 'Voice'")]
    public string channel = "SFX";

    [Tooltip("Lista de clips disponibles para este objeto")]
    public AudioClip[] clips;

    [Header("Opciones")]
    [Tooltip("Reproduce un clip aleatorio al iniciar (opcional)")]
    public bool playOnStart = false;

    void Start()
    {
        if (playOnStart && clips.Length > 0)
        {
            PlayRandom();
        }
    }

    /// <summary>
    /// Reproduce el clip en el índice indicado.
    /// </summary>
    public void Play(int index)
    {
        if (clips == null || clips.Length == 0)
        {
            Debug.LogWarning($"[AudioCollectionPlayer] No hay clips asignados en {gameObject.name}");
            return;
        }

        if (index < 0 || index >= clips.Length)
        {
            Debug.LogWarning($"[AudioCollectionPlayer] Índice fuera de rango ({index}) en {gameObject.name}");
            return;
        }

        AudioClip clip = clips[index];
        if (clip != null)
        {
            AudioManager.Instance.Play(channel, clip);
        }
    }

    public void PlayMusicLoop(int index)
    {
        AudioManager.Instance.Play("Music", clips[index], loop: true, .5f);
    }

    /// <summary>
    /// Reproduce un clip aleatorio de la lista.
    /// </summary>
    public void PlayRandom()
    {
        if (clips == null || clips.Length == 0) return;

        int randomIndex = Random.Range(0, clips.Length);
        Play(randomIndex);
    }

    /// <summary>
    /// Devuelve la cantidad de clips disponibles.
    /// </summary>
    public int ClipCount => clips?.Length ?? 0;
}
