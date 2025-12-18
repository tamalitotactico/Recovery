using UnityEngine;

[System.Serializable]
public class PlayerDash
{
    [Header("Dash")]
    public float dashForce = 15f;
    public float dashDuration = 0.2f;
    public int maxDashCharges = 3;
    public float dashRechargeTime = 2f;

    [Header("Efectos")]
    public TrailRenderer[] dashTrails;

    private Rigidbody2D rb;
    private Animator animator;
    private Camera mainCamera;
    private Vector3 originalScale;
    private MonoBehaviour invoker; // referencia para corrutinas

    private bool isDashing;
    private float dashTimer;
    private int currentDashCharges;

    public int CurrentDashCharges => currentDashCharges;
    public int MaxDashCharges => maxDashCharges;

    public AudioSource audioSource;
    public AudioClip dashClip;

    [Range(0f, 1f)]
    public float dashVolume = 1f;

    public void Init(
        Rigidbody2D rb,
        Animator animator,
        Camera cam,
        Vector3 scale,
        MonoBehaviour invoker
    )
    {
        this.rb = rb;
        this.animator = animator;
        this.mainCamera = cam;
        this.originalScale = scale;
        this.invoker = invoker;
        this.audioSource = audioSource;

        currentDashCharges = maxDashCharges;
        SetTrailEmitting(false);
    }

    public void Tick()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift) && currentDashCharges > 0 && !isDashing)
            StartDash(dashClip);

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f)
                EndDash();
        }
    }

    private void StartDash(AudioClip dashClip)
    {
        isDashing = true;
        dashTimer = dashDuration;

        float dashDirection = Input.GetAxisRaw("Horizontal");
        if (dashDirection == 0)
        {
            Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            dashDirection = mousePos.x > rb.position.x ? 1f : -1f;
        }

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(dashDirection * dashForce, 0f);
        SetTrailEmitting(true);

        bool mirandoDerecha = rb.transform.localScale.x > 0f;
        bool dashDerecha = dashDirection > 0f;
        animator.SetTrigger(mirandoDerecha == dashDerecha ? "dashForward" : "dashBackward");

        // Reproducir sonido de dash
        if (dashClip != null)
            audioSource.PlayOneShot(dashClip, dashVolume);

        currentDashCharges--;
        invoker.StartCoroutine(DashRoutine(dashDirection));
    }

    private System.Collections.IEnumerator DashRoutine(float dashDirection)
    {
        float timer = dashDuration;
        while (timer > 0)
        {
            rb.linearVelocity = new Vector2(dashDirection * dashForce, 0f);
            timer -= Time.deltaTime;
            yield return null;
        }

        EndDash();
        rb.gravityScale = 4f;

        yield return new WaitForSeconds(dashRechargeTime);
        RestoreDashCharge();
    }

    private void EndDash()
    {
        isDashing = false;
        SetTrailEmitting(false);
    }

    private void RestoreDashCharge()
    {
        if (currentDashCharges < maxDashCharges)
            currentDashCharges++;
    }

    private void SetTrailEmitting(bool state)
    {
        if (dashTrails == null)
            return;

        foreach (var t in dashTrails)
            if (t != null)
                t.emitting = state;
    }
}
