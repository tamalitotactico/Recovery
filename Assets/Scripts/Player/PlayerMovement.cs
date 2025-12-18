using UnityEngine;

[System.Serializable]
public class PlayerMovement
{
    [Header("Movimiento")]
    public float moveSpeed = 10f;
    public float maxMoveSpeed = 7f;

    [HideInInspector]
    public bool isGrounded;

    private Rigidbody2D rb;
    private Animator animator;
    private Transform transform;

    private Vector3 originalScale;

    public void Init(Rigidbody2D rb, Animator animator, Transform transform)
    {
        this.rb = rb;
        this.animator = animator;
        this.transform = transform;
        this.originalScale = transform.localScale;
    }

    public void Tick()
    {
        float moveInput = Input.GetAxisRaw("Horizontal");

        // --- Movimiento horizontal consistente ---
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

        // Limitar velocidad máxima
        if (Mathf.Abs(rb.linearVelocity.x) > maxMoveSpeed)
            rb.linearVelocity = new Vector2(Mathf.Sign(rb.linearVelocity.x) * maxMoveSpeed, rb.linearVelocity.y);

        // --- Animaciones ---
        animator.SetFloat("Speed", Mathf.Abs(rb.linearVelocity.x));
        animator.SetBool("isJumping", !isGrounded);

        if (moveInput != 0)
        {
            bool mirandoDerecha = transform.localScale.x > 0;
            bool corriendoDerecha = moveInput > 0;

            if (mirandoDerecha == corriendoDerecha)
            {
                animator.SetBool("isBackRunning", false);
                animator.SetBool("isRunning", true);
            }
            else
            {
                animator.SetBool("isBackRunning", true);
                animator.SetBool("isRunning", false);
            }
        }
        else
        {
            animator.SetBool("isRunning", false);
            animator.SetBool("isBackRunning", false);
        }
    }

    public void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            isGrounded = true;
    }

    public void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            isGrounded = false;
    }
}
