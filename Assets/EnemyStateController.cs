using System.Collections;
using UnityEngine;

public enum EnemyState
{
    Normal,
    Frozen,
    Stunned,
    // puedes agregar más
}

public class EnemyStateController : MonoBehaviour
{
    [Header("Animator opcional a pausar")]
    public Animator animator;

    [Header("Scripts que deben congelarse")]
    public MonoBehaviour[] scriptsWithFreezeFlag;

    [Header("Materiales")]
    public Renderer enemyRenderer; // Renderer del enemigo (malla o sprite)
    public Material frozenMaterial; // Material de hielo
    private Material originalMaterial; // Copia del material original

    private EnemyState currentState = EnemyState.Normal;
    private Coroutine stateCoroutine;

    [Header("Efectos")]
    public GameObject freezeFXGameObject; // Efecto visual de congelación

    // Estado actual
    public EnemyState CurrentState => currentState;

    private void Awake()
    {
        // Guardar el material original al inicio
        if (enemyRenderer != null)
            originalMaterial = enemyRenderer.material;
    }

    private void SetState(EnemyState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case EnemyState.Normal:
                ApplyFreeze(false);
                RestoreMaterial();
                break;

            case EnemyState.Frozen:
                ApplyFreeze(true);
                if (animator != null)
                    animator.speed = 0f;
                ApplyFrozenMaterial();
                break;

            case EnemyState.Stunned:
                ApplyFreeze(true);
                if (animator != null)
                    animator.speed = 0f;
                // aquí puedes poner un material distinto si quieres
                break;
        }
    }

    private void ApplyFreeze(bool freeze)
    {
        Debug.Log($"Applying freeze: {freeze} to {gameObject.name}");

        foreach (var script in scriptsWithFreezeFlag)
        {
            if (script == null)
                continue;

            var type = script.GetType();
            var field = type.GetField("freezed");
            if (field != null)
                field.SetValue(script, freeze);

            var prop = type.GetProperty("freezed");
            if (prop != null && prop.CanWrite)
                prop.SetValue(script, freeze);
        }

        if (!freeze && animator != null)
            animator.speed = 1f;

        freezeFXGameObject.SetActive(true);
    }

    private void ApplyFrozenMaterial()
    {
        if (enemyRenderer != null && frozenMaterial != null)
            enemyRenderer.material = frozenMaterial;
    }

    private void RestoreMaterial()
    {
        if (enemyRenderer != null && originalMaterial != null)
            enemyRenderer.material = originalMaterial;

        freezeFXGameObject.SetActive(false);
    }

    public void FreezeForSeconds(float seconds)
    {
        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);
        stateCoroutine = StartCoroutine(ChangeStateTemporarily(EnemyState.Frozen, seconds));
    }

    public void StunForSeconds(float seconds)
    {
        if (stateCoroutine != null)
            StopCoroutine(stateCoroutine);
        stateCoroutine = StartCoroutine(ChangeStateTemporarily(EnemyState.Stunned, seconds));
    }

    private IEnumerator ChangeStateTemporarily(EnemyState state, float duration)
    {
        SetState(state);
        yield return new WaitForSeconds(duration);
        SetState(EnemyState.Normal);
        stateCoroutine = null;
    }
}
