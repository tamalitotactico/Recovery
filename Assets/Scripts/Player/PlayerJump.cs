using UnityEngine;

[System.Serializable]
public class PlayerJump
{
    [Header("Salto")]
    public float jumpForce = 7f;

    [Header("Coyote Time & Jump Buffer")]
    public float coyoteTime = 0.2f;
    public float jumpBufferTime = 0.2f;

    [Header("Stomp Jump")]
    public float stompJumpMultiplier = 1.5f;
    public float stompJumpWindow = 0.2f;

    private Rigidbody2D rb;
    private Animator animator;

    private float coyoteTimeCounter;
    private float jumpBufferCounter;
    private float stompJumpCounter;

    public void Init(Rigidbody2D rb, Animator animator)
    {
        this.rb = rb;
        this.animator = animator;
    }

    public void Tick(bool isGrounded, bool stompJumpTriggered)
    {
        // Coyote
        if (isGrounded) coyoteTimeCounter = coyoteTime;
        else coyoteTimeCounter -= Time.deltaTime;

        // Jump Buffer
        if (Input.GetButtonDown("Jump")) jumpBufferCounter = jumpBufferTime;
        else jumpBufferCounter -= Time.deltaTime;

        // Stomp Jump
        if (stompJumpTriggered) stompJumpCounter = stompJumpWindow;
        else stompJumpCounter -= Time.deltaTime;

        if (jumpBufferCounter > 0f && (coyoteTimeCounter > 0f || stompJumpCounter > 0f))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);

            float jumpStrength = jumpForce;
            if (stompJumpCounter > 0f) jumpStrength *= stompJumpMultiplier;

            rb.AddForce(Vector2.up * jumpStrength, ForceMode2D.Impulse);

            jumpBufferCounter = 0f;
            stompJumpCounter = 0f;
        }
    }
}
