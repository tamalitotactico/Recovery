using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DeathAnimationController : MonoBehaviour
{
    [Header("Animación de muerte")]
    public string deathTriggerName = "Death";
    public float deactivateDelay = 2f;

    [Header("Sonidos")]
    public AudioClip startSound;
    public AudioClip middleSound;
    public AudioClip endSound;

    [Header("Referencias")]
    public GameObject deathGameObject; // Objeto con la animación
    public Animator animator;

    private AudioSource audioSource;
    private bool isDying = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        // Solo para pruebas
        if (Input.GetKeyDown(KeyCode.K))
        {
            TriggerDeath();
        }
    }

    /// <summary>
    /// Inicia la animación de muerte.
    /// </summary>
    public void TriggerDeath()
    {
        if (isDying) return; // Evita solapamientos durante una misma animación

        isDying = true;
        if (deathGameObject != null)
            deathGameObject.SetActive(true);

        if (animator != null)
            animator.SetTrigger(deathTriggerName);

        PlaySound(0);
        Invoke(nameof(DeactivateObject), deactivateDelay);
    }

    /// <summary>
    /// Desactiva el objeto y permite reactivar el estado.
    /// </summary>
    private void DeactivateObject()
    {
        if (deathGameObject != null)
            deathGameObject.SetActive(false);

        // Permitir reutilización
        isDying = false;
    }

    /// <summary>
    /// Reproduce sonidos según el momento (para usar desde el Animator).
    /// id = 0 → inicio, 1 → intermedio, 2 → final.
    /// </summary>
    public void PlaySound(int id)
    {
        if (audioSource == null) return;

        AudioClip clip = id switch
        {
            0 => startSound,
            1 => middleSound,
            2 => endSound,
            _ => null
        };

        if (clip != null)
            audioSource.PlayOneShot(clip);
    }
}
