using UnityEngine;

[System.Serializable]
public class PlayerSlide
{
    [Header("Slide")]
    public float slideSpeed = 12f;
    public float slideDuration = 0.5f;

    private Rigidbody2D rb;
    private Animator animator;

    private bool isSliding;
    private float slideTimer;
    private float slideDirection;

    public void Init(Rigidbody2D rb, Animator animator)
    {
        this.rb = rb;
        this.animator = animator;
    }

    public void Tick(bool isGrounded)
    {
        if (Input.GetKeyDown(KeyCode.LeftControl) && isGrounded && !isSliding)
            StartSlide();

        if (isSliding)
        {
            slideTimer -= Time.deltaTime;

            float currentSpeed = slideSpeed;

            // Suavizar al final
            if (slideTimer < 0.2f) // últimos 0.2s
            {
                float factor = slideTimer / 0.2f; // 1 -> 0
                currentSpeed *= Mathf.Clamp01(factor);
            }

            rb.linearVelocity = new Vector2(slideDirection * currentSpeed, rb.linearVelocity.y);

            if (slideTimer <= 0f)
                EndSlide();
        }
    }

    private void StartSlide()
    {
        isSliding = true;
        slideTimer = slideDuration;

        if (Mathf.Abs(rb.linearVelocity.x) > 0.1f)
            slideDirection = Mathf.Sign(rb.linearVelocity.x);
        else
            slideDirection = rb.transform.localScale.x > 0 ? 1f : -1f;

        animator.SetTrigger("Slide");
    }

    private void EndSlide()
    {
        isSliding = false;
    }
}
