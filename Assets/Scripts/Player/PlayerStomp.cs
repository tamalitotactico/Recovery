using UnityEngine;

[System.Serializable]
public class PlayerStomp
{
    [Header("Stomp")]
    public float stompForce = 25f;
    public TrailRenderer[] stompTrails;

    private Rigidbody2D rb;
    private Animator animator;

    private bool isStomping;
    private bool stompJumpReady;

    public void Init(Rigidbody2D rb, Animator animator)
    {
        this.rb = rb;
        this.animator = animator;
        SetTrailEmitting(false);
    }

    public void Tick(bool isGrounded)
    {
        if (Input.GetKeyDown(KeyCode.LeftControl) && !isGrounded && !isStomping)
            DoStomp();
    }

    private void DoStomp()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, -stompForce);
        isStomping = true;
        SetTrailEmitting(true);

        rb.gameObject.GetComponent<MonoBehaviour>().Invoke(nameof(EndStompTrails), 0.2f);
    }

    public void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            EndStompTrails();

            if (isStomping)
            {
                stompJumpReady = true;
                isStomping = false;
            }
        }
    }

    public bool HasStompJump()
    {
        if (stompJumpReady)
        {
            stompJumpReady = false;
            return true;
        }
        return false;
    }

    private void EndStompTrails()
    {
        SetTrailEmitting(false);
    }

    private void SetTrailEmitting(bool state)
    {
        if (stompTrails == null) return;
        foreach (var t in stompTrails)
        {
            if (t != null) t.emitting = state;
        }
    }
}
