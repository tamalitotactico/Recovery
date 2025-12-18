using System;
using System.Collections;
using UnityEngine;

public enum PlayerState
{
    Normal,
    Berserk,
    Frozen,
    Stunned,
}

public class PlayerStateController : MonoBehaviour
{
    public event Action<bool> OnBerserkChanged; // true = activado, false = desactivado
    public event Action<PlayerState> OnStateChanged; // notificación general de estado

    [Header("Player Material Settings")]
    public SpriteRenderer targetRenderer;
    public Material berserkMaterial;
    public Material frozenMaterial;
    public float berserkDuration = 5f;
    public float freezeDuration = 2f;

    private Material originalMaterial;
    private Material activeMaterial;
    private bool isBerserk = false;

    [Header("Screen Shader Settings")]
    public Material screenMaterial;
    public string screenPropertyName = "_WaveDistanceFromCenter";
    public float screenStartValue = 0f;
    public float screenEndValue = 1f;
    public float screenTransitionDuration = 2f;

    [Header("Berserk Overlay Alpha")]
    public SpriteRenderer overlaySprite; // Sprite a animar
    public float overlayMaxAlpha = 220f; // valor máximo (0-255)

    private float screenCurrentTime = 0f;
    private bool isScreenTransitioning = false;

    [Header("SFX <-- TO DELETE AND MOVE TO A SOUND MANAGER")]
    public AudioClip berserkSound;
    public AudioClip endBerserkSound;
    public AudioClip freezeSound;
    public AudioClip unfreezeSound;
    public AudioSource audioSource;

    // --- STATE MACHINE ---
    private PlayerState currentState = PlayerState.Normal;
    private Coroutine stateCoroutine;

    public PlayerState CurrentState => currentState;

    [Header("Scripts que deben congelarse")]
    public MonoBehaviour[] scriptsWithFreezeFlag;
    public GameObject freezeFXGameObject; // Efecto visual de congelación
    public Animator animator; // referencia opcional

    void Start()
    {
        if (targetRenderer != null)
        {
            originalMaterial = targetRenderer.material;
            activeMaterial = originalMaterial;
        }

        if (screenMaterial != null)
            screenMaterial.SetFloat(screenPropertyName, screenStartValue);

        if (overlaySprite != null)
            SetOverlayAlpha(0f);

        if (freezeFXGameObject != null)
            freezeFXGameObject.SetActive(false);
    }

    // ------------------- BERSERK -------------------
    public void TriggerBerserk()
    {
        if (currentState == PlayerState.Frozen)
            return; // no activar berserk si está congelado

        if (audioSource != null && berserkSound != null)
            audioSource.PlayOneShot(berserkSound);

        if (targetRenderer == null || berserkMaterial == null)
            return;

        SetState(PlayerState.Berserk);

        // Cambiar material del player
        targetRenderer.material = berserkMaterial;
        activeMaterial = targetRenderer.material;
        isBerserk = true;

        // Avisar a los demás
        OnBerserkChanged?.Invoke(true);

        // Animar overlay alpha
        if (overlaySprite != null)
            StartCoroutine(FadeOverlayAlpha(0f, overlayMaxAlpha, 0.3f));

        // Efecto de pantalla
        TriggerScreenEffect();

        // Terminar berserk
        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);
        stateCoroutine = StartCoroutine(EndBerserkAfterTime(berserkDuration));
    }

    private IEnumerator EndBerserkAfterTime(float delay)
    {
        yield return new WaitForSeconds(delay);

        ResetToNormal();

        if (audioSource != null && endBerserkSound != null)
            audioSource.PlayOneShot(endBerserkSound);
        isBerserk = false;

        // Avisar que terminó el Berserk
        OnBerserkChanged?.Invoke(false);

        // Animar overlay alpha a 0
        if (overlaySprite != null)
            StartCoroutine(FadeOverlayAlpha(overlayMaxAlpha, 0f, 0.3f));
    }

    // ------------------- FREEZE -------------------
    public void FreezeForSeconds(float seconds)
    {
        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);
        stateCoroutine = StartCoroutine(ChangeStateTemporarily(PlayerState.Frozen, seconds));
    }

    private void ApplyFreeze(bool freeze)
    {
        Debug.Log($"Applying freeze: {freeze} to {gameObject.name}");

        // Congelar animador
        if (animator != null)
            animator.speed = freeze ? 0f : 1f;

        // Notificar a scripts externos que tengan la variable "freezed"
        foreach (var script in scriptsWithFreezeFlag)
        {
            if (script == null) continue;

            var type = script.GetType();
            var field = type.GetField("freezed");
            if (field != null)
                field.SetValue(script, freeze);

            var prop = type.GetProperty("freezed");
            if (prop != null && prop.CanWrite)
                prop.SetValue(script, freeze);
        }

        // Visual: FX y material
        if (freeze)
        {
            if (targetRenderer != null && frozenMaterial != null)
                targetRenderer.material = frozenMaterial;

            if (audioSource != null && freezeSound != null)
                audioSource.PlayOneShot(freezeSound);

            if (freezeFXGameObject != null)
                freezeFXGameObject.SetActive(true);
        }
        else
        {
            if (targetRenderer != null && originalMaterial != null)
                targetRenderer.material = originalMaterial;

            if (audioSource != null && unfreezeSound != null)
                audioSource.PlayOneShot(unfreezeSound);

            if (freezeFXGameObject != null)
                freezeFXGameObject.SetActive(false);
        }
    }

    // ------------------- GENERIC STATE HANDLING -------------------
    private void SetState(PlayerState newState)
    {
        currentState = newState;
        OnStateChanged?.Invoke(newState);

        switch (newState)
        {
            case PlayerState.Normal:
                ResetToNormal();
                break;

            case PlayerState.Berserk:
                // ya lo maneja TriggerBerserk
                break;

            case PlayerState.Frozen:
                ApplyFreeze(true);
                break;

            case PlayerState.Stunned:
                // futuro: stuneo del player
                break;
        }
    }

    private IEnumerator ChangeStateTemporarily(PlayerState state, float duration)
    {
        SetState(state);
        yield return new WaitForSeconds(duration);
        SetState(PlayerState.Normal);
        stateCoroutine = null;
    }

    private void ResetToNormal()
    {
        if (targetRenderer != null && originalMaterial != null)
            targetRenderer.material = originalMaterial;

        activeMaterial = originalMaterial;
        ApplyFreeze(false);
    }

    // ------------------- HELPERS -------------------
    private IEnumerator FadeOverlayAlpha(float start, float end, float duration)
    {
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float alpha = Mathf.Lerp(start, end, timer / duration);
            SetOverlayAlpha(alpha);
            yield return null;
        }
        SetOverlayAlpha(end); // asegurar valor final
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (overlaySprite == null)
            return;
        Color c = overlaySprite.color;
        c.a = Mathf.Clamp01(alpha / 255f);
        overlaySprite.color = c;
    }

    private void TriggerScreenEffect()
    {
        if (screenMaterial == null)
            return;

        screenMaterial.SetFloat(screenPropertyName, screenStartValue);
        screenCurrentTime = 0f;
        isScreenTransitioning = true;
    }

    void Update()
    {
        // Animación de screen material
        if (isScreenTransitioning && screenMaterial != null)
        {
            screenCurrentTime += Time.deltaTime;
            float t = Mathf.Clamp01(screenCurrentTime / screenTransitionDuration);
            float value = Mathf.Lerp(screenStartValue, screenEndValue, t);

            screenMaterial.SetFloat(screenPropertyName, value);

            if (t >= 1f)
                isScreenTransitioning = false;
        }
    }
}
