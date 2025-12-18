using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [Header("Vida")]
    public PlayerStats playerStats;

    [Header("UI de vida")]
    public Image healthImage;         // Vida instantánea
    public Image delayedHealthImage;  // Vida con retraso
    public float smoothSpeed = 2f;    // Velocidad de interpolación de la imagen retrasada

    [Header("Efecto de daño extremo")]
    public float extremeDamageThreshold = 25f; // Daño que se considera extremo
    public float shakeMagnitude = 5f;          // Magnitud máxima de vibración
    public float shakeFrequency = 20f;         // Velocidad de vibración
    public float shakeDuration = 0.5f;         // Duración del shake en segundos

    [Header("Objeto para temblor")]
    public RectTransform shakeTarget;          // Objeto de UI que se sacudirá

    private Vector3 delayedOriginalPosition;
    private Vector3 shakeOriginalPosition;
    private float lastHealth;
    private float shakeTimer = 0f;
    private float currentDamageFactor = 0f;

    void Start()
    {
        if (delayedHealthImage != null)
            delayedOriginalPosition = delayedHealthImage.rectTransform.localPosition;

        if (shakeTarget != null)
            shakeOriginalPosition = shakeTarget.localPosition;

        lastHealth = playerStats.currentHealth;
    }

    void Update()
    {
        UpdateHealthUI();
        UpdateDelayedHealthUI();
        ApplyExtremeDamageShake();

        // Detecta daño extremo y actualiza temporizador
        float damageTaken = lastHealth - playerStats.currentHealth;
        if (damageTaken >= extremeDamageThreshold && shakeTarget != null)
        {
            shakeTimer = shakeDuration;
            currentDamageFactor = Mathf.Clamp01(damageTaken / extremeDamageThreshold);
        }

        lastHealth = playerStats.currentHealth;
    }

    private void UpdateHealthUI()
    {
        float healthPercent = (float)playerStats.currentHealth / playerStats.maxHealth;
        healthImage.fillAmount = Mathf.Clamp01(healthPercent);
    }

    private void UpdateDelayedHealthUI()
    {
        if (delayedHealthImage == null) return;

        float targetFill = (float)playerStats.currentHealth / playerStats.maxHealth;
        delayedHealthImage.fillAmount = Mathf.MoveTowards(
            delayedHealthImage.fillAmount,
            targetFill,
            smoothSpeed * Time.deltaTime
        );
    }

    private void ApplyExtremeDamageShake()
    {
        if (shakeTarget == null) return;

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;

            // Shake proporcional al daño
            float xOffset = Mathf.Sin(Time.time * shakeFrequency) * shakeMagnitude * currentDamageFactor;
            float yOffset = Mathf.Cos(Time.time * shakeFrequency) * shakeMagnitude * currentDamageFactor;
            shakeTarget.localPosition = shakeOriginalPosition + new Vector3(xOffset, yOffset, 0f);
        }
        else
        {
            // Restaura posición
            shakeTarget.localPosition = shakeOriginalPosition;
            currentDamageFactor = 0f;
        }
    }
}
