using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    public IDamageable target; // Referencia al jugador o enemigo
    public Image healthImage; // Vida instantánea
    public Image delayedHealthImage; // Vida con retraso
    public float smoothSpeed = 2f; // Velocidad de interpolación de la imagen retrasada

    [Header("Efecto de daño extremo")]
    public float extremeDamageThreshold = 25f; // Daño que se considera extremo
    public float shakeMagnitude = 5f; // Magnitud máxima de vibración
    public float shakeFrequency = 20f; // Velocidad de vibración
    public float shakeDuration = 0.5f; // Duración del shake en segundos
    public RectTransform shakeTarget; // Objeto de UI que se sacudirá (opcional)

    private float lastHealth;
    private float shakeTimer = 0f;
    private float currentDamageFactor = 0f;
    private Vector3 shakeOriginalPosition;
    private Vector3 delayedOriginalPosition;

    void Start()
    {
        if (target == null)
        {
            target = GetComponent<IDamageable>();
            if (target == null)
            {
                Debug.LogError("No se encontró un componente IDamageable en este GameObject");
                enabled = false;
                return;
            }
        }

        target.OnDamageTaken += HandleDamageTaken; // Suscripción al evento

        lastHealth = target.CurrentHealth;

        if (delayedHealthImage != null)
            delayedOriginalPosition = delayedHealthImage.rectTransform.localPosition;

        if (shakeTarget != null)
            shakeOriginalPosition = shakeTarget.localPosition;
    }

    void Update()
    {
        UpdateHealthUI();
        UpdateDelayedHealthUI();
        ApplyExtremeDamageShake();
    }

    private void UpdateHealthUI()
    {
        float healthPercent = (float)target.CurrentHealth / target.MaxHealth;
        healthImage.fillAmount = Mathf.Clamp01(healthPercent);
    }

    private void UpdateDelayedHealthUI()
    {
        if (delayedHealthImage == null)
            return;

        float targetFill = (float)target.CurrentHealth / target.MaxHealth;

        // Velocidad base de interpolación
        float step = smoothSpeed * Time.deltaTime;

        // MoveTowards asegura que siempre llegará al valor final
        delayedHealthImage.fillAmount = Mathf.MoveTowards(
            delayedHealthImage.fillAmount,
            targetFill,
            step
        );
    }

    private void ApplyExtremeDamageShake()
    {
        if (shakeTarget == null)
            return;

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;

            // Shake proporcional al daño
            float xOffset =
                Mathf.Sin(Time.time * shakeFrequency) * shakeMagnitude * currentDamageFactor;
            float yOffset =
                Mathf.Cos(Time.time * shakeFrequency) * shakeMagnitude * currentDamageFactor;
            shakeTarget.localPosition = shakeOriginalPosition + new Vector3(xOffset, yOffset, 0f);
        }
        else
        {
            // Restaura posición
            shakeTarget.localPosition = shakeOriginalPosition;
            currentDamageFactor = 0f;
        }
    }

    private void HandleDamageTaken(int damageAmount)
    {
        if (damageAmount >= extremeDamageThreshold && shakeTarget != null)
        {
            shakeTimer = shakeDuration;
            currentDamageFactor = Mathf.Clamp01(damageAmount / extremeDamageThreshold);
        }
    }

    void OnDestroy()
    {
        if (target != null)
            target.OnDamageTaken -= HandleDamageTaken;
    }
}
