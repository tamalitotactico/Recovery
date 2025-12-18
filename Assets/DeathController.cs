using UnityEngine;

public class DeathController : MonoBehaviour
{
    public static DeathController Instance { get; private set; }

    [Header("Referencias")]
    public Animator animator;
    public GameObject deathEffectPrefab;

    [Header("Configuración")]
    public float deathDuration = 3f;

    private bool isDying = false;
    private float deathTimer = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Evita duplicados
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        // Simulación: presionar 'K' para morir
        if (Input.GetKeyDown(KeyCode.K) && !isDying)
        {
            TriggerDeath();
        }

        // Control del ciclo de muerte
        if (isDying)
        {
            deathTimer += Time.deltaTime;
            if (deathTimer >= deathDuration)
            {
                EndDeathSequence();
            }
        }
    }

    public void TriggerDeath()
    {
        if (deathEffectPrefab != null)
            deathEffectPrefab.SetActive(true);

        if (animator != null)
            animator.SetTrigger("ShowDeathAnimation");

        isDying = true;
        deathTimer = 0f;
    }

    private void EndDeathSequence()
    {
        if (deathEffectPrefab != null)
            deathEffectPrefab.SetActive(false);

        isDying = false;
        deathTimer = 0f;
    }
}
